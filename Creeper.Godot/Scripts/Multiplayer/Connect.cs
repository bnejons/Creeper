using System;
using System.Collections.Generic; // For List<>
using System.Linq;
//----ChatGPT for using UdpClient and address broadcasting
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks; // For Tasks
using Godot;

//---------------------------------------------------------

public partial class Connect : Node
{
    /*Most of the following code was learned from
    https://docs.godotengine.org/en/stable/tutorials/networking/high_level_multiplayer.html*/

    [Signal]
    public delegate void PlayerConnectedEventHandler(int peerId); // Add player disconnect and server disconnect later

    [Export]
    public Button? MainMenuButton = default!;

    //Testing
    [Export]
    public Button buttonHost;

    [Export]
    public Button buttonJoin;

    // Host Control
    [Export]
    public Control hostControl; // Display if host button is pressed, invisible if cancel is pressed

    [Export]
    public LineEdit hostUsername; // Sets username variable

    [Export]
    public Button hostCreate; // Starts host broadcast --> will display loading screen and hostCancel button

    // Host Loading Control
    [Export]
    public Control hostLoading;

    [Export]
    public Button hostCancel; // Cancel broadcast, set hostControl to visible

    // Join Control
    [Export]
    public Control joinControl;

    [Export]
    public LineEdit joinUsername;

    [Export]
    private VBoxContainer listContainer;

    [Export]
    private ItemList HostList;

    [Export]
    private Label listLabel;

    [Export]
    private Button JoinHostButton;

    // Host/Join Game Buttons
    [Export]
    private VBoxContainer buttonContainer;

    [Export]
    private Label buttonLabel;

    // Set true once host and client machine are connected -> sends to GAME_SCENE
    bool hostReady = false;
    bool clientReady = false;

    List<string> hostAds = new List<string>();
    string username;

    System.Timers.Timer broadcastTimer;

    // Where to go after both machines connect and are ready to play
    private const string GAME_SCENE = "res://Scenes/Multiplayer/MultiplayerBoard.tscn";
    private const string MAIN_MENU_SCENE = "res://Scenes/Menu/MainMenu.tscn";

    // Called when the node enters the scene tree for the first time.
    public override void _Ready()
    {
        Multiplayer.PeerConnected += OnPlayerConnected; // Someone connects to me
        Multiplayer.ConnectedToServer += OnConnectOk; // I (client) connected to host

        ButtonGroup hjGroup = new ButtonGroup(); // For toggling ability
        buttonHost.ButtonGroup = hjGroup;
        buttonJoin.ButtonGroup = hjGroup;
        buttonHost.Toggled += ToggleHostControl;
        buttonJoin.Toggled += ToggleJoinControl;

        hostCreate.Pressed += OnHostPressed;

        JoinHostButton.Pressed += JoinHostButtonPressed;

        buttonLabel.Text = "Select Host or Join";

        // Load saved username from GameData, or generate a random guest name
        var gameData = GetNode<GameData>("/root/GameData");
        if (!string.IsNullOrEmpty(gameData.UserName))
        {
            username = gameData.UserName;
        }
        else
        {
            // Generating a random username, got information from Guffa on Stack Overflow https://stackoverflow.com/a/2706537
            Random rnd = new();
            username = $"Guest{rnd.Next(100, 999)}";
        }

        hostUsername.Text = username;
        joinUsername.Text = username;

        var usernameLabel = new Label();
        usernameLabel.SetText("Enter a Username to Display");

        HostList.ItemActivated += OnHostListPressed;
        HostList.AutoHeight = true;
        HostList.SetFixedColumnWidth(1000);

        if (MainMenuButton != null)
            MainMenuButton.Pressed += OnMainMenuPressed;

        if (hostCancel != null)
        {
            hostCancel.Pressed += HostCancel;
        }
    }

	///==========================HOSTING====================================///

    // Display or stop displaying Host Control
    private void ToggleHostControl(bool pressed)
    {
        joinControl.Visible = false;
        hostControl.Visible = pressed;
        if (HostList.ItemCount > 0)
        {
            HostList.Clear();
        }
    }
    
    // Become a host and start listening for clients
    private void OnHostPressed()
    {
        // username = usernameLine.Text;
        username = hostUsername.Text;
        GetNode<GameData>("/root/GameData").UserName = username;
        MultiplayerManager.Instance.HostBroadcast(username); // Listen for potential network peers
        MultiplayerManager.Instance.Hosting(); // Set me as host machine
        UpdateHostUI();
        hostReady = true;
        GD.Print("Host is ready\n");
    }

    // Display the loading screen while host is listening for client
    private void UpdateHostUI()
    {
        buttonContainer.Visible = false;
        hostControl.Visible = false;
        hostLoading.Visible = true;
    }

    // Stop being a listening host
    private void HostCancel()
    {
        MultiplayerManager.Instance.CancelBroadcast();
        GD.Print("Host broadcast Cancel");
        buttonContainer.Visible = true;
        hostLoading.Visible = false;
        hostControl.Visible = true;
        hostReady = false;
        clientReady = false;
    }

	///==========================JOINING====================================///

    // Display or stop displaying Join Control
    private void ToggleJoinControl(bool pressed)
    {
        hostControl.Visible = false;
        if (joinControl.Visible == false)
        {
            OnJoinPressed(); // Start the Join broadcast
        }
        joinControl.Visible = pressed;

        if (pressed == false)
        { // Clicking on Host
            GD.Print("ToggleHost->joinControl is visible");
            JoinCancel();
        }
    }

    // Become a client and start broadcasting
    private async void OnJoinPressed()
    {
        MultiplayerManager.Instance.ClientBroadcast();

        // ------------ Credit to Dave Zych and Henrik Poulsen at https://stackoverflow.com/a/12535731

        broadcastTimer = new System.Timers.Timer();
        broadcastTimer.Elapsed += ResendBroadcast;
        broadcastTimer.Interval = 3000; // 3 Seconds
        broadcastTimer.Enabled = true;

        //----------------------------------------------------------------------------------------------

        clientReady = true;
        GD.Print("Client is ready\n");
        UpdateClientUI();
    }
    
    // Resend a broadcast message
    private static void ResendBroadcast(Object source, System.Timers.ElapsedEventArgs e)
    {
        GD.Print("Resending Broadcast\n");
        MultiplayerManager.Instance.CheckForHosts(); // Sends another broadcast out -- will receive any new hosts
    }

    // Updates client UI
    private void UpdateClientUI()
    {
        listLabel.Text = "Select an available host to join";
    }

    // Selecting a host from the list of hosts addresses to join
    private void JoinHostButtonPressed()
    {
        if (hostAds.Count > 0 && HostList.IsAnythingSelected())
        {
            var a = HostList.GetSelectedItems();
            int index = a[0];
            OnHostListPressed(index);
        }
    }

    // Handle selecting a host from the list of hosts addresses, establishes connection
    private void OnHostListPressed(long index)
    {
        string hostIP = hostAds[(int)index];
        GD.Print($"Attempting to join {hostIP}\n");
        MultiplayerManager.Instance.SendToHost(hostIP);
        MultiplayerManager.Instance.Joining(hostIP);
    }

    // Stop being a broadcasting client
    private void JoinCancel()
    {
        MultiplayerManager.Instance.CancelBroadcast();
        hostAds = new List<string>();
        broadcastTimer.Enabled = false;
        hostReady = false;
        clientReady = false;
    }

	///==========================CONNECTIONS====================================///

    // Someone connected to my machine
    private void OnPlayerConnected(long id)
    { 
        RpcId(id, MethodName.NewJoin);
        TryStartGame();
    }

    // When I (client) connect to host machine
    private void OnConnectOk()
    {
        int peerId = Multiplayer.GetUniqueId();
        GD.Print($"connected to host: {peerId}\n");
        EmitSignal(SignalName.PlayerConnected, peerId);
        hostReady = true;
        GD.Print("Host is ready\n");
        TryStartGame();
    }

    // Signal connected machine to try and start game
    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void NewJoin()
    {
        MultiplayerManager.Instance.EndBroadcast(); // close udp & background thread
        int newPlayerId = Multiplayer.GetRemoteSenderId();
        GD.Print($"new connection: {newPlayerId}\n");
        EmitSignal(SignalName.PlayerConnected, newPlayerId);
        clientReady = true;
        GD.Print("Client is ready\n");
        TryStartGame();
    }

	///==========================STARTING GAME====================================///

    // If both machines are ready, change to the game scene
    private void TryStartGame()
    {
        if (hostReady && clientReady)
        {
            GD.Print("inside the start game\n");
            if (!Multiplayer.IsServer())
            {
                Rpc("StartHostGame");
                broadcastTimer.Enabled = false;
                MultiplayerManager.Instance.USERNAME = joinUsername.Text; // Access usernames from here
                GetNode<GameData>("/root/GameData").UserName = joinUsername.Text;
            }
            GetTree().ChangeSceneToFile(GAME_SCENE);
        }
    }    
    
    // Client telling host to start their game
    [Rpc(MultiplayerApi.RpcMode.AnyPeer)]
    private void StartHostGame()
    {
        GD.Print("This is client telling host to start the game\n");
        hostReady = true;
        clientReady = true;
        TryStartGame();
    }

	///==========================OTHER====================================///

    private void OnMainMenuPressed()
    {
		if (hostLoading.Visible == true) {
			HostCancel();
		}
        GetTree().ChangeSceneToFile(MAIN_MENU_SCENE);
    }
    
    public override void _Process(double delta)
    {
        var Mult = MultiplayerManager.Instance;

        if (!hostAds.Contains(Mult.IPA) && Mult.IPA != "")
        { // Need to check if IP is already in the Item List
            GD.Print($"New Host Found! Username: {Mult.USERNAME} IP Address: {Mult.IPA}\n");

            username = Mult.USERNAME;
            hostAds.Add(Mult.IPA);
            string hostLink = $"{Mult.USERNAME}, {Mult.IPA}";

            HostList.AddItem(hostLink, null, true);
        }
    }


    // private void OnCancelPressed() // is no one calling this??
    // {
    //     var Mult = MultiplayerManager.Instance;
    //     Mult.CancelBroadcast(); // Both

    //     buttonContainer.Visible = true; // Host

    //     hostLoading.Visible = false; // Host

    //     hostAds = new List<string>(); // Join
    //     if (broadcastTimer != null)
    //     {
    //         broadcastTimer.Enabled = false; // Join
    //     }

    //     hostReady = false; // Both
    //     clientReady = false; // Both
    // }

    // Called every frame. 'delta' is the elapsed time since the previous frame.
    
}
