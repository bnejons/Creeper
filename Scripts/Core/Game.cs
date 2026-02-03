using System.Collections.Generic;

namespace Creeper.Core;

public sealed class Game
{
    public GameState State { get; private set; } = CreateInitialGameState();
    public BoardDefinition BoardDef { get; private set; } = BoardDefinition_Manual.Create();

    static GameState CreateInitialGameState()
    {
        var state = new GameState
        {
            Phase = Phase.Playing,
            ActivePlayer = 0,
            Pins = new PinState[16],
            HoleOccupantPinId = new int?[45],
            OctagonTop = new Shade?[32]
        };

        // Player 0 (Player1): holes 3,4,11,18,20,33,40,41
        int[] p1Holes = { 3, 4, 11, 18, 26, 33, 40, 41 };
        for (int i = 0; i < 8; i++)
        {
            state.Pins[i] = new PinState { PinId = i, OwnerPlayer = 0, HoleId = p1Holes[i], Captured = false };
            state.HoleOccupantPinId[p1Holes[i]] = i;
        }

        // Player 1 (Player2): holes 0,1,5,12,43,44,39,32
        int[] p2Holes = { 0, 1, 5, 12, 43, 44, 39, 32 };
        for (int i = 0; i < 8; i++)
        {
            state.Pins[8 + i] = new PinState { PinId = 8 + i, OwnerPlayer = 1, HoleId = p2Holes[i], Captured = false };
            state.HoleOccupantPinId[p2Holes[i]] = 8 + i;
        }

        return state;
    }

    public MoveResult Move(int fromHole, int toHole)
    {
        var pinId = State.HoleOccupantPinId[fromHole];
        if (pinId == null)
            return Illegal($"No pin at hole {fromHole} to move.");

        // Only allow moving the active player's pin (nice safety)
        var pin = State.Pins[pinId.Value];
        if (pin.OwnerPlayer != State.ActivePlayer)
            return Illegal($"That pin does not belong to the active player.");

        var moves = Rules.GetLegalMoves(State, BoardDef, State.ActivePlayer);
        var move = moves.Find(m => m.PinId == pinId.Value && m.ToHoleId == toHole);
        if (move.Equals(default(Move)))
            return Illegal($"Illegal move for pin {pinId.Value} from hole {fromHole} to hole {toHole}.");

        MoveResult result = Rules.ApplyMove(State, BoardDef, move, out string reason);
        return result;
    }

    private static MoveResult Illegal(string reason)
    {
        return new MoveResult(false, reason);
    }

    public int GetFromHole(int pinId)
    {
        var pin = State.Pins[pinId];
        return pin.HoleId;
    }
}
