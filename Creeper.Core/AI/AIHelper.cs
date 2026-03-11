using AI.MCTS;
using Creeper.Core;

public class AIHelper
{
    Game game = new Game();
    public string getMoveFromAI(string state)
    {
        game = new Game(SoftserveCodec.ParseState(state), game.BoardDef);
        
        AI.MCTS.Action? move = MCTS.mctsSearch(Game.CloneState(game.State), game.BoardDef, Difficulty.Hard);

        return SoftserveCodec.EncodeAction(move.Value.From, move.Value.To);
    }
}