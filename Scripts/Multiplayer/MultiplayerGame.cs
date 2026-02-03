using Godot;
using System;
using System.Text; // for StringBuilder tests
using Creeper.Core; // Game.cs namespace

public partial class MultiplayerGame : Node
{

	[Export] private LineEdit lineEdit;
	private Game game;
	private bool myTurn = false;

	// Called when the node enters the scene tree for the first time.
	public override void _Ready()
	{
		if (Multiplayer.IsServer()) {
			myTurn = true;
			game = new Game();
			GD.Print($"Initial board: \n{glue()}");
			Rpc("SendGame", glue());
		}
		
		// Line Edit help from https://forum.godotengine.org/t/how-do-i-make-a-lineedit-input-into-an-int/103629/2
		lineEdit.TextSubmitted += InputText;

	}

	[Rpc(MultiplayerApi.RpcMode.AnyPeer)]
	private void SendGame(string gameState) {
		GD.Print(gameState);
	}

	private void InputText(string text) {
		// Turn input move into move for Game.cs (2 integers)
		string[] parts = text.Split(':');
		int from = int.Parse(parts[0]);
		int to = int.Parse(parts[1]);

		if (Multiplayer.IsServer()) {
			makeMove(from, to);
			Rpc("SendClientMove", from, to, glue());
		}
		else {
			Rpc("SendHostMove", from, to);
		}
		myTurn = false;
	}

	[Rpc(MultiplayerApi.RpcMode.AnyPeer)]
	private void SendClientMove(int from, int to, string gameState) {
		GD.Print($"Server player sent their move: {from}:{to} \nBoard now looks like \n{gameState}");
		myTurn = true;
	}

	[Rpc(MultiplayerApi.RpcMode.AnyPeer)]
	private void SendHostMove(int from, int to) {
		GD.Print($"Client player sent their move: {from}:{to}");
		makeMove(from, to);
		myTurn = true;
	}

	private void makeMove(int from, int to) {
		game.Move(from, to);
		GD.Print($"New move -- {from}:{to} -- Board now... \n{glue()}");
	}

	private string glue() {
		StringBuilder sb = new StringBuilder();
		string s = "";
		foreach (var i in game.State.Pins) {
//			GD.Print($"Pin ID = {i.PinId}; Player = {i.OwnerPlayer}; Hole ID = {i.HoleId}");
			s = $"Pin ID = {i.PinId}; Player = {i.OwnerPlayer}; Hole ID = {i.HoleId} \n";
			sb.Append(s);
		}

		return sb.ToString();

	}

	// Called every frame. 'delta' is the elapsed time since the previous frame.
	public override void _Process(double delta)
	{
		if (myTurn == true) {lineEdit.SetEditable(true);}
		else {lineEdit.SetEditable(false);}
	}
}
