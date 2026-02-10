using System;
using System.Collections.Generic;

namespace Creeper.Core;

public sealed class Game
{
    public GameState State { get; private set; } = CreateInitialGameState();
    public BoardDefinition BoardDef { get; private set; } = BoardDefinition_Manual.Create();
    public Stack<GameState> GameHistory { get; private set; } = new Stack<GameState>();

    public Game() { }

    public Game(GameState state, BoardDefinition boardDef)
    {
        State = state ?? throw new ArgumentNullException(nameof(state));
        BoardDef = boardDef ?? throw new ArgumentNullException(nameof(boardDef));
    }

    static GameState CreateInitialGameState()
    {
        var state = new GameState
        {
            Phase = Phase.Playing,
            ActivePlayer = 0,
            MachinePlayer = -1,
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

    public void SetMachinePlayer(Shade shade)
    {
        if (shade == Shade.Light)
            State.MachinePlayer = 0;
        else if (shade == Shade.Dark)
            State.MachinePlayer = 1;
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

        var moves = GetLegalMoves(State, BoardDef, State.ActivePlayer);
        var move = moves.Find(m => m.PinId == pinId.Value && m.ToHoleId == toHole);
        if (move.Equals(default(Move)))
            return Illegal($"Illegal move for pin {pinId.Value} from hole {fromHole} to hole {toHole}.");

        MoveResult result = ApplyMove(State, BoardDef, move, out string reason);
        return result;
    }

    public List<Move> GetLegalMoves(int player)
    {
        return GetLegalMoves(State, BoardDef, player);
    }

    public List<Move> GetLegalMovesForPin(int player, int pinId)
    {
        var allMoves = GetLegalMoves(State, BoardDef, player);
        var pinMoves = allMoves.FindAll(m => m.PinId == pinId);
        return pinMoves;
    }

    public int GetActivePlayer() => State.ActivePlayer;

    public int GetPinHole(int pinId)
    {
        var pin = State.Pins[pinId];
        return pin.HoleId;
    }

    public bool CheckWin()
    {
        return CheckWin(State, BoardDef);
    }

    public void Undo()
    {
        if (GameHistory.Count > 0)
        {
            State = GameHistory.Pop();
        }
    }

    // --- Rules helpers moved here as private methods ---

    private static void AddGameHistory(GameState s)
    {
        GameHistory.Push(s);
        // Check for threefold repetition
        int repetitions = 0;
        foreach (var pastStates in GameHistory)
        {
            if (s == pastStates)
            {
                repetitions++;
                if (repetitions >= 3)
                {
                    s.Phase = Phase.GameOver;
                    s.WinnerPlayer = null;
                    s.EndReason = "Draw_ThreefoldRepetition";
                    return;
                }
            }
        }
    }

    private static MoveResult Illegal(string reason)
    {
        return new MoveResult(false, reason);
    }

    private static List<Move> GetLegalMoves(GameState s, BoardDefinition b, int player)
    {
        var moves = new List<Move>();

        if (s.Phase != Phase.Playing) return moves;
        if (player != s.ActivePlayer) return moves;

        foreach (var pin in s.Pins)
        {
            if (pin.OwnerPlayer != player || pin.Captured) continue;

            int from = pin.HoleId;

            // 1) Step (orth/vert adjacency)
            foreach (int to in b.Adjacent[from])
            {
                if (IsHoleEmpty(s, to))
                    moves.Add(new Move(player, pin.PinId, to, MoveKind.Step));
            }

            // 2) Diagonal jumps
            foreach (var j in b.DiagJumps[from])
            {
                if (!IsHoleEmpty(s, j.ToHoleId)) continue;

                moves.Add(new Move(player, pin.PinId, j.ToHoleId,
                    j.OverIsHomeBase ? MoveKind.DiagJumpOverHomeBase : MoveKind.DiagJumpOverOctagon,
                    OverOctagonId: j.OverOctagonId));
            }

            // 3) Capture jumps (orth/vert jump over opponent pin)
            foreach (var cj in b.CaptureJumps[from])
            {
                if (!IsHoleEmpty(s, cj.ToHoleId)) continue;

                int? overPinId = s.HoleOccupantPinId[cj.OverHoleId];
                if (overPinId is null) continue;

                var overPin = s.Pins[overPinId.Value];
                if (overPin.Captured) continue;
                if (overPin.OwnerPlayer == player) continue; // can’t jump own pin

                moves.Add(new Move(player, pin.PinId, cj.ToHoleId, MoveKind.CaptureJump, OverHoleId: cj.OverHoleId));
            }
        }

        return moves;
    }

    private static MoveResult ApplyMove(GameState s, BoardDefinition b, Move m, out string rejectReason)
    {
        rejectReason = null!;
        if (s.Phase != Phase.Playing) { rejectReason = "NotPlaying"; return MoveResult.Illegal(rejectReason); }
        if (m.PlayerIndex != s.ActivePlayer) { rejectReason = "NotYourTurn"; return MoveResult.Illegal(rejectReason); }
        if (m.PinId < 0 || m.PinId >= s.Pins.Length) { rejectReason = "BadPinId"; return MoveResult.Illegal(rejectReason); }

        var pin = s.Pins[m.PinId];
        if (pin.Captured) { rejectReason = "PinCaptured"; return MoveResult.Illegal(rejectReason); }
        if (pin.OwnerPlayer != m.PlayerIndex) { rejectReason = "NotYourPin"; return MoveResult.Illegal(rejectReason); }

        if (m.ToHoleId < 0 || m.ToHoleId >= b.HoleCount) { rejectReason = "BadHoleId"; return MoveResult.Illegal(rejectReason); }
        if (!IsHoleEmpty(s, m.ToHoleId)) { rejectReason = "DestinationNotEmpty"; return MoveResult.Illegal(rejectReason); }

        // Validate move kind matches board tables (prevents cheating)
        if (!IsMoveLegalByTables(s, b, m, pin.HoleId)) { rejectReason = "IllegalMove"; return MoveResult.Illegal(rejectReason); }

        // ---- APPLY ----
        s.TurnNumber++;

        // Move the pin on the hole map
        s.HoleOccupantPinId[pin.HoleId] = null;
        pin.HoleId = m.ToHoleId;
        s.HoleOccupantPinId[pin.HoleId] = pin.PinId;

        // Effects:
        if (m.Kind == MoveKind.DiagJumpOverOctagon)
        {
            var shade = s.PlayerShade[m.PlayerIndex];
            int oct = m.OverOctagonId;

            // place or flip: just set top shade to mover
            s.OctagonTop[oct] = shade;
        }
        else if (m.Kind == MoveKind.CaptureJump)
        {
            // capture the jumped pin
            int overHole = m.OverHoleId;
            int? overPinId = s.HoleOccupantPinId[overHole];
            if (overPinId is null) { rejectReason = "CaptureMissingTarget"; return MoveResult.Illegal(rejectReason); }

            var captured = s.Pins[overPinId.Value];
            if (captured.OwnerPlayer == m.PlayerIndex || captured.Captured)
            {
                rejectReason = "CaptureInvalidTarget";
                return MoveResult.Illegal(rejectReason);
            }

            captured.Captured = true;
            s.HoleOccupantPinId[overHole] = null;
        }

        // Check win
        if (CheckWin(s, b))
        {
            s.Phase = Phase.GameOver;
            s.WinnerPlayer = m.PlayerIndex;
            s.EndReason = "WinConditionMet";
            return MoveResult.Ok();
        }

        // Add to history and check for threefold repetition
        AddGameHistory(s);

        // Next player 
        s.ActivePlayer = (s.ActivePlayer + 1) % 2;

        // Draw if next player has no moves
        var nextMoves = GetLegalMoves(s, b, s.ActivePlayer);
        if (nextMoves.Count == 0)
        {
            s.Phase = Phase.GameOver;
            s.WinnerPlayer = null;
            s.EndReason = "Draw_NoLegalMoves";
        }

        return MoveResult.Ok();
    }

    private static bool CheckWin(GameState s, BoardDefinition b)
    {
        for (int player = 0; player < 2; player++)
        {
            var shade = s.PlayerShade[player];

            int homeA = b.PlayerHomeBases[player][0];
            int homeB = b.PlayerHomeBases[player][1];

            // Start octagons: those touching homeA with top == player shade
            var start = new Queue<int>();
            var visited = new HashSet<int>();

            foreach (int oct in b.HomeBaseTouchesOctagons[homeA])
            {
                if (s.OctagonTop[oct] == shade && visited.Add(oct))
                    start.Enqueue(oct);
            }

            // Target octagons: those touching homeB
            var targetSet = new HashSet<int>(b.HomeBaseTouchesOctagons[homeB]);

            while (start.Count > 0)
            {
                int cur = start.Dequeue();
                if (targetSet.Contains(cur)) {
                    s.WinnerPlayer = player;
                    return true;
                }

                foreach (int nxt in b.OctAdj[cur])
                {
                    if (visited.Contains(nxt)) continue;
                    if (s.OctagonTop[nxt] != shade) continue;
                    visited.Add(nxt);
                    start.Enqueue(nxt);
                }
            }
        }

        return false;
    }

    private static bool IsHoleEmpty(GameState s, int holeId) => s.HoleOccupantPinId[holeId] == null;

    private static bool IsMoveLegalByTables(GameState s, BoardDefinition b, Move m, int fromHole)
    {
        // Step
        if (m.Kind == MoveKind.Step)
            return b.Adjacent[fromHole].Contains(m.ToHoleId);

        // Diag jump
        if (m.Kind == MoveKind.DiagJumpOverOctagon || m.Kind == MoveKind.DiagJumpOverHomeBase)
        {
            foreach (var j in b.DiagJumps[fromHole])
            {
                if (j.ToHoleId != m.ToHoleId) continue;
                if (j.OverIsHomeBase && m.Kind != MoveKind.DiagJumpOverHomeBase) continue;
                if (!j.OverIsHomeBase && m.Kind != MoveKind.DiagJumpOverOctagon) continue;
                if (!j.OverIsHomeBase && j.OverOctagonId != m.OverOctagonId) continue;
                return true;
            }
            return false;
        }

        // Capture
        if (m.Kind == MoveKind.CaptureJump)
        {
            foreach (var cj in b.CaptureJumps[fromHole])
            {
                if (cj.ToHoleId == m.ToHoleId && cj.OverHoleId == m.OverHoleId)
                    return true;
            }
            return false;
        }

        return false;
    }
}
