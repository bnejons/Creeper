using AI.MCTS;
using Creeper.Core;
using Godot;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

public partial class AIGameBoard : GameBoard
{
    private const string MAIN_MENU_SCENE = "res://Scenes/Menu/MainMenu.tscn";

    // --- Fields ---

    //private readonly Dictionary<int, Vector2I> _holeIndexToCell = new();
    //private readonly Dictionary<Vector2I, int> _cellToHoleIndex = new();
    //private readonly Dictionary<int, Vector2I> _octIndexToCell = new();
    //private readonly Dictionary<int, Node2D> _octIndexToTileNode = new();
    //private readonly Dictionary<int, Node2D> _validMoveFxByHole = new();
    //private readonly Dictionary<int, Pin> _pinIdToNode = new();

    //private Game _game = default!;
    //private int? _selectedFrom = null;
    //private Pin? _selectedPin = null;
    //private bool _gameOverAnnounced = false;

    //private bool isHuman = true; 

    //public event System.Action OnMoveComplete;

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

        _game.MoveExecuted += MakeMove;
        //OnMoveComplete += OnMoveCompleted;

        UpdateGameOverState();
        UpdateUndoButtonState();
    }

    public override async void MakeMove(int fromHole, int toHole)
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

        if(_game.State.ActivePlayer == 1)
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            OnMoveCompleted();
        }
    }

    private async void OnMoveCompleted()
    {
        GD.Print("OnMoveCompleted Entered");
        if (_game.State.Phase == Phase.Playing)
        {
            var move = await Task.Run(()=> MCTS.mctsSearch(_game.State, _game.BoardDef));
            _game.Move(move.Value.From,move.Value.To);
        }
    }
}
