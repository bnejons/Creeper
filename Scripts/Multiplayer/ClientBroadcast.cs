//========ChatGPT====
using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
//====================


// THIS FILE WILL MOST LIKELY NOT BE USED IN THE FINAL GAME, WAS USED FOR TESTING
//-------------------------------------------------------------------------------

using System.Threading.Tasks; // For Tasks


using Godot;

public partial class ClientBroadcast : Node
{
    UdpClient udp;
    IPEndPoint endPoint;
    IPEndPoint remoteEP;

    public override void _Ready()
    {
        udp = new UdpClient();
        udp.EnableBroadcast = true;

        byte[] data = Encoding.UTF8.GetBytes("Hello from client!");

        endPoint = new IPEndPoint(IPAddress.Broadcast, 3110);

        udp.Send(data, data.Length, endPoint);

        GD.Print("Broadcast sent.");

        Task.Run(() => Listen());

    }

    void Listen() {

        GD.Print("Listening");
        remoteEP = new IPEndPoint(IPAddress.Any, 0);

        byte[] data = udp.Receive(ref remoteEP);
        string message = Encoding.UTF8.GetString(data);

        GD.Print($"Received: {message}");
        GD.Print($"From: {remoteEP.Address}");
    
    }

    public override void _Process(double delta)
    {

    }
}