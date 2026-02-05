using Godot;
using System;
using System.Linq;

//	https://docs.godotengine.org/en/stable/tutorials/networking/high_level_multiplayer.html*/


public partial class MultiplayerManager : Node
{
	private const int Port = 31100; // Can be any* port
	private string IPAddress; //= "10.230.80.81"; // Change to your IP address (cmd -> ipconfig)
	public static MultiplayerManager Instance;


	// Called when the node enters the scene tree for the first time.
	public override void _Ready()
	{
		Instance = this;
	}

	// Create server 
	public Error Hosting() { 
		var peer = new ENetMultiplayerPeer();
		Error error = peer.CreateServer(Port, 1); // max num of connections = 1

		if (error != Error.Ok) {
			GD.Print(error);
			return error;
		}

		Multiplayer.MultiplayerPeer = peer;
		GD.Print("You are hosting");
		return Error.Ok;
	}

	// Create client
	public Error Joining() {
		var peer = new ENetMultiplayerPeer();
		IPAddress = GetIP();
		Error error = peer.CreateClient(IPAddress, Port);

		if (error != Error.Ok) {
			GD.Print(error);
			return error;
		}

		Multiplayer.MultiplayerPeer = peer;
		GD.Print("You are joining");
		return Error.Ok;
	}

	// softkitchen 08/2024 https://forum.godotengine.org/t/how-to-get-local-ip-address/10399/3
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
