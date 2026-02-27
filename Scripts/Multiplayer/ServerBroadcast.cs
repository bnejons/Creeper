//====ChatGPT=========
using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
//=================


// THIS FILE WILL MOST LIKELY NOT BE USED IN THE FINAL GAME, WAS USED FOR TESTING
//-------------------------------------------------------------------------------

using System.Threading.Tasks; // For Tasks

using Godot;
using System.Collections.Generic;

public partial class ServerBroadcast : Node
{
    UdpClient udp;
    IPEndPoint remoteEP;
    
    public override void _Ready()
    {
        udp = new UdpClient(3110);
        remoteEP = new IPEndPoint(IPAddress.Any, 0);

        GD.Print("Listening for broadcast...");
        Task.Run(() => ListenLoop());
    }

    void ListenLoop() {
        while (true) {
            byte[] data = udp.Receive(ref remoteEP);
            string message = Encoding.UTF8.GetString(data);

            GD.Print($"Received: {message}");
            GD.Print($"From: {remoteEP.Address}");
            SendToClient();
        }
    }

    void SendToClient() {

        byte[] data = Encoding.UTF8.GetBytes("Hello from host!");
        udp.Send(data, data.Length, remoteEP);
        GD.Print("Sent Response");

    }

    public override void _Process(double delta)
    {
        
    }
}