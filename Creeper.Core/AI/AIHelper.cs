using AI.MCTS;
using Creeper.Core;

public class AIHelper
{
    Game game = new Game();
    public string getMoveFromAI(string state)
    {
        game = new Game(SoftserveCodec.ParseState(state), game.BoardDef);
        
        AI.MCTS.Action? move = MCTS.mctsSearch(game, 50000, 1);

        return SoftserveCodec.EncodeAction(move.Value.From, move.Value.To);
    }
}