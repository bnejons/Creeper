using AI.MCTS;
using Creeper.Core;

public class AIHelper
{
    Game game = new Game();
    public string getMoveFromAI(string state)
    {
        game = new Game(SoftserveCodec.ParseState(state), game.BoardDef);
        
        (int, int)? move = MCTS.mctsSearch(game, 20000);

        return SoftserveCodec.EncodeAction(move.Value.Item1, move.Value.Item2);
    }
}