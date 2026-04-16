using Creeper.Core;
using Godot;
using System.Collections.Generic;
using System.Threading.Tasks;
using AI.MCTS;
using System.Threading;
using System;
public partial class GameBoard : Node2D
{
	private const string MAIN_MENU_SCENE = "res://Scenes/Menu/MainMenu.tscn";

	// --- Exports: Layers ---

	[Export] public TileMapLayer HolesLayer = default!;
	[Export] public TileMapLayer TilesLayer = default!;

	// --- Exports: Scenes ---

	[Export] public PackedScene Player1PinScene = default!;   // green
	[Export] public PackedScene Player2PinScene = default!;   // purple
	[Export] public PackedScene Player1TileScene = default!;
	[Export] public PackedScene Player2TileScene = default!;
	[Export] public PackedScene ValidMoveHighlightScene = default!;
	[Export] public PackedScene HintHighlightScene = default!;
	[Export] public PackedScene BulletScene = default!;

	// --- Exports: UI ---

	[Export] public Button UndoButton = default!;
	[Export] public Button? MainMenuButton = default!;

	// --- Exports: Visual Tuning ---

	[Export] public Vector2 PinWorldOffset = new(0, 32);
	[Export] public Vector2 TileWorldOffset = new(0, 32);
	[Export] public Vector2 ValidMoveWorldOffset = new(0, 32);
	[Export] public int TileZIndex = 10;
	[Export] public int HolesLayerZIndex = 20;
	[Export] public int PinZIndex = 30;
	[Export] public int ValidMoveZIndex = 40;

	[Signal] public delegate void MoveEventHandler(int fromHole, int toHole);

	// --- Exports: Sound Effects ---

	[Export] public AudioStreamPlayer GreenHoleAudio1 = default!;
	[Export] public AudioStreamPlayer GreenHoleAudio2 = default!;
	[Export] public AudioStreamPlayer GreenHoleAudio3 = default!;
	[Export] public AudioStreamPlayer GreenHoleAudio4 = default!;
	[Export] public AudioStreamPlayer GreenPinAudio1 = default!;
	[Export] public AudioStreamPlayer GreenPinAudio2 = default!;
	[Export] public AudioStreamPlayer GreenPinAudio3 = default!;
	[Export] public AudioStreamPlayer GreenPinAudio4 = default!;

	[Export] public AudioStreamPlayer PurplePinAudio1 = default!;
	[Export] public AudioStreamPlayer PurplePinAudio2 = default!;
	[Export] public AudioStreamPlayer PurplePinAudio3 = default!;	
	[Export] public AudioStreamPlayer PurplePinAudio4 = default!;	
	[Export] public AudioStreamPlayer PurpleHoleAudio = default!;	

	[Export] public AudioStreamPlayer CaptureNewAudio1 = default!;
	[Export] public AudioStreamPlayer CaptureNewAudio2 = default!;
	[Export] public AudioStreamPlayer CaptureNewAudio3 = default!;
	[Export] public AudioStreamPlayer CaptureNewAudio4 = default!;

	[Export] public AudioStreamPlayer CaptureOppAudio1 = default!;

	[Export] public AudioStreamPlayer CapturePinAudio1 = default!;
	[Export] public AudioStreamPlayer CapturePinAudio2 = default!;

	[Export] public AudioStreamPlayer GreenDeathAudio1 = default!;
	[Export] public AudioStreamPlayer GreenDeathAudio2 = default!;
	[Export] public AudioStreamPlayer PurpleDeathAudio1 = default!;

	bool AudioPerTurn = false; // For RefreshOctagonTilesFromGame(), so only one audio is triggered inside the looping.
	
	// --- Fields ---

	protected readonly Dictionary<int, Vector2I> _holeIndexToCell = new();
	protected readonly Dictionary<Vector2I, int> _cellToHoleIndex = new();
	protected readonly Dictionary<int, Vector2I> _octIndexToCell = new();
	protected readonly Dictionary<int, Node2D> _octIndexToTileNode = new();
	protected readonly Dictionary<int, Node2D> _validMoveFxByHole = new();
	protected readonly Dictionary<int, Pin> _pinIdToNode = new();

	private Node2D _hintHighlightNode = null;
	protected int _hintToHole = -1;
	protected int _hintFromHole = -1;
	protected Pin _hintPin = null;

	private AI.MCTS.Action? _pregeneratedMove;

	protected Game _game = default!;
	protected int? _selectedFrom = null;
	private Pin? _selectedPin = null;
	private bool _gameOverAnnounced = false;
	protected bool _viewingBoardAfterGameOver = false;

	protected bool _isAnimatingMove = false;

	protected Button Hint;
	protected Button _pauseButton;

	public Godot.Timer HintTimer;

	protected virtual bool IsAITurn => false;

	// Turn timer
	public Label _turnTimerLabel;

	private float _turnTimeLeft;
	private bool _turnTimerRunning;

	// Animation speed — read live so mid-game changes take effect immediately
	private float AnimMult => GetNode<GameData>("/root/GameData").AnimationSpeed switch { 0 => 0f, 2 => 0.5f, _ => 1f };

	protected Control _pauseMenu;
	protected bool _isPaused = false;

	protected Control _settingsPopup;
	protected Control _helpPopup;

	protected CancellationTokenSource _cts;

	public GameData gameData;
	public override void _Ready()
	{
		MusicPlayer.PlayGameMusic();

		gameData = GetNode<GameData>("/root/GameData");
		if (gameData.SavedGame != null)
		{
			_game = gameData.SavedGame;
			gameData.SavedGame = null;
			gameData.ReturnScene = null;
		}
		else
		{
			_game = new Game();
		}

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

		UpdateGameOverState();
		UpdateUndoButtonState();

		_pauseMenu = GetNode<Control>("UI/Pause");

		_settingsPopup = GetNode<Control>("UI/SettingsPopup");
		_helpPopup = GetNode<Control>("UI/HelpPopup");

		var resume = GetNode<Button>("UI/Pause/Pause/Panel/VBoxContainer/Buttons/ResumeButton");
		var mainMenuPause = GetNode<Button>("UI/Pause/Pause/Panel/VBoxContainer/Buttons/MainMenuButton");

		var settingsButton = GetNode<Button>("UI/Pause/Pause/Panel/VBoxContainer/Buttons/SettingsButton");
		settingsButton.Pressed += () =>
		{
			_pauseMenu.Visible = false;
			_settingsPopup.Visible = true;
		};

		var helpButton = GetNode<Button>("UI/Pause/Pause/Panel/VBoxContainer/Buttons/HelpButton");
		helpButton.Pressed += () =>
		{
			_pauseMenu.Visible = false;
			_helpPopup.Visible = true;
		};

		var settingsBack = GetNode<Button>("UI/SettingsPopup/Settings/Panel/VBoxContainer/HBoxContainer/Buttons/BackButton");
		settingsBack.Pressed += () =>
		{
			_settingsPopup.Visible = false;
			_pauseMenu.Visible = true;
		};

		var helpBack = GetNode<Button>("UI/HelpPopup/Help/Panel/VBoxContainer/HBoxContainer/Buttons/BackButton");
		helpBack.Pressed += () =>
		{
			_helpPopup.Visible = false;
			_pauseMenu.Visible = true;
		};

		resume.Pressed += OnResumePressed;
		mainMenuPause.Pressed += OnMainMenuPausePressed;

		var restartGameOver = GetNode<Button>("UI/GameOverMenu/GameOver/Panel/VBoxContainer/Buttons/RestartButton");
		var mainMenuGameOver = GetNode<Button>("UI/GameOverMenu/GameOver/Panel/VBoxContainer/Buttons/MainMenuButton");
		var viewBoardButton = GetNode<Button>("UI/GameOverMenu/GameOver/Panel/VBoxContainer/Buttons/ViewBoardButton");

		restartGameOver.Pressed += () =>
		{
			GetTree().Paused = false;
			_isPaused = false;
			_cts?.Cancel();
			GetTree().ReloadCurrentScene();
		};

		mainMenuGameOver.Pressed += () =>
		{
			GetTree().Paused = false;
			_isPaused = false;
			GetTree().ChangeSceneToFile(MAIN_MENU_SCENE);
		};

		viewBoardButton.Pressed += () =>
		{
			GetNode<Control>("UI/GameOverMenu").Visible = false;
			_viewingBoardAfterGameOver = true;
			if (_pauseButton != null) _pauseButton.Visible = true;
			if (UndoButton != null) UndoButton.Visible = false;
			if (Hint != null) Hint.Visible = false;
		};

		_pauseButton = GetNode<Button>("PauseButton");
		_pauseButton.Pressed += () =>
		{
			if (_viewingBoardAfterGameOver)
				ShowGameOverMenu();
			else
				TogglePause();
		};

		Hint = GetNode<Button>("Hint");

		HintTimer = GetNode<Godot.Timer>("Timer");

		HintTimer.WaitTime = gameData.HintDelay;

		PregeneratedMove();
		HintTimer.Start();
		Hint.Visible = false;


		// Turn timer setup
		var gd = GetNode<GameData>("/root/GameData");
		_turnTimerLabel = GetNode<Label>("TurnTimer");
		_turnTimerLabel.Visible = gd.TurnTimerEnabled;
		if (gd.TurnTimerEnabled)
			ResetTurnTimer();
	}

	protected void OnUndoPressed()
	{
		_game.Undo();

		_selectedFrom = null;
		ClearHighlights();
		ClearHintHighlight();
		_hintToHole = -1;
		_hintFromHole = -1;
		_hintPin = null;

		SpawnPinsFromGameState();
		RefreshOctagonTilesFromGame();
		UpdateGameOverState();
		UpdateUndoButtonState();
	}

	public override void _ExitTree()
	{
		_game.MoveExecuted -= MakeMove;
	}

	public virtual void OnMainMenuPressed()
	{
		GetTree().ChangeSceneToFile(MAIN_MENU_SCENE);
	}

	public virtual void OnResumePressed()
	{
		_settingsPopup.Visible = false;
		_helpPopup.Visible = false;

		HintTimer.WaitTime = gameData.HintDelay;
        if (!Hint.Visible && gameData.HintEnabled)
        {
            PregeneratedMove();
            HintTimer.Start();
        }


        if (Hint.Visible && !gameData.HintEnabled)
        {
            Hint.Visible = false;
        }


		TogglePause();
	}

	protected void OnMainMenuPausePressed()
	{
		GetTree().Paused = false;
		_isPaused = false;

		GetTree().ChangeSceneToFile(MAIN_MENU_SCENE);
	}

	protected void UpdateUndoButtonState()
	{
		if (UndoButton == null)
			return;

		UndoButton.Disabled = _game.GameHistory.Count == 0;
	}

	// --- Map Building ---

	protected void BuildHoleMaps()
	{
		_holeIndexToCell.Clear();
		_cellToHoleIndex.Clear();

		var usedCells = new HashSet<Vector2I>(HolesLayer.GetUsedCells());
		if (usedCells.Count == 0)
		{
			GD.PrintErr("HolesLayer has no painted cells.");
			return;
		}

		int minX = int.MaxValue;
		int minY = int.MaxValue;
		foreach (var c in usedCells)
		{
			if (c.X < minX) minX = c.X;
			if (c.Y < minY) minY = c.Y;
		}

		int idx = 0;
		for (int y = 0; y < 7; y++)
		{
			for (int x = 0; x < 7; x++)
			{
				bool isCorner = (x == 0 || x == 6) && (y == 0 || y == 6);
				if (isCorner) continue;

				var cell = new Vector2I(minX + x, minY + y);
				_holeIndexToCell[idx] = cell;

				if (usedCells.Contains(cell))
				{
					_cellToHoleIndex[cell] = idx;
				}
				else
				{
					GD.PrintErr($"HolesLayer missing painted cell {cell} for hole index {idx}. Paint this hole in the TileMap.");
				}

				idx++;
			}
		}

		if (usedCells.Count != 45)
			GD.Print($"HolesLayer has {usedCells.Count} painted cells; board expects 45.");
	}

	protected void BuildOctagonMapsFromTilesLayer()
	{
		_octIndexToCell.Clear();

		var usedCells = new HashSet<Vector2I>(TilesLayer.GetUsedCells());
		if (usedCells.Count == 0)
		{
			GD.PrintErr("TilesLayer has no painted cells.");
			return;
		}

		int minX = int.MaxValue;
		int minY = int.MaxValue;
		foreach (var c in usedCells)
		{
			if (c.X < minX) minX = c.X;
			if (c.Y < minY) minY = c.Y;
		}

		int idx = 0;
		for (int y = 0; y < 6; y++)
		{
			for (int x = 0; x < 6; x++)
			{
				bool isCorner = (x == 0 || x == 5) && (y == 0 || y == 5);
				if (isCorner) continue;

				var cell = new Vector2I(minX + x, minY + y);
				_octIndexToCell[idx] = cell;

				if (!usedCells.Contains(cell))
					GD.PrintErr($"TilesLayer missing painted cell {cell} for octagon index {idx}.");

				idx++;
			}
		}

		if (usedCells.Count < 32)
			GD.PrintErr($"TilesLayer has only {usedCells.Count} painted cells; board expects at least 32 for octagons.");
		else if (usedCells.Count > 32)
			GD.Print($"TilesLayer has {usedCells.Count} painted cells; using canonical 32 board cells and ignoring extras.");
	}

	// --- Input ---

	public override void _UnhandledInput(InputEvent e)
	{
		if (e.IsActionPressed("ui_cancel"))
		{
			if (_game.State.Phase == Phase.GameOver)
			{
				if (_viewingBoardAfterGameOver)
					ShowGameOverMenu();
				return;
			}

			if (_helpPopup != null && _helpPopup.Visible)
			{
				_helpPopup.Visible = false;
				_pauseMenu.Visible = true;
				return;
			}

			if (_settingsPopup != null && _settingsPopup.Visible)
			{
				_settingsPopup.Visible = false;
				_pauseMenu.Visible = true;
				return;
			}

			TogglePause();
			return;
		}

		if (_game.State.Phase != Phase.Playing || _isPaused)
			return;

		if (e is not InputEventMouseButton mb || !mb.Pressed || mb.ButtonIndex != MouseButton.Left)
			return;

		var worldPos = GetGlobalMousePosition();

		// world -> HolesLayer local -> cell
		var local = HolesLayer.ToLocal(worldPos);
		var cell = HolesLayer.LocalToMap(local);

		// require a tile
		int sourceId = HolesLayer.GetCellSourceId(cell);
		if (sourceId == -1) return;

		if (_cellToHoleIndex.TryGetValue(cell, out int holeIndex))
		{
			OnHoleClicked(holeIndex);
		}
	}

	public virtual void OnHoleClicked(int holeIndex)
	{
		// If no selection yet, only allow selecting a hole with a pin
		if (_selectedFrom == null)
		{
			if (_isAnimatingMove)
			{
				return;
			}
			if (!PinAtHole(holeIndex))
				return;

			if (GetPinOwnerAtHole(holeIndex) != _game.State.ActivePlayer)
				return;

			_selectedFrom = holeIndex;
			HighlightFrom(holeIndex);
			PlayPinAudio();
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

		if (!result.Success)
		{
			GD.Print($"Illegal move: {result.Reason}");
			HighlightIllegal(holeIndex);
			return; // keep FROM selected so user can try again
		}

		HintTimer.Stop();
		PregeneratedMove();
		HintTimer.Start();
		Hint.Visible = false;
		ClearHintHighlight();
		StopTurnTimer();
		_hintToHole = -1;
		_hintFromHole = -1;
		_hintPin = null;

		// MakeMove will be called automatically via _game.MoveExecuted event
	}

	protected int GetPinOwnerAtHole(int holeIndex)
	{
		var pinId = _game.State.HoleOccupantPinId[holeIndex];
		return pinId.HasValue ? _game.State.Pins[pinId.Value].OwnerPlayer : -1;
	}

	// --- Game Flow ---

	public virtual async void MakeMove(int fromHole, int toHole)
	{
		_isAnimatingMove = true;
		// If this is a capture: shoot from source, wait for target to die, then run to destination.
		// If not a capture: AnimateCaptureSequence returns immediately, then normal slide plays.
		await AnimateCaptureSequence(fromHole, toHole);
		if (!IsInstanceValid(this)) return;

		// Animate the moved pin sliding to destination
		await AnimateMove(fromHole, toHole);
		if (!IsInstanceValid(this)) return;
		PlayMoveAudio();

		_isAnimatingMove = false;

		// Clear selection
		_selectedFrom = null;
		ClearHighlights();

		// Ensure view matches truth (captures, etc.)
		RefreshBoardFromGame();
		RefreshOctagonTilesFromGame();

		if (_game.State.Phase == Phase.Playing && _game.CheckWin())
		{
			_game.State.Phase = Phase.GameOver;
			_game.State.EndReason = "WinConditionMet";
		}


		UpdateGameOverState();
		UpdateUndoButtonState();

		if (GetNode<GameData>("/root/GameData").TurnTimerEnabled && !IsAITurn && _game.State.Phase == Phase.Playing)
			ResetTurnTimer();
	}

	// --- Turn Timer ---

	public override void _Process(double delta)
	{
		var timerEnabled = GetNode<GameData>("/root/GameData").TurnTimerEnabled && !IsAITurn;
		_turnTimerLabel.Visible = timerEnabled;
		if (!timerEnabled)
		{
			_turnTimerRunning = false;
			return;
		}

		if (!_turnTimerRunning || _isPaused || _game?.State.Phase != Phase.Playing) return;

		_turnTimeLeft -= (float)delta;
		_turnTimerLabel.Text = Mathf.Max(0, Mathf.CeilToInt(_turnTimeLeft)).ToString();

		if (_turnTimeLeft <= 0)
		{
			_turnTimerRunning = false;
			ForceRandomMove();
		}
	}

	public void ResetTurnTimer()
	{
		var seconds = GetNode<GameData>("/root/GameData").TurnTimerSeconds;
		_turnTimeLeft = seconds;
		_turnTimerRunning = true;
		_turnTimerLabel.Text = seconds.ToString();
	}

	private void StopTurnTimer()
	{
		_turnTimerRunning = false;
	}

	private float D(float baseDuration) => AnimMult < 0.05f ? 0.01f : baseDuration * AnimMult;

	private void ForceRandomMove()
	{
		var moves = _game.GetLegalMoves(_game.State.ActivePlayer);
		if (moves.Count == 0) return;

		var rng = new RandomNumberGenerator();
		rng.Randomize();
		var move = moves[rng.RandiRange(0, moves.Count - 1)];
		int fromHole = _game.State.Pins[move.PinId].HoleId;
		_game.Move(fromHole, move.ToHoleId);
	}

	// This is called whenever a pin is selected, but not given a move yet
	public void PlayPinAudio() {
		RandomNumberGenerator rng = new RandomNumberGenerator();
		rng.Randomize();
		if(_game.State.ActivePlayer == 0) { // Green player 
			if(rng.Randf() < 0.25f) { // 25% chance
				GreenPinAudio1.Play();
			}
			else if (rng.Randf() < 0.50f) {
				GreenPinAudio2.Play();
			}
			else if (rng.Randf() < 0.75f) {
				GreenPinAudio3.Play();
			}
			else {
				GreenPinAudio4.Play();
			}
		}
		else {
			if(rng.Randf() < 0.25f) {// 25% chance 
				PurplePinAudio1.Play();
			}
			else if (rng.Randf() < 0.5f) {
				PurplePinAudio2.Play();
			}
			else if (rng.Randf() < 0.75f) {
				PurplePinAudio3.Play();
			}
			else {
				PurplePinAudio4.Play();
			}
		}
	}

	// This is called whenever a pin is moved
	public void PlayMoveAudio() {
		RandomNumberGenerator rng = new RandomNumberGenerator();
		rng.Randomize();
		if(_game.State.ActivePlayer == 1) { // Green just played
			if(rng.Randf() < 0.25f) { // 25% chance
				GreenHoleAudio1.Play();
			}
			else if(rng.Randf() < 0.50f) {
				GreenHoleAudio2.Play();
			}
			else if(rng.Randf() < 0.75f) {
				GreenHoleAudio3.Play();
			}
			else {
				GreenHoleAudio4.Play();
			}
		}
		else { // Purple just played
			PurpleHoleAudio.Play();
		}
	}

	// This is called whenever a diagnal jump occurs
	public void CaptureNewAudio() {
		RandomNumberGenerator rng = new RandomNumberGenerator();
		rng.Randomize();
		if (rng.Randf() < 0.25) { // 25% chance
			GD.Print("NewAudio1");
			CaptureNewAudio1.Play();
		}
		else if (rng.Randf() < 0.50) {
			GD.Print("NewAudio2");
			CaptureNewAudio2.Play();
		}
		else if (rng.Randf() < 0.75) {
			GD.Print("NewAudio3");
			CaptureNewAudio3.Play();
		}
		else {
			GD.Print("NewAudio4");
			CaptureNewAudio4.Play();
		}
	}

	// I am not currently calling this, I wasn't able to get it to work
	public void CaptureOppAudio() {
		GD.Print("OppAudio1");
		CaptureOppAudio1.Play();
	}

	// This is called when a pin is jumped and removed from the game
	public async void CapturePinAudio(bool gp) {
		
		if (gp) {
			GD.Print("Green Jumps Purple");
			CapturePinAudio1.Play();
			PurpleDeathAudio1.Play();
		}
		else {
			GD.Print("Purple Jumps Green");
			CapturePinAudio2.Play();
			await ToSignal(CapturePinAudio2, AudioStreamPlayer.SignalName.Finished); // Wait for audio to finish : ChatGPT
			RandomNumberGenerator rng = new RandomNumberGenerator();
			rng.Randomize();
			if (rng.Randf() < 0.5) { // 50% chance
				GreenDeathAudio1.Play();
			}
			else {
				GreenDeathAudio2.Play();
			}
		}
	}

	protected void UpdateGameOverState()
	{
		if (_game.State.Phase != Phase.GameOver)
		{
			_gameOverAnnounced = false;
			return;
		}

		if (_gameOverAnnounced)
			return;

		_gameOverAnnounced = true;

		ShowGameOverMenu();

		if (_game.State.EndReason == "WinConditionMet" && _game.State.WinnerPlayer.HasValue)
		{
			string winner = _game.State.WinnerPlayer.Value == 0 ? "Player 1" : "Player 2";
			GD.Print($"Game Over: {winner} wins!");
			return;
		}

		if (!string.IsNullOrEmpty(_game.State.EndReason))
		{
			GD.Print($"Game Over: Draw ({_game.State.EndReason})");
			return;
		}

		GD.Print("Game Over");
	}

	// --- World Coordinates ---

	protected Vector2 GetHoleWorldCenter(int holeIndex)
	{
		if (!_holeIndexToCell.TryGetValue(holeIndex, out var cell))
		{
			GD.PrintErr($"No hole cell mapping for hole index {holeIndex}.");
			return HolesLayer.ToGlobal(Vector2.Zero);
		}

		var localPos = HolesLayer.MapToLocal(cell);
		return HolesLayer.ToGlobal(localPos);
	}

	protected Vector2 GetPinWorldCenter(int holeIndex)
	{
		return GetHoleWorldCenter(holeIndex) + PinWorldOffset;
	}

	protected Vector2 GetValidMoveWorldCenter(int holeIndex)
	{
		return GetHoleWorldCenter(holeIndex) + ValidMoveWorldOffset;
	}

	protected Vector2 GetOctagonWorldCenter(int octIndex)
	{
		if (!_octIndexToCell.TryGetValue(octIndex, out var cell))
		{
			GD.PrintErr($"No octagon cell mapping for octagon index {octIndex}.");
			return TilesLayer.ToGlobal(Vector2.Zero);
		}

		var localPos = TilesLayer.MapToLocal(cell);
		return TilesLayer.ToGlobal(localPos);
	}

	protected Vector2 GetTileWorldCenter(int octIndex)
	{
		return GetOctagonWorldCenter(octIndex) + TileWorldOffset; 
	}


	// --- Board Visualization ---

	protected bool PinAtHole(int holeIndex)
	{
		return _game.State.HoleOccupantPinId[holeIndex].HasValue;
	}

	protected virtual void SpawnPinsFromGameState()
	{
		// Clear existing pin nodes
		foreach (var pin in _pinIdToNode)
			pin.Value.QueueFree();
		_pinIdToNode.Clear();

		if (Player1PinScene == null || Player2PinScene == null)
		{
			GD.PrintErr("Assign Player1PinScene and Player2PinScene in the Inspector!");
			return;
		}

		for (int pinId = 0; pinId < _game.State.Pins.Length; pinId++)
		{
			var ps = _game.State.Pins[pinId];
			if (ps.Captured) continue;

			var owner = (ps.OwnerPlayer == 0) ? PlayerId.Player1 : PlayerId.Player2;
			var scene = (owner == PlayerId.Player1) ? Player1PinScene : Player2PinScene;

			var pinNode = (Pin)scene.Instantiate();
			AddChild(pinNode);

			pinNode.ZAsRelative = false;
			pinNode.ZIndex = PinZIndex;

			pinNode.Init(owner, ps.HoleId);
			pinNode.TeleportToHole(ps.HoleId, GetPinWorldCenter(ps.HoleId));

			_pinIdToNode[pinId] = pinNode;
		}
	}

	protected virtual void ShowValidMovesFromSelected(int fromHole)
	{
		ClearValidMoves();

		var gameData = GetNode<GameData>("/root/GameData");
		if (!gameData.ShowValidMoves) return;

		var pinId = _game.State.HoleOccupantPinId[fromHole];
		if (pinId == null) return;

		var moves = _game.GetLegalMoves(_game.State.ActivePlayer);
		GD.Print($"Legal moves for player {_game.State.ActivePlayer}: {moves.Count}");

		foreach (var m in moves)
		{
			if (m.PinId != pinId.Value) continue;
			SpawnValidMoveFx(m.ToHoleId);
		}
	}

	protected void SpawnValidMoveFx(int toHole)
	{
		if (ValidMoveHighlightScene == null)
		{
			GD.PrintErr("Assign ValidMoveHighlightScene in the Inspector!");
			return;
		}

		if (_validMoveFxByHole.ContainsKey(toHole)) return;

		var fx = (Node2D)ValidMoveHighlightScene.Instantiate();
		AddChild(fx);

		fx.GlobalPosition = GetValidMoveWorldCenter(toHole);

		fx.ZAsRelative = false;
		fx.ZIndex = ValidMoveZIndex;

		var sprite = fx.GetNodeOrNull<AnimatedSprite2D>("Sprite");
		if (sprite != null && sprite.SpriteFrames != null && sprite.SpriteFrames.HasAnimation("valid"))
			sprite.Play("valid");

		_validMoveFxByHole[toHole] = fx;
	}

	protected void ClearValidMoves()
	{
		foreach (var kv in _validMoveFxByHole)
			kv.Value.QueueFree();

		_validMoveFxByHole.Clear();
	}

	// --- Animation & Board Sync ---

	protected async Task AnimateMove(int fromHole, int toHole)
	{
		// After _game.Move succeeds, the moved pin occupies toHole
		var movedPinId = _game.State.HoleOccupantPinId[toHole];
		if (movedPinId == null)
		{
			GD.PrintErr($"After move, no pin occupies destination hole {toHole}");
			return;
		}

		if (!_pinIdToNode.TryGetValue(movedPinId.Value, out var pinNode))
		{
			GD.PrintErr($"No Pin node exists for pinId {movedPinId.Value}");
			return;
		}

		if (!IsInstanceValid(pinNode)) return;

		bool previousZAsRelative = pinNode.ZAsRelative;
		int previousZIndex = pinNode.ZIndex;

		pinNode.ZAsRelative = false;
		pinNode.ZIndex = System.Math.Max(PinZIndex, System.Math.Max(HolesLayerZIndex, ValidMoveZIndex) + 10);

		try
		{
			await pinNode.AnimateToHole(toHole, GetPinWorldCenter(toHole), D(0.5f));
		}
		finally
		{
			if (IsInstanceValid(pinNode))
			{
				pinNode.ZAsRelative = previousZAsRelative;
				pinNode.ZIndex = previousZIndex;
			}
		}
	}

	protected virtual async Task AnimateCaptureSequence(int fromHole, int toHole)
	{
		// Collect pins that are now captured but still have visible nodes
		var capturedPinIds = new List<int>();
		for (int pinId = 0; pinId < _game.State.Pins.Length; pinId++)
		{
			if (_game.State.Pins[pinId].Captured && _pinIdToNode.ContainsKey(pinId))
				capturedPinIds.Add(pinId);
		}

		if (capturedPinIds.Count == 0)
			return;

		// Find the pin that made the move (now sitting at toHole)
		var movedPinId = _game.State.HoleOccupantPinId[toHole];
		if (movedPinId == null || !_pinIdToNode.TryGetValue(movedPinId.Value, out var capturingNode))
			return;

		if (capturingNode is not Pin capturingPin)
			return;

		int capturingOwner = _game.State.Pins[movedPinId.Value].OwnerPlayer;

		foreach (var capturedId in capturedPinIds)
		{
			if (!_pinIdToNode.TryGetValue(capturedId, out var capturedNode))
				continue;

			if (capturingOwner == 0)
				await AnimatePlayer1Capture(capturingPin, capturedNode);
			else
				await AnimatePlayer2Capture(capturingPin, capturedNode, toHole);

			// Remove now so RefreshBoardFromGame skips it
			capturedNode.QueueFree();
			_pinIdToNode.Remove(capturedId);
		}
	}

	/// <summary>Player1 pin plays its "Capture" animation, then a bullet flies to the captured Player2 pin.</summary>
	protected virtual async Task AnimatePlayer1Capture(Pin capturingPin, Node2D capturedNode)
	{
		CapturePinAudio(true); // True means we're green player
		bool facingLeft = capturedNode.GlobalPosition.X < capturingPin.GlobalPosition.X;
		if (capturingPin.Sprite != null)
			capturingPin.Sprite.FlipH = facingLeft;

		await capturingPin.PlayCapture();

		if (BulletScene == null)
			return;

		var bullet = BulletScene.Instantiate<Bullet>();
		AddChild(bullet);
		bullet.GlobalPosition = capturingPin.GetGunWorldPosition();
		bullet.ZAsRelative = false;
		bullet.ZIndex = PinZIndex + 5;

		var target = capturedNode is Pin capturedPin
			? capturedPin.GetSpriteWorldCenter()
			: capturedNode.GlobalPosition;
		await bullet.FlyTo(target, D(0.35f));
		bullet.QueueFree();

		// Reset — AnimateToHole will set its own flip for the Run animation
		if (capturingPin.Sprite != null)
			capturingPin.Sprite.FlipH = false;
	}

	/// <summary>Player2 pin runs up to the captured pin, stops short, plays Capture, then continues to the destination hole.</summary>
	protected virtual async Task AnimatePlayer2Capture(Pin capturingPin, Node2D capturedNode, int destinationHole)
	{
		CapturePinAudio(false); // False means we're purple player
		await capturingPin.RunCaptureContinue(capturedNode.GlobalPosition, GetPinWorldCenter(destinationHole), durationMult: AnimMult);
	}

	protected void RefreshBoardFromGame()
	{
		// Sync pin nodes to authoritative core state
		for (int pinId = 0; pinId < _game.State.Pins.Length; pinId++)
		{
			var ps = _game.State.Pins[pinId];

			if (ps.Captured)
			{
				if (_pinIdToNode.TryGetValue(pinId, out var dead))
				{
					dead.QueueFree();
					_pinIdToNode.Remove(pinId);
				}
				continue;
			}

			if (_pinIdToNode.TryGetValue(pinId, out var pinNode))
			{
				pinNode.TeleportToHole(ps.HoleId, GetPinWorldCenter(ps.HoleId));
			}
		}
	}

	protected PlayerId? ShadeToOwner(Shade? shade)
	{
		if (shade == null) return null;

		return shade.Value switch
		{
			Shade.Light => PlayerId.Player1,
			Shade.Dark => PlayerId.Player2,
			_ => null
		};
	}

	protected void ClearOctagonTiles()
	{
		foreach (var kv in _octIndexToTileNode)
			kv.Value.QueueFree();
		_octIndexToTileNode.Clear();
	}

	protected void RefreshOctagonTilesFromGame()
	{
		if (Player1TileScene == null || Player2TileScene == null)
		{
			GD.PrintErr("Assign Player1TileScene and Player2TileScene in the Inspector!");
			return;
		}

		for (int oct = 0; oct < _game.State.OctagonTop.Length; oct++)
		{
			var owner = ShadeToOwner(_game.State.OctagonTop[oct]); // returns PlayerId? (null if none)
			Node2D? oldNodeToRemove = null;

			// --- Should NOT have a tile ---
			if (owner == null)
			{
				if (_octIndexToTileNode.TryGetValue(oct, out var existing))
				{
					existing.QueueFree();
					_octIndexToTileNode.Remove(oct);
				}
				continue;
			}

			// Decide which scene we need
			var neededScene = (owner.Value == PlayerId.Player1) ? Player1TileScene : Player2TileScene;

			// --- Should HAVE a tile ---
			if (_octIndexToTileNode.TryGetValue(oct, out var node))
			{
				// If owner flipped, replace the node
				// (We detect by checking if it was instantiated from the correct scene type)
				bool isP1Node = node.SceneFilePath.EndsWith("Player1Tile.tscn");
				bool isP2Node = node.SceneFilePath.EndsWith("Player2Tile.tscn");

				bool ownerMismatch =
					(owner.Value == PlayerId.Player1 && !isP1Node) ||
					(owner.Value == PlayerId.Player2 && !isP2Node);

				if (ownerMismatch)
				{
					oldNodeToRemove = node;
					node = null;
				}
			}

			// Spawn if missing (or was removed due to mismatch)
			if (node == null)
			{
				node = (Node2D)neededScene.Instantiate();
				AddChild(node);

				// Layering: below holes + pins
				node.ZAsRelative = false;
				node.ZIndex = TileZIndex;

				_octIndexToTileNode[oct] = node;

				// Optional: play placed animation if your tile scene has it
				var anim = node.GetNodeOrNull<AnimatedSprite2D>("Sprite");
				if (anim != null && anim.SpriteFrames != null && anim.SpriteFrames.HasAnimation("Placed"))
				{
					if (oldNodeToRemove != null)
					{
						var oldNode = oldNodeToRemove;
						anim.AnimationFinished += () =>
						{
							if (oldNode.IsInsideTree())
								oldNode.QueueFree();
						};
						oldNodeToRemove = null;
					}

					anim.Play("Placed");
					CaptureNewAudio();
				}
			}

			// Always keep it positioned correctly
			node.GlobalPosition = GetTileWorldCenter(oct);

			// Remove the old tile after the new one is spawned and positioned,
			// so the new tile can visually take over.
			if (oldNodeToRemove != null)
				oldNodeToRemove.QueueFree();
		}
	}

	// --- Selection & Highlights ---

	protected void HighlightFrom(int holeIndex)
	{
		// Clear previous selection animation
		if (_selectedPin != null)
		{
			_selectedPin.PlayDefault();
			_selectedPin = null;
		}

		// Find the pin at this hole
		var pinId = _game.State.HoleOccupantPinId[holeIndex];
		if (pinId == null)
			return;

		if (!_pinIdToNode.TryGetValue(pinId.Value, out var pin))
			return;

		// Play selected animation
		pin.PlaySelected();
		_selectedPin = pin;

		// Show valid moves
		ShowValidMovesFromSelected(holeIndex);
	}

	protected void ClearHighlights()
	{
		if (_selectedPin != null)
		{
			_selectedPin.PlayDefault();
			_selectedPin = null;

			ClearValidMoves();
		}
	}

	protected void HighlightIllegal(int holeIndex) { }

	public virtual void TogglePause()
	{
		_isPaused = !_isPaused;

		GetTree().Paused = _isPaused;

		if (_pauseMenu != null)
			_pauseMenu.Visible = _isPaused;

		if (_settingsPopup != null)
			_settingsPopup.Visible = false;

		bool showHud = !_isPaused;
		if (_pauseButton != null) _pauseButton.Visible = showHud;
		if (UndoButton != null) UndoButton.Visible = showHud;
		if (Hint != null) Hint.Visible = showHud && _hintToHole >= 0 && gameData.HintEnabled;
	}

	public virtual void ShowGameOverMenu()
	{
		var menu = GetNode<Control>("UI/GameOverMenu");
		var label = GetNode<Label>("UI/GameOverMenu/GameOver/Panel/VBoxContainer/WinnerLabel");

		if (_game.State.WinnerPlayer.HasValue)
		{
			var gameData = GetNode<GameData>("/root/GameData");
			string winner = _game.State.WinnerPlayer.Value == 0 ? gameData.Player1Name : gameData.Player2Name;
			gameData.win = true;
			label.Text = $"{winner} WINS!";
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

	private void HintMove()
	{
		if (!gameData.HintEnabled) { return; }

		if (_hintToHole >= 0)
		{
			ClearHintHighlight();
			SpawnHintHighlight(_hintToHole);
		}

		if (_hintFromHole >= 0)
		{
			var pinId = _game.State.HoleOccupantPinId[_hintFromHole];
			if (pinId.HasValue && _pinIdToNode.TryGetValue(pinId.Value, out var pin))
			{
				_hintPin = pin;
				_hintPin.PlayHintHighlight();
			}
		}
	}

	public async void PregeneratedMove()
	{
		if (!gameData.HintEnabled) { return; }


		_cts?.Cancel();
		_cts = new CancellationTokenSource();

		try
		{
			_pregeneratedMove = await Task.Run(() => MCTS.mctsSearch(_game.State, _game.BoardDef, Difficulty.Hard, _cts.Token), _cts.Token);
		}
		catch (OperationCanceledException)
		{
			
		}
	}

	public async void ShowHint()
	{
		if (!gameData.HintEnabled) { return; }

		if (_game.State.Phase == Phase.GameOver)
			return;

		if (_pregeneratedMove.HasValue)
		{
			_hintToHole = _pregeneratedMove.Value.To;
			_hintFromHole = _pregeneratedMove.Value.From;
		}
		Hint.Visible = true;
	}

	private void SpawnHintHighlight(int toHole)
	{
		if (HintHighlightScene == null)
		{
			GD.PrintErr("Assign HintHighlightScene in the Inspector!");
			return;
		}

		var fx = (Node2D)HintHighlightScene.Instantiate();
		AddChild(fx);
		fx.GlobalPosition = GetValidMoveWorldCenter(toHole);
		fx.ZAsRelative = false;
		fx.ZIndex = ValidMoveZIndex + 1;
		_hintHighlightNode = fx;
	}

	protected void ClearHintHighlight()
	{
		if (_hintHighlightNode != null && _hintHighlightNode.IsInsideTree())
			_hintHighlightNode.QueueFree();
		_hintHighlightNode = null;
	}
}
