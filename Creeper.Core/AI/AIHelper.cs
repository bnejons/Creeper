using AI.MCTS;
using Creeper.Core;

public class AIHelper
{
    Game game = new Game();
    public string getMoveFromAI(string state)
    {
        game = new Game(SoftserveCodec.ParseState(state), game.BoardDef);
        
        Move? move = MCTS.mctsSearch(game);

        return SoftserveCodec.EncodeAction(game.GetPinHole(move.Value.PinId), move.Value.ToHoleId);
    }
}