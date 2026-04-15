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

	Difficulty difficulty;


	private const string MAIN_MENU_SCENE = "res://Scenes/Menu/MainMenu.tscn";

	int AIPlayer;
	int _userPlayer;

	protected override bool IsAITurn => _game.State.ActivePlayer == AIPlayer;

	Label AILoadingLabel;

	Godot.Timer MoveDelay;

	public override void _Ready()
	{
		base._Ready();

		var gameData = GetNode<GameData>("/root/GameData");
		int userPlayer = gameData.UserPlayer;
		_userPlayer = userPlayer;
		AIPlayer = userPlayer == 0 ? 1 : 0;

		AILoadingLabel = GetNode<Label>("Loading");
		AILoadingLabel.Visible = false;

		difficulty = gameData.Difficulty;

		MoveDelay = GetNode<Godot.Timer>("EasyMoveDelay");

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
		base.MakeMove(fromHole, toHole);

		if (_game.State.Phase == Phase.Playing && _game.State.ActivePlayer == AIPlayer)
		{
			await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
			if (!IsInstanceValid(this)) return;
			if (difficulty == Difficulty.Easy)
			{
				MoveDelay.Start();
			}
			else {
				MakeAIMove();
			}

		}
	}

	public override void ShowGameOverMenu()
	{
		var menu = GetNode<Control>("UI/GameOverMenu");
		var label = GetNode<Label>("UI/GameOverMenu/GameOver/Panel/VBoxContainer/WinnerLabel");

		if (_game.State.WinnerPlayer.HasValue)
		{
			var gameData = GetNode<GameData>("/root/GameData");
			label.Text = _game.State.WinnerPlayer.Value == _userPlayer ? "YOU WIN!" : "YOU LOSE";
			gameData.win = _game.State.WinnerPlayer.Value == _userPlayer;

		}
		else
		{
			label.Text = "Draw!";
		}

		_viewingBoardAfterGameOver = false;
		_pauseMenu.Visible = false;
		if (_pauseButton != null) _pauseButton.Visible = false;
		menu.Visible = true;
		GetTree().Paused = true;
		_isPaused = true;
	}

	public override void _UnhandledInput(InputEvent e)
	{
		if (e is InputEventKey key && key.Pressed && key.CtrlPressed && _game.State.Phase == Phase.Playing)
		{
			if (key.Keycode == Key.W)
			{
				GetViewport().SetInputAsHandled();
				_game.State.WinnerPlayer = _userPlayer;
				_game.State.Phase = Phase.GameOver;
				_game.State.EndReason = "WinConditionMet";
				_cts?.Cancel();
				UpdateGameOverState();
				return;
			}
			if (key.Keycode == Key.L)
			{
				GetViewport().SetInputAsHandled();
				_game.State.WinnerPlayer = AIPlayer;
				_game.State.Phase = Phase.GameOver;
				_game.State.EndReason = "WinConditionMet";
				_cts?.Cancel();
				UpdateGameOverState();
				return;
			}
		}

		base._UnhandledInput(e);
	}

	public override void TogglePause()
	{
		base.TogglePause();
		if (UndoButton != null) UndoButton.Visible = false;
	}

	private async void MakeAIMove()
	{
		AILoadingLabel.Visible = true;
		if (_game.State.Phase == Phase.Playing)
		{
			var move = await Task.Run(()=> MCTS.mctsSearch(_game.State, _game.BoardDef, difficulty));
			if (!IsInstanceValid(this)) return;
			_game.Move(move.Value.From,move.Value.To);

			HintTimer.Stop();
			PregeneratedMove();
			HintTimer.Start();
			ClearHintHighlight();
			_hintToHole = -1;
			_hintFromHole = -1;
			_hintPin = null;
		}
		AILoadingLabel.Visible = false;
	}

}
