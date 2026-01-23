using Godot;
using System;

public partial class Connect : Node
{

	[Signal]
	public delegate void PlayerConnectedEventHandler(int peerId); // Add player disconnect and server disconnect later
	private const int Port = 31100; // Can be any* port
	private const string IPAddress = "10.230.240.234"; // Change to your IP address (cmd -> ipconfig)
	

	// Called when the node enters the scene tree for the first time.
	public override void _Ready()
	{
        Multiplayer.PeerConnected += OnPlayerConnected;
        Multiplayer.ConnectedToServer += OnConnectOk;
		GD.Print("Press H to Host\nPress C to Join");

		//Instance = this;
        // Multiplayer.PeerDisconnected += OnPlayerDisconnected;
        // Multiplayer.ConnectionFailed += OnConnectionFail;
        // Multiplayer.ServerDisconnected += OnServerDisconnected;
	}

	private void OnPlayerConnected(long id) {
		RpcId(id, MethodName.NewJoin);
	}

	// Remote Procedure Call (RPC): called from server and ran on client, or vice versa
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
		Rpc("SendState", "Luis"); // Sending "Luis" to Server/Host
	}

	[Rpc(MultiplayerApi.RpcMode.AnyPeer)]
	private void SendState(string state) {
		GD.Print($"Hi my name is {state}"); // Prints on Server computer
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


	public override void _Input(InputEvent @event) {
		if (@event is InputEventKey keyEvent) {
			if (keyEvent.Pressed && keyEvent.Keycode == Key.H) {
				Hosting();
			}
			else if (keyEvent.Pressed && keyEvent.Keycode == Key.C) {
				Joining();
			}
		}
	}

	// Called every frame. 'delta' is the elapsed time since the previous frame.
	public override void _Process(double delta)
	{
	}
}
