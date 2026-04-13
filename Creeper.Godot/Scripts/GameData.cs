using AI.MCTS;
using Creeper.Core;
using Godot;

public partial class GameData : Node
{
    public Difficulty Difficulty = Difficulty.Easy;
    public int UserPlayer = 0; // 0 = Light, 1 = Dark
    public bool ReturnToModePage = false;
    public Game SavedGame = null;
    public string ReturnScene = null;
    public bool isFullScreen = false;

    public bool isHintEnabled = true;

    public int hintDelay = 10;
}