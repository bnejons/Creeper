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

		game = new Game();
		GD.Print($"Initial board: \n{glue()}");

		if (Multiplayer.IsServer()) {
			myTurn = true;
			GD.Print("Your turn");
		}
		else {
			myTurn = false;	
			GD.Print("Waiting for opponent...");
		}
		
		// Line Edit help from https://forum.godotengine.org/t/how-do-i-make-a-lineedit-input-into-an-int/103629/2
		lineEdit.TextSubmitted += InputText;

	}

	private void InputText(string text) {
		// Turn input move into move for Game.cs (2 integers)
		// Asked ChatGpt "if I had a string that was "5:3" how could I easily turn the string into two integers (the 5 and the 3)"
		string[] parts = text.Split(':');
		int from = int.Parse(parts[0]);
		int to = int.Parse(parts[1]);

		if (makeMove(from, to) == false) {
			GD.Print("Error");
			return;
		} 
		Rpc("SendMove", from, to);

		myTurn = false;
	}

	[Rpc(MultiplayerApi.RpcMode.AnyPeer)]
	private void SendMove(int from, int to) {
		makeMove(from, to);
		myTurn = true;
	}

	private bool makeMove(int from, int to) {
		MoveResult moveResult = game.Move(from, to);
		if (moveResult.Success == false) {
			GD.Print($"Error placing move: {moveResult.Reason}");
			return false;
		}
		GD.Print($"New move! {from}:{to} \nBoard now looks like\n{glue()}");
		return true;
	}

	private string glue() {
		StringBuilder sb = new StringBuilder();
		string s = "";
		foreach (var i in game.State.Pins) {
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
