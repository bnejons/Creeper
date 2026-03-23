using AI.MCTS;
using Creeper.Core;
using Godot;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Threading;
using System.Threading.Tasks;

public partial class AIGameBoard : GameBoard
{
	private const string MAIN_MENU_SCENE = "res://Scenes/Menu/MainMenu.tscn";

	int AIPlayer;

	Label AILoadingLabel;
	Button Hint;
	Label HintText;


	public override void _Ready()
	{
		base._Ready();
		
		_game = new Game();

		AIPlayer = 1;

		AILoadingLabel = GetNode<Label>("Loading");
		AILoadingLabel.Visible = false;

		Hint = GetNode<Button>("Hint");

		HintText = GetNode<Label>("HintText");
		HintText.Visible = false;


		if (HolesLayer == null)
			HolesLayer = GetNode<TileMapLayer>("Holes");

		if (TilesLayer == null)
			TilesLayer = GetNode<TileMapLayer>("Tiles");

		HolesLayer.ZAsRelative = false;
		HolesLayer.ZIndex = HolesLayerZIndex;

		BuildOctagonMapsFromTilesLayer();
		RefreshOctagonTilesFromGame();

		BuildHoleMaps();
		SpawnPinsFromGameState();

		if (UndoButton != null)
			UndoButton.Pressed += OnUndoPressed;

		if (MainMenuButton != null)
			MainMenuButton.Pressed += OnMainMenuPressed;

		_game.MoveExecuted += MakeMove;
		_game.MoveComplete += ShowHint;

		UpdateGameOverState();
		UpdateUndoButtonState();

		if(_game.State.ActivePlayer == AIPlayer)
		{
			MakeAIMove();
		}
		
		_pauseMenu = GetNode<Control>("UI/PauseMenu");
		
		var resume = GetNode<Button>("UI/PauseMenu/Center/MenuPanel/VBox/ResumeButton");
		var mainMenuPause = GetNode<Button>("UI/PauseMenu/Center/MenuPanel/VBox/MainMenuButton");

		resume.Pressed += OnResumePressed;
		mainMenuPause.Pressed += OnMainMenuPausePressed;
		
		var restartGameOver = GetNode<Button>("UI/GameOverMenu/Center/MenuPanel/VBox/RestartButton");
		var mainMenuGameOver = GetNode<Button>("UI/GameOverMenu/Center/MenuPanel/VBox/MainMenuButton");

		restartGameOver.Pressed += () =>
		{
			GetTree().Paused = false;
			_isPaused = false;
			GetTree().ReloadCurrentScene();
		};

		mainMenuGameOver.Pressed += () =>
		{
			GetTree().Paused = false;
			_isPaused = false;
			GetTree().ChangeSceneToFile(MAIN_MENU_SCENE);
		};

		ShowHint();
		
		var pauseButton = GetNode<Button>("PauseButton");
		pauseButton.Pressed += TogglePause;
	}

	public override void OnHoleClicked(int holeIndex)
	{

		// If no selection yet, only allow selecting a hole with a pin
		if (_selectedFrom == null)
		{
			if (!PinAtHole(holeIndex))
				return;

			if (GetPinOwnerAtHole(holeIndex) != _game.State.ActivePlayer)
				return;

			if (GetPinOwnerAtHole(holeIndex) == AIPlayer)
				return;

			_selectedFrom = holeIndex;
			HighlightFrom(holeIndex);
			return;
		}

		// Click same hole again -> cancel selection
		if (_selectedFrom == holeIndex)
		{
			_selectedFrom = null;
			ClearHighlights();
			return;
		}

		// Attempt move
		var result = _game.Move(_selectedFrom.Value, holeIndex);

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

		ShowHint();
		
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

	private async void HintMove()
	{
		//var difficulty = GetNode<GameData>("../GameData").Difficulty;
		HintText.Visible = true;
		//_game.Move(move.Value.From,move.Value.To);
	}

	public async void ShowHint()
	{
		Hint.Visible = false;
		HintText.Visible = false;
		var move = await Task.Run(()=> MCTS.mctsSearch(_game.State, _game.BoardDef, Difficulty.Hard));
		if (move.HasValue) {
			await Task.Run(()=> Thread.Sleep(10000)); //Need to cancel this when a move is made
			HintText.Text = $"From: {move.Value.From}, To: {move.Value.To}";
		}
		Hint.Visible = true;
	}
}
