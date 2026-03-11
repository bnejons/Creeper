using Godot;
using System.Linq;

//====ChatGPT FOR BROADCASTING=========
using System;
using System.Net;
using System.Net.Sockets;
using System.Text;

/*
----------------------------------------------------------------------------------
Nearly all of the BROADCASTING code was written with the assistance of ChatGPT. 
I had asked ChatGPT for help developing a way for two computers to connect on
the network without manually putting in the IP address. It told me to use UDP 
packets and broadcast them and extract the IP address from the sender, that 
way, I can then connect them using the regular MultiplayerPeer and they can 
send RPC calls to one another. 
----------------------------------------------------------------------------------*/

//=====================================

using System.Threading.Tasks; // For Tasks

//	https://docs.godotengine.org/en/stable/tutorials/networking/high_level_multiplayer.html*/


public partial class MultiplayerManager : Node
{
	private const int Port = 3110; // Can be any* port
	public string IPA = ""; 
	public string USERNAME;
	public static MultiplayerManager Instance;

	//======================== SERVER/CLIENT BROADCAST
	UdpClient udp;
    IPEndPoint endPoint;
    IPEndPoint remoteEP;
	//========================


	// Called when the node enters the scene tree for the first time.
	public override void _Ready()
	{
		Instance = this;
	}

	public void HostBroadcast(string usr) {

		USERNAME = usr;

		udp = new UdpClient(3110);

        remoteEP = new IPEndPoint(IPAddress.Any, 0);

        GD.Print("Listening for broadcast...");

        Task.Run(() => ListenLoop());
	}

	public void ClientBroadcast() {
		udp = new UdpClient();

        udp.EnableBroadcast = true;

        CheckForHosts();

        Task.Run(() => Listen());
	}

	public void CheckForHosts() {
		byte[] data = Encoding.UTF8.GetBytes("Hello from client!");

        endPoint = new IPEndPoint(IPAddress.Broadcast, 3110);

        udp.Send(data, data.Length, endPoint);

        GD.Print("Client sent new broadcast");
	}

	//======================== CLIENT BROADCAST
	private void Listen() {

		while (true) {
			GD.Print("Listening");
			remoteEP = new IPEndPoint(IPAddress.Any, 0);

			byte[] data = udp.Receive(ref remoteEP);
			USERNAME = Encoding.UTF8.GetString(data);

			GD.Print($"Received: {USERNAME}");
			GD.Print($"From: {remoteEP.Address}");

			// This is where we extract the IP of the Host
			IPA = remoteEP.Address.ToString();
		}
    }
	
	//========================

	public void EndBroadcast() {
		GD.Print("Ending Broadcast\n");
		// Get out of the listen loops
		udp.Close(); 
		udp.Dispose(); 
	}

	public void CancelBroadcast() {
		GD.Print("Canceling Broadcast\n");
		udp.Close();
		udp.Dispose();

		if (Multiplayer.MultiplayerPeer != null)
    	{
        	Multiplayer.MultiplayerPeer.Close();
        	Multiplayer.MultiplayerPeer = null;
        	GD.Print("Multiplayer reset");
    	}
		IPA = "";
		USERNAME = "";
		
	}

	public void SendToHost(string HostIP) {
		byte[] data = Encoding.UTF8.GetBytes("End Broadcast");

		endPoint = new IPEndPoint(IPAddress.Parse(HostIP), Port);

		udp.Send(data, data.Length, endPoint);

		GD.Print("Sent host an end request");

		EndBroadcast();
	}

	// Create server 
	public Error Hosting() {	// (out string ip) 

		//======================== SERVER BROADCAST
		// udp = new UdpClient(3110);
        // remoteEP = new IPEndPoint(IPAddress.Any, 0);

        // GD.Print("Listening for broadcast...");
        // Task.Run(() => ListenLoop());
		
		// udp.Close(); // Attempt to clean up
		// udp.Dispose(); // Attempt to clean up
		//========================

		var peer = new ENetMultiplayerPeer();
		Error error = peer.CreateServer(Port, 1); // max num of connections = 1

		if (error != Error.Ok) {
			GD.Print(error);
			//ip = ""; // No longer needed??
			return error;
		}

		Multiplayer.MultiplayerPeer = peer;
		GD.Print("You are hosting");

		// ip = GetIP(); // No longer needed??

		return Error.Ok;
	}

	//======================== SERVER BROADCAST
	void ListenLoop() {
        while (true) {
            byte[] data = udp.Receive(ref remoteEP);
            string message = Encoding.UTF8.GetString(data);

            GD.Print($"Received: {message}");
            GD.Print($"From: {remoteEP.Address}"); 

			if (message == "End Broadcast") {
				EndBroadcast();
				return;
			}

            SendToClient();
        }
    }

	void SendToClient() {

        byte[] data = Encoding.UTF8.GetBytes(USERNAME);
        udp.Send(data, data.Length, remoteEP);
        GD.Print("Sent Username");

    }

	//======================== 

	// Create client
	public Error Joining(string HostIP) {

		//======================== CLIENT BROADCAST
		// udp = new UdpClient();
        // udp.EnableBroadcast = true;

        // byte[] data = Encoding.UTF8.GetBytes("Hello from client!");

        // endPoint = new IPEndPoint(IPAddress.Broadcast, 3110);

        // udp.Send(data, data.Length, endPoint);

        // GD.Print("Broadcast sent.");

        // Task.Run(() => Listen());
		//========================

		// udp.Close(); // Attempt to clean up?
		// udp.Dispose(); // Attempt to clean up?

		var peer = new ENetMultiplayerPeer();
		//IPAddress = GetIP();
		Error error = peer.CreateClient(HostIP, Port);

		if (error != Error.Ok) {
			GD.Print(error);
			return error;
		}

		Multiplayer.MultiplayerPeer = peer;
		GD.Print("You are joining");
		return Error.Ok;
	}


	// softkitchen 08/2024 https://forum.godotengine.org/t/how-to-get-local-ip-address/10399/3
	// Unsure if this function is needed anymore, keeping it here anyway for now
	public string GetIP()
	{
    	return IP.GetLocalAddresses().First(IsLocalIP);
    	bool IsLocalIP(string ip)
    	{
        	if (!ip.Contains('.'))
        	{
            	return false;
        	}

        	var segments = Array.ConvertAll(ip.Split('.'), int.Parse);
        
	        // 10.0.0.0 to 10.255.255.255
    	    if (segments[0] == 10)
        	{
            	return true;
	        }

    	    // 172.16.0.0 to 172.31.255.255
        	if (segments[0] == 172 &&
            	segments[1] >= 16 && segments[1] <= 31)
        	{
            	return true;
        	}
        
	        // 192.168.0.0 to 192.168.255.255 
    	    if (segments[0] == 192 && segments[1] == 168)
        	{
            	return true;
        	}

        	return false;
    	}
	}

	// Called every frame. 'delta' is the elapsed time since the previous frame.
	public override void _Process(double delta)
	{
	}
}
