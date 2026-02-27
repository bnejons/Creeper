// // Code used from https://docs.godotengine.org/en/stable/classes/class_packetpeerudp.html

// using Godot;

// public partial class Broadcast : Node
// {
//     var socket = new PacketPeerUdp();
//     // Server
//     socket.SetDestAddress("127.0.0.1", 789);
//     socket.PutPacket("Time to stop".ToAsciiBuffer());

//     // Client
//     while (socket.Wait() == OK)
//     {
//         string data = socket.GetPacket().GetStringFromASCII();
//         if (data == "Time to stop")
//         {
//             return;
//         }
//     }
// }