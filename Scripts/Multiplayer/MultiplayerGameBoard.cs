using Creeper.Core;
using Godot;
using System.Collections.Generic;
using System.Threading.Tasks;

public partial class MultiplayerGameBoard : Node2D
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

    // --- Exports: UI ---

    [Export] public Button UndoButton = default!;
    [Export] public Button? MainMenuButton = default!;

    //-------------------MULTIPLAYER--------------------//

    // Inspiration for Message log is from Gwizz - "Godot 4 Multiplayer Chat"  https://www.youtube.com/watch?v=kJ45IAcNLCg

    [Export] public Button SendButton = default!;
    [Export] public LineEdit Message = default!;
    [Export] public TextEdit Messages = default!;
    
    //--------------------------------------------------//
    

    // --- Exports: Visual Tuning ---

    [Export] public Vector2 PinWorldOffset = new(0, 32);
    [Export] public Vector2 TileWorldOffset = new(0, 32);
    [Export] public Vector2 ValidMoveWorldOffset = new(0, 32);
    [Export] public int TileZIndex = 10;
    [Export] public int HolesLayerZIndex = 20;
    [Export] public int PinZIndex = 30;
    [Export] public int ValidMoveZIndex = 40;

    [Signal] public delegate void MoveEventHandler(int fromHole, int toHole);

    // --- Fields ---

    private readonly Dictionary<int, Vector2I> _holeIndexToCell = new();
    private readonly Dictionary<Vector2I, int> _cellToHoleIndex = new();
    private readonly Dictionary<int, Vector2I> _octIndexToCell = new();
    private readonly Dictionary<int, Node2D> _octIndexToTileNode = new();
    private readonly Dictionary<int, Node2D> _validMoveFxByHole = new();
    private readonly Dictionary<int, Pin> _pinIdToNode = new();

    private Game _game = default!;
    private int? _selectedFrom = null;
    private Pin? _selectedPin = null;
    private bool _gameOverAnnounced = false;

    //-------------------MULTIPLAYER--------------------//
   	private bool myTurn = false;
    //--------------------------------------------------//

    public override void _Ready()
    {
        _game = new Game();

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

        //-------------------MULTIPLAYER--------------------//
        if (SendButton != null)
            SendButton.Pressed += OnSendButtonPressed;

        //--------------------------------------------------//

        _game.MoveExecuted += MakeMove;

        UpdateGameOverState();
        UpdateUndoButtonState();

        //-------------------MULTIPLAYER--------------------//
        if (Multiplayer.IsServer()) { // Host goes first
			myTurn = true;
			GD.Print("Your turn");
		}
        //--------------------------------------------------//
    }

    private void OnUndoPressed()
    {
        _game.Undo();

        _selectedFrom = null;
        ClearHighlights();

        SpawnPinsFromGameState();
        RefreshOctagonTilesFromGame();
        UpdateGameOverState();
        UpdateUndoButtonState();
    }

    private void OnMainMenuPressed()
    {
        GetTree().ChangeSceneToFile(MAIN_MENU_SCENE);
    }

    private void UpdateUndoButtonState()
    {
        if (UndoButton == null)
            return;

        UndoButton.Disabled = _game.GameHistory.Count == 0;
    }

    //-------------------MULTIPLAYER--------------------//
    private void OnSendButtonPressed() {
        Rpc("SendMessage", Message.Text);
        Messages.Text += $"{Message.Text} \n";
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer)]
    private void SendMessage(string msg)
    { // Called on the other machine, only ran on other machine
        Messages.Text += $"{msg} \n"; // TO BE --->  $"{username} : {msg} \n"
    }
    //--------------------------------------------------//

    // --- Map Building ---

    private void BuildHoleMaps()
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

    private void BuildOctagonMapsFromTilesLayer()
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
        if (_game.State.Phase != Phase.Playing)
            return;

        if (e is not InputEventMouseButton mb || !mb.Pressed || mb.ButtonIndex != MouseButton.Left)
            return;

        //-------------------MULTIPLAYER--------------------//
        if (myTurn == false) // Unknown if this is necessary
            return;
        //--------------------------------------------------//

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

    private void OnHoleClicked(int holeIndex)
    {
        //-------------------MULTIPLAYER--------------------//
        if (myTurn == false) {
            return;
        }
        //--------------------------------------------------//

        // If no selection yet, only allow selecting a hole with a pin
        if (_selectedFrom == null)
        {
            if (!PinAtHole(holeIndex))
                return;

            if (GetPinOwnerAtHole(holeIndex) != _game.State.ActivePlayer)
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

        if (!result.Success)
        {
            GD.Print($"Illegal move: {result.Reason}");
            HighlightIllegal(holeIndex);
            return; // keep FROM selected so user can try again
        }

        // MakeMove will be called automatically via _game.MoveExecuted event
    }

    private int GetPinOwnerAtHole(int holeIndex)
    {
        var pinId = _game.State.HoleOccupantPinId[holeIndex];
        return pinId.HasValue ? _game.State.Pins[pinId.Value].OwnerPlayer : -1;
    }

    // --- Game Flow ---

    private async void MakeMove(int fromHole, int toHole)
    {
        // Animate the moved pin (based on new state)
        await AnimateMove(fromHole, toHole);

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

        //-----------------Multiplayer Additions----------------------//
        if (myTurn) {
             Rpc("SendMove", fromHole, toHole);
            myTurn = false;
        }
        else {
            myTurn = true;
        }
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer)]
    private void SendMove(int from, int to)
    { // Called on the other machine, only ran on other machine
        _game.Move(from, to);
    }
    //-------------------------------------------------------------//
    
    private void UpdateGameOverState()
    {
        if (_game.State.Phase != Phase.GameOver)
        {
            _gameOverAnnounced = false;
            return;
        }

        if (_gameOverAnnounced)
            return;

        _gameOverAnnounced = true;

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

    public Vector2 GetHoleWorldCenter(int holeIndex)
    {
        if (!_holeIndexToCell.TryGetValue(holeIndex, out var cell))
        {
            GD.PrintErr($"No hole cell mapping for hole index {holeIndex}.");
            return HolesLayer.ToGlobal(Vector2.Zero);
        }

        var localPos = HolesLayer.MapToLocal(cell);
        return HolesLayer.ToGlobal(localPos);
    }

    private Vector2 GetPinWorldCenter(int holeIndex)
    {
        return GetHoleWorldCenter(holeIndex) + PinWorldOffset;
    }

    private Vector2 GetValidMoveWorldCenter(int holeIndex)
    {
        return GetHoleWorldCenter(holeIndex) + ValidMoveWorldOffset;
    }

    private Vector2 GetOctagonWorldCenter(int octIndex)
    {
        if (!_octIndexToCell.TryGetValue(octIndex, out var cell))
        {
            GD.PrintErr($"No octagon cell mapping for octagon index {octIndex}.");
            return TilesLayer.ToGlobal(Vector2.Zero);
        }

        var localPos = TilesLayer.MapToLocal(cell);
        return TilesLayer.ToGlobal(localPos);
    }

    private Vector2 GetTileWorldCenter(int octIndex)
    {
        return GetOctagonWorldCenter(octIndex) + TileWorldOffset;
    }


    // --- Board Visualization ---

    public bool PinAtHole(int holeIndex)
    {
        return _game.State.HoleOccupantPinId[holeIndex].HasValue;
    }

    private void SpawnPinsFromGameState()
    {
        // Clear existing pin nodes
        foreach (var kv in _pinIdToNode)
            kv.Value.QueueFree();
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

    private void ShowValidMovesFromSelected(int fromHole)
    {
        ClearValidMoves();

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

    private void SpawnValidMoveFx(int toHole)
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

    private void ClearValidMoves()
    {
        foreach (var kv in _validMoveFxByHole)
            kv.Value.QueueFree();

        _validMoveFxByHole.Clear();
    }

    // --- Animation & Board Sync ---

    private async Task AnimateMove(int fromHole, int toHole)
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

        bool previousZAsRelative = pinNode.ZAsRelative;
        int previousZIndex = pinNode.ZIndex;

        pinNode.ZAsRelative = false;
        pinNode.ZIndex = System.Math.Max(PinZIndex, System.Math.Max(HolesLayerZIndex, ValidMoveZIndex) + 10);

        try
        {
            await pinNode.AnimateToHole(toHole, GetPinWorldCenter(toHole), 0.5f);
        }
        finally
        {
            pinNode.ZAsRelative = previousZAsRelative;
            pinNode.ZIndex = previousZIndex;
        }
    }

    private void RefreshBoardFromGame()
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

    private PlayerId? ShadeToOwner(Shade? shade)
    {
        if (shade == null) return null;

        return shade.Value switch
        {
            Shade.Light => PlayerId.Player1,
            Shade.Dark => PlayerId.Player2,
            _ => null
        };
    }

    private void ClearOctagonTiles()
    {
        foreach (var kv in _octIndexToTileNode)
            kv.Value.QueueFree();
        _octIndexToTileNode.Clear();
    }

    private void RefreshOctagonTilesFromGame()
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

    private void HighlightFrom(int holeIndex)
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

    private void ClearHighlights()
    {
        if (_selectedPin != null)
        {
            _selectedPin.PlayDefault();
            _selectedPin = null;

            ClearValidMoves();
        }
    }

    private void HighlightIllegal(int holeIndex) { }
}
