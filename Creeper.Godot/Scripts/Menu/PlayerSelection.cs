using Godot;
using System;
using Creeper.Core;
using AI.MCTS;

public partial class PlayerSelection : Control
{
    private const string AI_GAME_SCENE = "res://Scenes/AI/AIGameBoard.tscn";
    private const string MAIN_MENU_SCENE = "res://Scenes/Menu/MainMenu.tscn";

    [Export] TextureButton _player1;
    [Export] TextureButton _player2;
    [Export] HBoxContainer _difficultySelection = null!;

    private static readonly Color SelectedColor = new(1, 1, 1);
    private static readonly Color UnselectedColor = new(0.5f, 0.5f, 0.5f);

    public override void _Ready()
    {
        var back = GetNode<Button>("BackButton");

        var easyAI = GetNode<Button>("DifficultySelection/EasyAIButton");
        var mediumAI = GetNode<Button>("DifficultySelection/MediumAIButton");
        var hardAI = GetNode<Button>("DifficultySelection/HardAIButton");

        _player1.Pressed += () =>
        {
            GetNode<GameData>("/root/GameData").UserPlayer = 0;
            _difficultySelection.Visible = true;
            _player1.Modulate = SelectedColor;
            _player2.Modulate = UnselectedColor;
        };

        _player2.Pressed += () =>
        {
            GetNode<GameData>("/root/GameData").UserPlayer = 1;
            _difficultySelection.Visible = true;
            _player2.Modulate = SelectedColor;
            _player1.Modulate = UnselectedColor;
        };

        easyAI.Pressed += () =>
        {
            GetNode<GameData>("/root/GameData").Difficulty = Difficulty.Easy;
            GetTree().ChangeSceneToFile(AI_GAME_SCENE);
        };

        mediumAI.Pressed += () =>
        {
            GetNode<GameData>("/root/GameData").Difficulty = Difficulty.Medium;
            GetTree().ChangeSceneToFile(AI_GAME_SCENE);
        };

        hardAI.Pressed += () =>
        {
            GetNode<GameData>("/root/GameData").Difficulty = Difficulty.Hard;
            GetTree().ChangeSceneToFile(AI_GAME_SCENE);
        };

        back.Pressed += () =>
        {
            GetNode<GameData>("/root/GameData").ReturnToModePage = true;
            GetTree().ChangeSceneToFile(MAIN_MENU_SCENE);
        };

    }



}
