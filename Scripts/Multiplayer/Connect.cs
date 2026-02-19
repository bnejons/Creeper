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
	[Export] private LineEdit lineEdit;
	[Export] private Label label;
	
	bool hostReady = false;
	bool clientReady = false;
	string IPAddress;

	// private UdpClient udp; //gpt
	// private float timer = 0f; //gpt
	// private UdpClient listener;

	// Called when the node enters the scene tree for the first time.
	public override void _Ready()
	{
        Multiplayer.PeerConnected += OnPlayerConnected;
        Multiplayer.ConnectedToServer += OnConnectOk;

		// Button stuff came from https://docs.godotengine.org/en/stable/classes/class_button.html#class-button
		var buttonHost = new Button();
    	buttonHost.Text = "Host";
    	buttonHost.Pressed += OnHostPressed;
    	buttonContainer.AddChild(buttonHost);
		
		var buttonJoin = new Button();
		buttonJoin.Text = "Join";
		buttonJoin.Pressed += OnJoinPressed;
		buttonContainer.AddChild(buttonJoin);

		var buttonSendState = new Button();
		buttonSendState.Text = "Send Hello";
		buttonSendState.Pressed += SendText; 
		buttonContainer.AddChild(buttonSendState);

		label.Text = "Enter IP Adress to join";

		// Line Edit help from https://forum.godotengine.org/t/how-do-i-make-a-lineedit-input-into-an-int/103629/2
		lineEdit.TextSubmitted += InputText;

		//Instance = this;
        // Multiplayer.PeerDisconnected += OnPlayerDisconnected;
        // Multiplayer.ConnectionFailed += OnConnectionFail;
        // Multiplayer.ServerDisconnected += OnServerDisconnected;
	}

	private void OnHostPressed() {
		MultiplayerManager.Instance.Hosting(out IPAddress);
		label.Text = IPAddress;
		hostReady = true;
		// udp = new UdpClient();
		// udp.EnableBroadcast = true;
	}

	private void OnJoinPressed() {
		// listener = new UdpClient(31100); // gpt
		// listener.Client.Blocking = false; // gpt
		if (IPAddress == ""); {return;}
		MultiplayerManager.Instance.Joining(IPAddress);
		clientReady = true;
	}

	private void InputText(string text) {
		//Rpc("SendMessage", text);
		GD.Print($"Input text {text}");
		IPAddress = text;
		MultiplayerManager.Instance.Joining(IPAddress);
		clientReady = true;
	}

	// [Rpc(MultiplayerApi.RpcMode.AnyPeer)]
	// private void SendMessage(string text) {
	// 	GD.Print($"Other player sent {text}");
	// }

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
		clientReady = true;
	}

	// triggers when client connects to server
	private void OnConnectOk() {
		int peerId = Multiplayer.GetUniqueId(); // Returns the unique ID of this MultiplayerPeer
		GD.Print($"unique ID {peerId}");
		EmitSignal(SignalName.PlayerConnected, peerId); 
		hostReady = true;
	}

	// // Asked ChatGpt about how to get a host's IP address automatically (no manual input)
	// public void HostBroadcast() {
	// 	//UdpClient udp = new UdpClient();
	// 	//udp.EnableBroadcast = true;

	// 	byte[] data = Encoding.UTF8.GetBytes("MY_GAME_HOST");
	// 														//Broadcast
	// 	udp.Send(data, data.Length, new IPEndPoint(IPAddress.Loopback, 31100));
	// }

	// // Asked ChatGpt about how to get a host's IP address automatically (no manual input)
	// public void ClientListen() {
	// 	//UdpClient listener = new UdpClient(31100);
	// 	GD.Print("We just entered ClientListen");
	// 	if (listener.Available > 0) {
	// 		GD.Print("listener found things available");
	// 		IPEndPoint ep = new IPEndPoint(IPAddress.Any, 31100);
	// 		GD.Print("Created new ep, waiting to receive...");
	// 		byte[] data = listener.Receive(ref ep);
	// 		GD.Print("Received!");

	// 		string msg = Encoding.UTF8.GetString(data);

	// 		GD.Print("Found host at: " + ep.Address);
	// 	}
	// }
	
	// Called every frame. 'delta' is the elapsed time since the previous frame.
	public override void _Process(double delta)
	{
		if (hostReady && clientReady) {
			GetTree().ChangeSceneToFile("res://Scripts/Multiplayer/MultiplayerGame.tscn");
		}
		// else {		// Testing Broadcasting
		// 	timer += (float)delta; //gpt
		// 	if (timer >= 1f) {
		// 		timer = 0f;
		// 		if (hostReady) {
		// 			HostBroadcast();
		// 		}
		// 		else if (clientReady) {
		// 			ClientListen();
		// 		}
		// 	}
		// }
	}

}
