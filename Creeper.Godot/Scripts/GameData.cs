using AI.MCTS;
using Creeper.Core;
using Godot;

public partial class GameData : Node
{
    public Difficulty Difficulty = Difficulty.Easy;
    public int UserPlayer = 0; // 0 = Light, 1 = Dark
    public string Player1Name = "Player 1";
    public string Player2Name = "Player 2";
    public bool ReturnToModePage = false;
    public Game SavedGame = null;
    public string ReturnScene = null;

    // Settings
    public bool ShowValidMoves = true;
    public bool TurnTimerEnabled = false;
    public int TurnTimerSeconds = 15;
    public int AnimationSpeed = 1; // 0 = Off, 1 = Normal, 2 = Fast
    public bool isFullScreen = true;
    public bool win = false;
    public bool HintEnabled = true;
    public int HintDelay = 10;

    // Multiplayer
    public string UserName = "";
}