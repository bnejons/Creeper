using Godot;
using System;

public partial class Connect : Node
{
	/*Most of the following code was learned from 
	https://docs.godotengine.org/en/stable/tutorials/networking/high_level_multiplayer.html*/

	[Signal]
	public delegate void PlayerConnectedEventHandler(int peerId); // Add player disconnect and server disconnect later
	private const int Port = 31100; // Can be any* port
	private const string IPAddress = "10.35.161.22"; // Change to your IP address (cmd -> ipconfig)
	
	[Export] private VBoxContainer buttonContainer;
	[Export] private LineEdit lineEdit;

	// Called when the node enters the scene tree for the first time.
	public override void _Ready()
	{
        Multiplayer.PeerConnected += OnPlayerConnected;
        Multiplayer.ConnectedToServer += OnConnectOk;
		
		// Originally used for testing, could probably be deleted
		// GD.Print("Press H to Host\nPress C to Join");

		// Button stuff came from https://docs.godotengine.org/en/stable/classes/class_button.html#class-button
		var buttonHost = new Button();
    	buttonHost.Text = "Host";
    	buttonHost.Pressed += () => Hosting();
    	buttonContainer.AddChild(buttonHost);
		
		var buttonJoin = new Button();
		buttonJoin.Text = "Join";
		buttonJoin.Pressed += () => Joining();
		buttonContainer.AddChild(buttonJoin);

		var buttonSendState = new Button();
		buttonSendState.Text = "Send Hello";
		buttonSendState.Pressed += SendText; 
		buttonContainer.AddChild(buttonSendState);

		// Line Edit help from https://forum.godotengine.org/t/how-do-i-make-a-lineedit-input-into-an-int/103629/2
		lineEdit.TextSubmitted += InputText;

		//Instance = this;
        // Multiplayer.PeerDisconnected += OnPlayerDisconnected;
        // Multiplayer.ConnectionFailed += OnConnectionFail;
        // Multiplayer.ServerDisconnected += OnServerDisconnected;
	}

	private void InputText(string text) {
		Rpc("SendMessage", text);
	}

	[Rpc(MultiplayerApi.RpcMode.AnyPeer)]
	private void SendMessage(string text) {
		GD.Print($"Other player sent {text}");
	}

	private void SendText() {
		Rpc("SayHello");
	}

	// Remote Procedure Call (RPC): called from server and ran on client, or vice versa
	[Rpc(MultiplayerApi.RpcMode.AnyPeer)]
	private void SayHello() {
		GD.Print($"Hello from your network peer!");
	}

	private void OnPlayerConnected(long id) {
		RpcId(id, MethodName.NewJoin);
	}

	[Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
	private void NewJoin() {
		int newPlayerId = Multiplayer.GetRemoteSenderId();
		GD.Print($"new sender ID: {newPlayerId}");
		EmitSignal(SignalName.PlayerConnected, newPlayerId);
	}

	// triggers when client connects to server
	private void OnConnectOk() {
		int peerId = Multiplayer.GetUniqueId(); // Returns the unique ID of this MultiplayerPeer
		GD.Print($"unique ID {peerId}");
		EmitSignal(SignalName.PlayerConnected, peerId); 
	}

	// Create server 
	private Error Hosting() { 
		var peer = new ENetMultiplayerPeer();
		Error error = peer.CreateServer(Port, 1); // max num of connections = 1

		if (error != Error.Ok) {
			GD.Print(error);
			return error;
		}

		Multiplayer.MultiplayerPeer = peer;
		GD.Print("good host boy");
		return Error.Ok;
	}

	// Create client
	private Error Joining() {
		var peer = new ENetMultiplayerPeer();
		Error error = peer.CreateClient(IPAddress, Port);

		if (error != Error.Ok) {
			GD.Print(error);
			return error;
		}

		Multiplayer.MultiplayerPeer = peer;
		GD.Print("good client boy");
		return Error.Ok;
	}


	// public override void _Input(InputEvent @event) {
	// 	if (@event is InputEventKey keyEvent) {
	// 		if (keyEvent.Pressed && keyEvent.Keycode == Key.H) {
	// 			Hosting();
	// 		}
	// 		else if (keyEvent.Pressed && keyEvent.Keycode == Key.C) {
	// 			Joining();
	// 		}
	// 	}
	// }

	// Called every frame. 'delta' is the elapsed time since the previous frame.
	public override void _Process(double delta)
	{
	}
}
