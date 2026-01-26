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
        
        // Place 8 pins for each player in starting positions
        // Player 0 (Light): holes 3,4,11,18,20,33,40,41
        int[] lightHoles = { 3, 4, 11, 18, 20, 33, 40, 41 };
        for (int i = 0; i < 8; i++)
        {
            state.Pins[i] = new PinState { PinId = i, OwnerPlayer = 0, HoleId = lightHoles[i], Captured = false };
            state.HoleOccupantPinId[lightHoles[i]] = i;
        }
        
        // Player 1 (Dark): holes 0,1,5,12,43,44,39,32
        int[] darkHoles = { 0, 1, 5, 12, 43, 44, 39, 32 };
        for (int i = 0; i < 8; i++)
        {
            state.Pins[8 + i] = new PinState { PinId = 8 + i, OwnerPlayer = 1, HoleId = darkHoles[i], Captured = false };
            state.HoleOccupantPinId[darkHoles[i]] = 8 + i;
        }
        
        return state;
    }

    public void Move(int fromHole, int toHole)
    {
        var pinId = State.HoleOccupantPinId[fromHole];
        if (pinId == null)
            throw new System.Exception($"No pin at hole {fromHole} to move.");

        var pin = State.Pins[pinId.Value];
        var moves = Rules.GetLegalMoves(State, BoardDef, State.ActivePlayer);
        var move = moves.Find(m => m.PinId == pinId.Value && m.ToHoleId == toHole);
        if (move.Equals(default(Move)))
            throw new System.Exception($"Illegal move for pin {pinId.Value} from hole {fromHole} to hole {toHole}.");

        bool success = Rules.ApplyMove(State, BoardDef, move, out string reason);
        if (!success)
            throw new System.Exception($"Failed to apply move: {reason}");
    }

    public int GetFromHole(int pinId)
    {
        var pin = State.Pins[pinId];
        return pin.HoleId;
    }
}