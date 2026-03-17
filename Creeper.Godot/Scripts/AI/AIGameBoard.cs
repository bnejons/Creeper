using AI.MCTS;
using Creeper.Core;
using Godot;
using System;
using System.Collections.Generic;
using System.ComponentModel;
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

        UpdateGameOverState();
        UpdateUndoButtonState();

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

        if (!result.Success)
        {
            GD.Print($"Illegal move: {result.Reason}");
            HighlightIllegal(holeIndex);
            return; // keep FROM selected so user can try again
        }

        HintText.Visible = false;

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

        if (_game.State.Phase == Phase.Playing && _game.CheckWin())
        {
            _game.State.Phase = Phase.GameOver;
            _game.State.EndReason = "WinConditionMet";
        }

        UpdateGameOverState();
        UpdateUndoButtonState();


        if(_game.State.ActivePlayer == AIPlayer)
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
        var move = await Task.Run(()=> MCTS.mctsSearch(_game.State, _game.BoardDef, Difficulty.Hard));
        if (move.HasValue) {
            HintText.Text = $"From: {move.Value.From}, To: {move.Value.To}";
            HintText.Visible = true;
        }
        //_game.Move(move.Value.From,move.Value.To);
    }
}
