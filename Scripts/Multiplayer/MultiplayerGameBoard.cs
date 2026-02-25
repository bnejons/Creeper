using Godot;
//using System;
using Creeper.Core;
using System.Collections.Generic;

public partial class MultiplayerGameBoard : Node2D
{
    private const string MAIN_MENU_SCENE = "res://Scenes/Menu/MainMenu.tscn";

    [Export] public TileMapLayer HolesLayer;

    // Assign in Inspector
    [Export] public PackedScene Player1PinScene; // green
    [Export] public PackedScene Player2PinScene; // Purple

    [Export] public PackedScene ValidMoveHighlightScene;

    [Export] public TileMapLayer TilesLayer;        // This is your octagon/tile positions layer
    [Export] public PackedScene Player1TileScene;   // Player1Tile.tscn
    [Export] public PackedScene Player2TileScene;   // Player2Tile.tscn
    [Export] public Button UndoButton;
    [Export] public Button? MainMenuButton;

    [Signal] public delegate void MoveEventHandler(int fromHole, int toHole);

    private readonly Dictionary<int, Vector2I> _octIndexToCell = new();          // octIndex -> cell
    private readonly Dictionary<int, Node2D> _octIndexToTileNode = new();        // octIndex -> spawned node


    private readonly Dictionary<int, Node2D> _validMoveFxByHole = new();

    private Game _game;
    private int? _selectedFrom = null;
    private Pin _selectedPin = null;
    private bool _gameOverAnnounced = false;


    // holeIndex <-> cell
    private readonly Dictionary<int, Vector2I> _holeIndexToCell = new();
    private readonly Dictionary<Vector2I, int> _cellToHoleIndex = new();

    // pinId -> Pin node (PinId is your core stable ID 0..15)
    private readonly Dictionary<int, Pin> _pinIdToNode = new();

    public override void _Ready()
    {
        _game = new Game();

        if (HolesLayer == null)
            HolesLayer = GetNode<TileMapLayer>("Holes");

        if (TilesLayer == null)
            TilesLayer = GetNode<TileMapLayer>("Tiles");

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

    private void BuildHoleMaps()
    {
        _holeIndexToCell.Clear();
        _cellToHoleIndex.Clear();

        int idx = 0;
        for (int y = 0; y < 7; y++)
            for (int x = 0; x < 7; x++)
            {
                bool isCorner = (x == 0 || x == 6) && (y == 0 || y == 6);
                if (isCorner) continue;

                var cell = new Vector2I(x, y);
                _holeIndexToCell[idx] = cell;
                _cellToHoleIndex[cell] = idx;
                idx++;
            }
    }

    private void BuildOctagonMapsFromTilesLayer()
    {
        _octIndexToCell.Clear();

        var cellsGodot = TilesLayer.GetUsedCells();
        var cells = new List<Vector2I>(cellsGodot);
        cells.Sort((a, b) => a.Y != b.Y ? a.Y.CompareTo(b.Y) : a.X.CompareTo(b.X));

        if (cells.Count != 32)
            GD.PrintErr($"TilesLayer must have exactly 32 painted cells for octagons. Found {cells.Count}.");

        for (int i = 0; i < cells.Count && i < 32; i++)
            _octIndexToCell[i] = cells[i];
    }


    public override void _UnhandledInput(InputEvent e)
    {
        if (_game.State.Phase != Phase.Playing)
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

    private void OnHoleClicked(int holeIndex)
    {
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
        if (pinId == null)
            return -1;

        var pin = _game.State.Pins[pinId.Value];
        return pin.OwnerPlayer;
    }

    private void MakeMove(int fromHole, int toHole)
    {
        // Animate the moved pin (based on new state)
        AnimateMove(fromHole, toHole);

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
        Rpc("SendMove", fromHole, toHole);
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

    public Vector2 GetHoleWorldCenter(int holeIndex)
    {
        var cell = _holeIndexToCell[holeIndex];
        var localPos = HolesLayer.MapToLocal(cell);
        return HolesLayer.ToGlobal(localPos);
    }

    private Vector2 GetOctagonWorldCenter(int octIndex)
    {
        var cell = _octIndexToCell[octIndex];
        var localPos = TilesLayer.MapToLocal(cell);
        return TilesLayer.ToGlobal(localPos);
    }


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

            // OwnerPlayer: 0 -> Player1, 1 -> Player2
            var owner = (ps.OwnerPlayer == 0) ? PlayerId.Player1 : PlayerId.Player2;
            var scene = (owner == PlayerId.Player1) ? Player1PinScene : Player2PinScene;

            var pinNode = (Pin)scene.Instantiate();
            AddChild(pinNode);

            pinNode.Init(owner, ps.HoleId);
            pinNode.TeleportToHole(ps.HoleId, GetHoleWorldCenter(ps.HoleId));

            _pinIdToNode[pinId] = pinNode;
        }
    }

    private void ShowValidMovesFromSelected(int fromHole)
    {
        ClearValidMoves();

        // Need a pin on the selected hole
        var pinId = _game.State.HoleOccupantPinId[fromHole];
        if (pinId == null) return;

        // Ask core for legal moves for the active player, then filter to this pin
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

        // no duplicates
        if (_validMoveFxByHole.ContainsKey(toHole)) return;

        var fx = (Node2D)ValidMoveHighlightScene.Instantiate();
        AddChild(fx);

        fx.GlobalPosition = GetHoleWorldCenter(toHole);

        // Ensure it draws above TileMaps (and usually above pins too if desired)
        fx.ZIndex = 50;

        // If it has AnimatedSprite2D child "Sprite", play "valid"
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


    private void AnimateMove(int fromHole, int toHole)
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

        pinNode.AnimateToHole(toHole, GetHoleWorldCenter(toHole));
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
                // Keep it simple: teleport to truth (you can refine to avoid snapping later)
                pinNode.TeleportToHole(ps.HoleId, GetHoleWorldCenter(ps.HoleId));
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
                    node.QueueFree();
                    _octIndexToTileNode.Remove(oct);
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
                node.ZIndex = -5;

                _octIndexToTileNode[oct] = node;

                // Optional: play placed animation if your tile scene has it
                var anim = node.GetNodeOrNull<AnimatedSprite2D>("Sprite");
                if (anim?.SpriteFrames != null && anim.SpriteFrames.HasAnimation("placed"))
                    anim.Play("placed");
            }

            // Always keep it positioned correctly
            node.GlobalPosition = GetOctagonWorldCenter(oct);
        }
    }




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
