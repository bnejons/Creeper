using Godot;
using Creeper.Core;

public partial class TutorialBase : GameBoard
{
    [Export] public string NextScenePath = "";
    [Export] public int HelpSlideIndex = 0;

    private const string HELP_SCENE = "res://Scenes/Menu/Help.tscn";
    private const string MAIN_MENU_SCENE = "res://Scenes/Menu/MainMenu.tscn";


    protected Label promptLabel = default;
    protected int _beat = 0;
    protected bool _sceneComplete = false;

    // When true, the active player is reset to 0 after every move so P0 always goes next.
    // This keeps tutorials single-player while satisfying the game engine's turn logic.
    protected bool _lockToPlayer0 = true;

    // The kind of the move that most recently completed (set in OnHoleClicked before _game.Move).
    protected MoveKind _lastMoveKind = MoveKind.Step;

    private Control _tutorialOverMenu;

    public override void _Ready()
    {
        _game = new Game();

        promptLabel = GetNode<Label>("Label");
        promptLabel.Visible = true;
        promptLabel.Text = "";

        if (HolesLayer == null)
            HolesLayer = GetNode<TileMapLayer>("Holes");

        if (TilesLayer == null)
            TilesLayer = GetNode<TileMapLayer>("Tiles");

        HolesLayer.ZAsRelative = false;
        HolesLayer.ZIndex = HolesLayerZIndex;

        BuildOctagonMapsFromTilesLayer();
        BuildHoleMaps();

        SetupBoard();               // subclass customises _game state here
        RefreshOctagonTilesFromGame();
        SpawnPins();                // subclass overrides to render tutorial pins

        if (MainMenuButton != null)
            MainMenuButton.Pressed += OnMainMenuPressed;

        var quitButton = GetNodeOrNull<Button>("QuitButton");
        if (quitButton != null)
            quitButton.Pressed += OnQuitPressed;

        SetupTutorialOverMenu();

        _game.MoveExecuted += MakeMove;

        OnBeatAdvanced(0);          // show first prompt
    }

    private void SetupTutorialOverMenu()
    {
        _tutorialOverMenu = GetNode<Control>("UI/TutorialOverMenu");

        var restartBtn = _tutorialOverMenu.GetNode<Button>("Center/MenuPanel/VBox/RestartButton");
        var nextBtn    = _tutorialOverMenu.GetNode<Button>("Center/MenuPanel/VBox/NextButton");
        var helpBtn    = _tutorialOverMenu.GetNode<Button>("Center/MenuPanel/VBox/HelpButton");
        var mainBtn    = _tutorialOverMenu.GetNode<Button>("Center/MenuPanel/VBox/MainMenuButton");

        restartBtn.Pressed += () => { GetTree().Paused = false; GetTree().ReloadCurrentScene(); };
        nextBtn.Pressed    += () => { GetTree().Paused = false; GetTree().ChangeSceneToFile(NextScenePath); };
        helpBtn.Pressed    += () => { GetTree().Paused = false; OnQuitPressed(); };
        mainBtn.Pressed    += () => { GetTree().Paused = false; GetTree().ChangeSceneToFile(MAIN_MENU_SCENE); };

        // Hide the Next button on the last tutorial (no next scene).
        if (string.IsNullOrEmpty(NextScenePath))
        {
            nextBtn.Visible = false;
            _tutorialOverMenu.GetNodeOrNull<Control>("Center/MenuPanel/VBox/NextSpacer")?.Hide();
        }
    }

    private void OnQuitPressed()
    {
        Help.StartSlide = HelpSlideIndex;
        GetTree().ChangeSceneToFile(HELP_SCENE);
    }

    // ── Suppress the regular GameOverMenu in tutorial scenes ─────────────────

    public override void ShowGameOverMenu() { }

    // ── Overridable setup ─────────────────────────────────────────────────────

    /// <summary>Override to replace _game with a custom GameState before pins are spawned.</summary>
    protected virtual void SetupBoard() { }

    /// <summary>Override to spawn tutorial-specific pins. Default spawns from game state.</summary>
    protected virtual void SpawnPins() => SpawnPinsFromGameState();

    // ── Valid-move highlighting (filtered by IsMoveAllowed) ───────────────────

    protected override void ShowValidMovesFromSelected(int fromHole)
    {
        ClearValidMoves();

        var pinId = _game.State.HoleOccupantPinId[fromHole];
        if (pinId == null) return;

        foreach (var m in _game.GetLegalMoves(_game.State.ActivePlayer))
        {
            if (m.PinId != pinId.Value) continue;
            if (!IsMoveAllowed(fromHole, m.ToHoleId)) continue;
            SpawnValidMoveFx(m.ToHoleId);
        }
    }

    // ── Overridable hooks ─────────────────────────────────────────────────────

    /// <summary>Called when _beat advances. Override to update prompts.</summary>
    protected virtual void OnBeatAdvanced(int beat) { }

    /// <summary>Called after every successful move (P0's moves only when _lockToPlayer0 is true).</summary>
    protected virtual void OnMoveCompleted(int fromHole, int toHole, MoveKind kind) { }

    /// <summary>Returns false to block a move before it reaches the game engine.</summary>
    protected virtual bool IsMoveAllowed(int fromHole, int toHole) => true;

    // ── Input ─────────────────────────────────────────────────────────────────

    public override void OnHoleClicked(int holeIndex)
    {
        if (_sceneComplete) return;

        if (_selectedFrom == null)
        {
            if (!PinAtHole(holeIndex)) return;
            if (GetPinOwnerAtHole(holeIndex) != _game.State.ActivePlayer) return;

            _selectedFrom = holeIndex;
            HighlightFrom(holeIndex);
            return;
        }

        if (_selectedFrom == holeIndex)
        {
            _selectedFrom = null;
            ClearHighlights();
            return;
        }

        if (!IsMoveAllowed(_selectedFrom.Value, holeIndex))
            return;

        // Capture move kind before the state changes.
        _lastMoveKind = GetMoveKind(_selectedFrom.Value, holeIndex) ?? MoveKind.Step;

        var result = _game.Move(_selectedFrom.Value, holeIndex);
        if (!result.Success)
        {
            GD.Print($"Illegal move: {result.Reason}");
            return;
        }
        // MakeMove fires via _game.MoveExecuted.
    }

    // ── Game flow ─────────────────────────────────────────────────────────────

    public override async void MakeMove(int fromHole, int toHole)
    {
        await AnimateMove(fromHole, toHole);

        _selectedFrom = null;
        ClearHighlights();

        if (_lockToPlayer0)
            _game.State.ActivePlayer = 0;

        RefreshBoardFromGame();
        RefreshOctagonTilesFromGame();
        UpdateGameOverState();

        if (!_sceneComplete)
            OnMoveCompleted(fromHole, toHole, _lastMoveKind);
    }

    // ── Helpers for subclasses ────────────────────────────────────────────────

    protected void SetPrompt(string text)
    {
        if (promptLabel != null)
            promptLabel.Text = text;
    }

    protected void AdvanceBeat()
    {
        _beat++;
        OnBeatAdvanced(_beat);
    }

    protected void CompleteScene(string finalPrompt)
    {
        _sceneComplete = true;
        SetPrompt(finalPrompt);

        var timer = GetTree().CreateTimer(2.5f);
        timer.Timeout += () => { _tutorialOverMenu.Visible = true; GetTree().Paused = true; };
    }

    /// <summary>Returns the MoveKind for a (fromHole → toHole) pair, or null if not legal.</summary>
    protected MoveKind? GetMoveKind(int fromHole, int toHole)
    {
        var pinId = _game.State.HoleOccupantPinId[fromHole];
        if (!pinId.HasValue) return null;

        foreach (var m in _game.GetLegalMoves(_game.State.ActivePlayer))
            if (m.PinId == pinId.Value && m.ToHoleId == toHole)
                return m.Kind;

        return null;
    }

    /// <summary>Builds a minimal GameState with only the specified pins (all others captured).</summary>
    protected static GameState BuildTutorialState(
        (int holeId, int owner)[] pins,
        (int octId, Shade shade)[] tiles = null)
    {
        var state = new GameState
        {
            Phase = Phase.Playing,
            ActivePlayer = 0,
            Pins = new PinState[pins.Length],
            HoleOccupantPinId = new int?[45],
            OctagonTop = new Shade?[32]
        };

        for (int i = 0; i < pins.Length; i++)
        {
            state.Pins[i] = new PinState
            {
                PinId = i,
                OwnerPlayer = pins[i].owner,
                HoleId = pins[i].holeId,
                Captured = false
            };
            state.HoleOccupantPinId[pins[i].holeId] = i;
        }

        if (tiles != null)
            foreach (var (octId, shade) in tiles)
                state.OctagonTop[octId] = shade;

        return state;
    }
}
