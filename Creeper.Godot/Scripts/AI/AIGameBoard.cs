using AI.MCTS;
using Creeper.Core;
using Godot;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Security.Principal;
using System.Threading;
using System.Threading.Tasks;

public partial class AIGameBoard : GameBoard
{
	private CancellationTokenSource _cts;

	private const string MAIN_MENU_SCENE = "res://Scenes/Menu/MainMenu.tscn";

	int AIPlayer;

	Label AILoadingLabel;

	public override void _Ready()
	{
		base._Ready();

		AIPlayer = 1;

		AILoadingLabel = GetNode<Label>("Loading");
		AILoadingLabel.Visible = false;

		

		if(_game.State.ActivePlayer == AIPlayer)
		{
			MakeAIMove();
		}

		
	}

	public override void OnHoleClicked(int holeIndex)
	{

		// If no selection yet, only allow selecting a hole with a pin
		if (_selectedFrom == null)
		{
			if (GetPinOwnerAtHole(holeIndex) == AIPlayer)
				return;
		}

		base.OnHoleClicked(holeIndex);
		// Click same hole again -> cancel selection
		
		
		// MakeMove will be called automatically via _game.MoveExecuted event
	}

	public override async void MakeMove(int fromHole, int toHole)
	{
		// Clear selection
		_selectedFrom = null;
		ClearHighlights();

		// Animate the moved pin (based on new state)
		await AnimateMove(fromHole, toHole);

		// Ensure view matches truth (captures, etc.)
		RefreshBoardFromGame();
		RefreshOctagonTilesFromGame();

		// Ensure view matches truth (captures, etc.)
		RefreshBoardFromGame();
		RefreshOctagonTilesFromGame();

		
		UpdateGameOverState();

		if (_game.State.Phase == Phase.Playing && _game.State.ActivePlayer == AIPlayer)
		{
			await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
			MakeAIMove();
		}
	}

	private async void MakeAIMove()
	{
		AILoadingLabel.Visible = true;
		if (_game.State.Phase == Phase.Playing)
		{
			var difficulty = GetNode<GameData>("../GameData").Difficulty;
			var move = await Task.Run(()=> MCTS.mctsSearch(_game.State, _game.BoardDef, difficulty));
			_game.Move(move.Value.From,move.Value.To);
		}
		AILoadingLabel.Visible = false;
	}

}
