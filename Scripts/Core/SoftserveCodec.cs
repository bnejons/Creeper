using System;
using Creeper.Core;

public static class SoftserveCodec
{
    // --- State decoding: Softserve 86-char -> GameState ---
    public static GameState ParseState(string state)
    {
        if (state == null) throw new ArgumentNullException(nameof(state));
        if (state.Length != 86) throw new ArgumentException("Softserve state must be 86 chars.");

        string pins49 = state.Substring(0, 49);
        string paths36 = state.Substring(49, 36);
        char next = state[85];

        var gs = new GameState
        {
            Phase = Phase.Playing,
            ActivePlayer = (next == 'x') ? 0 : (next == 'o') ? 1 : throw new ArgumentException("Bad next-player char."),
            Pins = new PinState[16],
            HoleOccupantPinId = new int?[45],
            OctagonTop = new Shade?[32],
            TurnNumber = 0
        };

        // Fill pins + hole occupancy from 7x7 pins grid (skip corners)
        int xCount = 0;
        int oCount = 0;

        for (int r = 0; r < 7; r++)
        for (int c = 0; c < 7; c++)
        {
            char ch = pins49[r * 7 + c];

            // corners: a1,g1,a7,g7 -> must be treated as empty
            if (IsCorner7(r, c))
                continue;

            int holeId = HoleIdFrom7x7(r, c);
            if (ch == '.') continue;

            if (ch == 'x')
            {
                int pinId = xCount;           // 0..7
                xCount++;
                PlacePin(gs, pinId, ownerPlayer: 0, holeId);
            }
            else if (ch == 'o')
            {
                int pinId = 8 + oCount;       // 8..15
                oCount++;
                PlacePin(gs, pinId, ownerPlayer: 1, holeId);
            }
            else
            {
                throw new ArgumentException($"Bad pin char '{ch}' in pins grid.");
            }
        }

        // Fill octagon ownership from 6x6 paths grid (skip corners)
        for (int r = 0; r < 6; r++)
        for (int c = 0; c < 6; c++)
        {
            char ch = paths36[r * 6 + c];

            if (IsCorner6(r, c))
                continue;

            int octId = OctIdFrom6x6(r, c);

            gs.OctagonTop[octId] = ch switch
            {
                '.' => null,
                'x' => Shade.Light,   // player0
                'o' => Shade.Dark,    // player1
                _   => throw new ArgumentException($"Bad path char '{ch}' in paths grid.")
            };
        }

        // Any unused pins (e.g., if something weird happens) mark captured
        for (int i = 0; i < gs.Pins.Length; i++)
        {
            if (gs.Pins[i] == null)
                gs.Pins[i] = new PinState { PinId = i, OwnerPlayer = (i < 8) ? 0 : 1, HoleId = -1, Captured = true };
        }

        return gs;
    }

    private static void PlacePin(GameState gs, int pinId, int ownerPlayer, int holeId)
    {
        gs.Pins[pinId] = new PinState
        {
            PinId = pinId,
            OwnerPlayer = ownerPlayer,
            HoleId = holeId,
            Captured = false
        };
        gs.HoleOccupantPinId[holeId] = pinId;
    }

    // --- Action decoding: "a5a4" -> fromHoleId/toHoleId ---
    public static (int fromHoleId, int toHoleId) ParseAction(string action)
    {
        if (action == null) throw new ArgumentNullException(nameof(action));
        if (action.Length != 4) throw new ArgumentException("Softserve action must be 4 chars (e.g. a5a4).");

        int c1 = action[0] - 'a';
        int r1 = (action[1] - '1'); // 0-based row
        int c2 = action[2] - 'a';
        int r2 = (action[3] - '1');

        if (c1 < 0 || c1 > 6 || c2 < 0 || c2 > 6 || r1 < 0 || r1 > 6 || r2 < 0 || r2 > 6)
            throw new ArgumentException("Bad action coordinates.");

        if (IsCorner7(r1, c1) || IsCorner7(r2, c2))
            throw new ArgumentException("Action references a corner (invalid hole).");

        return (HoleIdFrom7x7(r1, c1), HoleIdFrom7x7(r2, c2));
    }

    // --- Action encoding: holeIds -> "a5a4" ---
    public static string EncodeAction(int fromHoleId, int toHoleId)
    {
        var (r1, c1) = HoleIdTo7x7(fromHoleId);
        var (r2, c2) = HoleIdTo7x7(toHoleId);

        return $"{(char)('a' + c1)}{(char)('1' + r1)}{(char)('a' + c2)}{(char)('1' + r2)}";
    }

    // ---- Mapping helpers ----

    // 7x7 corners (0-based)
    private static bool IsCorner7(int r, int c) =>
        (r == 0 && c == 0) || (r == 0 && c == 6) || (r == 6 && c == 0) || (r == 6 && c == 6);

    // 6x6 corners (0-based)
    private static bool IsCorner6(int r, int c) =>
        (r == 0 && c == 0) || (r == 0 && c == 5) || (r == 5 && c == 0) || (r == 5 && c == 5);

    // Row-major ID skipping corners:
    // Row 0: 5 holes (c=1..5)
    // Rows 1..5: 7 holes (c=0..6)
    // Row 6: 5 holes (c=1..5)
    private static int HoleIdFrom7x7(int r, int c)
    {
        if (IsCorner7(r, c)) throw new ArgumentException("Corner has no hole.");

        if (r == 0) return (c - 1);                   // 0..4
        if (r == 6) return 40 + (c - 1);              // 40..44
        return 5 + (r - 1) * 7 + c;                   // 5..39
    }

    private static (int r, int c) HoleIdTo7x7(int holeId)
    {
        if (holeId < 0 || holeId >= 45) throw new ArgumentOutOfRangeException(nameof(holeId));

        if (holeId <= 4) return (0, holeId + 1);
        if (holeId >= 40) return (6, (holeId - 40) + 1);

        int k = holeId - 5;              // 0..34
        int r = 1 + (k / 7);             // 1..5
        int c = k % 7;                   // 0..6
        return (r, c);
    }

    // 6x6 octagon IDs skipping corners:
    // Row 0: 4 (c=1..4) => 0..3
    // Rows 1..4: 6 each => 4..27
    // Row 5: 4 (c=1..4) => 28..31
    private static int OctIdFrom6x6(int r, int c)
    {
        if (IsCorner6(r, c)) throw new ArgumentException("Corner has no octagon.");

        if (r == 0) return (c - 1);                   // 0..3
        if (r == 5) return 28 + (c - 1);              // 28..31
        return 4 + (r - 1) * 6 + c;                   // 4..27
    }

    // --- Convert a Softserve action into your Move ---
    public static Move ToMove(GameState s, int playerIndex, string action)
    {
        var (fromHole, toHole) = ParseAction(action);

        int? pinId = s.HoleOccupantPinId[fromHole];
        if (pinId is null)
            throw new ArgumentException("No pin at action start hole.");

        // Kind/over info should be derived by looking up legal moves (so we match your Rules tables).
        // We'll choose the matching legal Move object.
        // NOTE: Rules.GetLegalMoves already filters to active player/phase.
        var board = BoardDefinition_Manual.Create(); // or inject this instead
        var legal = Rules.GetLegalMoves(s, board, playerIndex);

        foreach (var m in legal)
        {
            if (m.PinId == pinId.Value && m.ToHoleId == toHole)
                return m;
        }

        throw new ArgumentException("Action is not legal in this state (by local rules).");
    }
}
