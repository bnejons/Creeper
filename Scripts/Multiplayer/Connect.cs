using Godot;
using System;
using System.Linq;
//----ChatGPT for using UdpClient and address broadcasting
using System.Net; 
using System.Net.Sockets;
using System.Text;

using System.Threading.Tasks; // For Tasks

//---------------------------------------------------------

public partial class Connect : Node
{
	/*Most of the following code was learned from 
	https://docs.godotengine.org/en/stable/tutorials/networking/high_level_multiplayer.html*/

	[Signal]
	public delegate void PlayerConnectedEventHandler(int peerId); // Add player disconnect and server disconnect later
	
	[Export] private VBoxContainer buttonContainer;
	[Export] private Label label;
	[Export] private ItemList HostList; // ItemList wiki https://docs.godotengine.org/en/stable/classes/class_itemlist.html
	
	// Set true once host and client machine are connected -> sends to GAMESCENE
	bool hostReady = false;
	bool clientReady = false;

	string IPAddress; // Do I need this??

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

		label.Text = "Select Host or Join";

		HostList.ItemActivated += OnHostListPressed;
		// REMOVE THIS COMMENT
		// Line Edit help from https://forum.godotengine.org/t/how-do-i-make-a-lineedit-input-into-an-int/103629/2

		/* To Add...

        Multiplayer.PeerDisconnected += OnPlayerDisconnected;
        Multiplayer.ConnectionFailed += OnConnectionFail;
        Multiplayer.ServerDisconnected += OnServerDisconnected;
		*/
	}

	private void OnHostPressed() {

		MultiplayerManager.Instance.HostBroadcast(); // Listen for potential network peers
		MultiplayerManager.Instance.Hosting(); // Set me as host machine
		hostReady = true;
	}

	private async void OnJoinPressed() {
		MultiplayerManager.Instance.ClientBroadcast();
		clientReady = true;

	}

	private void OnPlayerConnected(long id) { // When someone connected to me
		RpcId(id, MethodName.NewJoin);
	}

	[Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
	private void NewJoin() {
		MultiplayerManager.Instance.EndBroadcast(); // close udp & background thread
		int newPlayerId = Multiplayer.GetRemoteSenderId();
		GD.Print($"new sender ID: {newPlayerId}");
		EmitSignal(SignalName.PlayerConnected, newPlayerId);
		clientReady = true;
	}

	private void OnConnectOk() { // When I (client) connect to host machine

		int peerId = Multiplayer.GetUniqueId(); 
		GD.Print($"unique ID {peerId}");
		EmitSignal(SignalName.PlayerConnected, peerId); 
		hostReady = true;
	}

	private void OnHostListPressed(long index) {
		string hostIP = HostList.GetItemText((int)index);
		GD.Print($"Attempting to join {hostIP}");
		MultiplayerManager.Instance.SendToHost(hostIP);
		MultiplayerManager.Instance.Joining(hostIP);
	}
	
	// Called every frame. 'delta' is the elapsed time since the previous frame.
	public override void _Process(double delta)
	{
		if (IPAddress != MultiplayerManager.Instance.IPA) { // Need to check if IP is already in the Item List
			GD.Print($"New IP Address: {MultiplayerManager.Instance.IPA}");
			IPAddress = MultiplayerManager.Instance.IPA;
			HostList.AddItem(IPAddress, null, true);
		}
		if (hostReady && clientReady) {
			GetTree().ChangeSceneToFile(GAMESCENE);
		}
	}

}
