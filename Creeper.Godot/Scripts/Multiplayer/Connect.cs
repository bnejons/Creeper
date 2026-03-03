using Godot;
using System;
using System.Linq;
//----ChatGPT for using UdpClient and address broadcasting
using System.Net; 
using System.Net.Sockets;
using System.Text;
//---------------------------------------------------------

public partial class Connect : Node
{
	/*Most of the following code was learned from 
	https://docs.godotengine.org/en/stable/tutorials/networking/high_level_multiplayer.html*/

	[Signal]
	public delegate void PlayerConnectedEventHandler(int peerId); // Add player disconnect and server disconnect later
	
	[Export] private VBoxContainer buttonContainer;
	[Export] private Label label;
	
	// Set true once host and client machine are connected -> sends to GAMESCENE
	bool hostReady = false;
	bool clientReady = false;

	string IPAddress; // Do I need this??

	// Where to go after both machines connect and are ready to play
	private const string GAMESCENE = "res://Scenes/Multiplayer/MultiplayerGameBoard.tscn";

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

		// REMOVE THIS COMMENT
		// Line Edit help from https://forum.godotengine.org/t/how-do-i-make-a-lineedit-input-into-an-int/103629/2

		/* To Add...

        Multiplayer.PeerDisconnected += OnPlayerDisconnected;
        Multiplayer.ConnectionFailed += OnConnectionFail;
        Multiplayer.ServerDisconnected += OnServerDisconnected;
		*/
	}

	private void OnHostPressed() {

		MultiplayerManager.Instance.Hosting(); // Set me as host machine and retrieve my IP Address
		hostReady = true;
	}

	private void OnJoinPressed() {

		MultiplayerManager.Instance.Joining(); // Set me as client machine, join to this IP Address
		clientReady = true;

	}

	private void OnPlayerConnected(long id) { // When someone connected to me
		RpcId(id, MethodName.NewJoin);
	}

	[Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
	private void NewJoin() {
		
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
	
	// Called every frame. 'delta' is the elapsed time since the previous frame.
	public override void _Process(double delta)
	{
		if (hostReady && clientReady) {
			GetTree().ChangeSceneToFile(GAMESCENE);
		}
	}

}
