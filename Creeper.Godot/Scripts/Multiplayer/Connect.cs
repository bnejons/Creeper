using Godot;
using System;
using System.Linq;
//----ChatGPT for using UdpClient and address broadcasting
using System.Net; 
using System.Net.Sockets;
using System.Text;

using System.Threading.Tasks; // For Tasks
using System.Collections.Generic; // For List<>


//---------------------------------------------------------

public partial class Connect : Node
{
	/*Most of the following code was learned from 
	https://docs.godotengine.org/en/stable/tutorials/networking/high_level_multiplayer.html*/

	[Signal]
	public delegate void PlayerConnectedEventHandler(int peerId); // Add player disconnect and server disconnect later
	
	[Export] private VBoxContainer buttonContainer;
	[Export] private VBoxContainer UsernameContainer;
	private LineEdit usernameLine;
	[Export] private VBoxContainer itemContainer;
	private ItemList HostList; // Not set to an instance of an object?
	
	[Export] private Label buttonLabel;
	[Export] private Label listLabel;
 	// [Export] private ItemList HostList; // ItemList wiki https://docs.godotengine.org/en/stable/classes/class_itemlist.html
	
	// Set true once host and client machine are connected -> sends to GAMESCENE
	bool hostReady = false;
	bool clientReady = false;

	string IPAddress; 
	List<string> hostAds = new List<string>();
	string username;

	// Where to go after both machines connect and are ready to play
	private const string GAMESCENE = "res://Scenes/Multiplayer/MultiplayerBoard.tscn";

	// Called when the node enters the scene tree for the first time.
	public override void _Ready()
	{
        Multiplayer.PeerConnected += OnPlayerConnected; // Someone connects to me
        Multiplayer.ConnectedToServer += OnConnectOk; // I (client) connected to host

		// Button stuff came from https://docs.godotengine.org/en/stable/classes/class_button.html#class-button
		var buttonHost = new Button();
    	buttonHost.Text = "Host";
    	buttonHost.Pressed += OnHostPressed;
    	buttonContainer.AddChild(buttonHost);
		
		var buttonJoin = new Button();
		buttonJoin.Text = "Join";
		buttonJoin.Pressed += OnJoinPressed;
		buttonContainer.AddChild(buttonJoin);

		buttonLabel.Text = "Select Host or Join";

		// Generating a random username for the game, got information from Guffa on Stack Overflow https://stackoverflow.com/a/2706537
		Random rnd = new Random();
		username = $"Guest{rnd.Next(100, 999)}";

		usernameLine = new LineEdit();
		usernameLine.Text = username;
		usernameLine.MaxLength = 15;
		UsernameContainer.AddChild(usernameLine);
		
		var usernameLabel = new Label();
		usernameLabel.SetText("Enter a Username to Display");
		UsernameContainer.AddChild(usernameLabel);



		// REMOVE THIS COMMENT
		// Line Edit help from https://forum.godotengine.org/t/how-do-i-make-a-lineedit-input-into-an-int/103629/2

		/* To Add...

        Multiplayer.PeerDisconnected += OnPlayerDisconnected;
        Multiplayer.ConnectionFailed += OnConnectionFail;
        Multiplayer.ServerDisconnected += OnServerDisconnected;
		*/
	}

	private void OnHostPressed() {
		username = usernameLine.Text;
		MultiplayerManager.Instance.HostBroadcast(username); // Listen for potential network peers
		MultiplayerManager.Instance.Hosting(); // Set me as host machine
		UsernameContainer.QueueFree(); // Clear from UI
		hostReady = true;
	}

	private async void OnJoinPressed() {
		MultiplayerManager.Instance.ClientBroadcast();
		clientReady = true;
		UpdateClientUI();
	}

	private void UpdateClientUI() {

		HostList = new ItemList();
		HostList.ItemActivated += OnHostListPressed;
		HostList.AutoHeight = true;
		HostList.SetFixedColumnWidth(1000);
		itemContainer.AddChild(HostList);

		listLabel.Text = "Select an available host to join";

		buttonContainer.QueueFree();
	}

	private void OnPlayerConnected(long id) { // When someone connected to me
		RpcId(id, MethodName.NewJoin);
	}

	[Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
	private void NewJoin() {
		MultiplayerManager.Instance.EndBroadcast(); // close udp & background thread
		int newPlayerId = Multiplayer.GetRemoteSenderId();
		GD.Print($"new connection: {newPlayerId}");
		EmitSignal(SignalName.PlayerConnected, newPlayerId);
		clientReady = true;
	}

	private void OnConnectOk() { // When I (client) connect to host machine

		int peerId = Multiplayer.GetUniqueId(); 
		GD.Print($"connected to host: {peerId}");
		EmitSignal(SignalName.PlayerConnected, peerId); 
		hostReady = true;
	}

	private void OnHostListPressed(long index) {
		// string hostIP = HostList.GetItemText((int)index);
		string hostIP = hostAds[(int)index];
		GD.Print($"Attempting to join {hostIP}");
		MultiplayerManager.Instance.SendToHost(hostIP);
		MultiplayerManager.Instance.Joining(hostIP);
	}
	
	// Called every frame. 'delta' is the elapsed time since the previous frame.
	public override void _Process(double delta)
	{
		var Mult = MultiplayerManager.Instance;

		if (!hostAds.Contains(Mult.IPA) && Mult.IPA != "") { // Need to check if IP is already in the Item List 
			GD.Print($"New Host Found! Username: {Mult.USERNAME} IP Address: {Mult.IPA}");
			
			username = Mult.USERNAME;
			IPAddress = Mult.IPA; // Remove
			hostAds.Add(Mult.IPA);
			string hostLink = $"{Mult.USERNAME}, {IPAddress}";

			HostList.AddItem(hostLink, null, true);
		}
		if (hostReady && clientReady) {
			if (!Multiplayer.IsServer()) {
				Mult.USERNAME = usernameLine.Text; // Access usernames from here
			}
			GetTree().ChangeSceneToFile(GAMESCENE);
		}
	}

}
