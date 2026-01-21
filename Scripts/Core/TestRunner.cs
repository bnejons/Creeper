using System;
using System.Linq;
using Creeper.Core;

public class TestRunner
{
    public static void Main(string[] args)
    {
        Console.WriteLine("=== Creeper Game Test Runner ===\n");

        if (args.Length == 0)
        {
            ShowUsage();
            RunDefaultTest();
            return;
        }

        string command = args[0].ToLower();
        switch (command)
        {
            case "board":
                TestBoardDefinition();
                break;
            case "moves":
                TestMoveGeneration(args.Skip(1).ToArray());
                break;
            case "play":
                TestPlayMoves(args.Skip(1).ToArray());
                break;
            case "win":
                TestWinCondition();
                break;
            case "test":
                TestPlayGame();
                break;
            default:
                Console.WriteLine($"Unknown command: {command}");
                ShowUsage();
                break;
        }
    }

    static void ShowUsage()
    {
        Console.WriteLine("Usage:");
        Console.WriteLine("  dotnet run                  - Run default tests");
        Console.WriteLine("  dotnet run board            - Test board definition");
        Console.WriteLine("  dotnet run moves [player]   - Test move generation for player (0 or 1)");
        Console.WriteLine("  dotnet run play <moves...>  - Play a sequence of moves");
        Console.WriteLine("  dotnet run win              - Test win condition");
        Console.WriteLine("  dotnet run test             - Test a full game playthrough");
        Console.WriteLine();
    }

    static void RunDefaultTest()
    {
        Console.WriteLine("Running default tests...\n");
        TestBoardDefinition();
        Console.WriteLine();
        TestMoveGeneration(new[] { "0" });
    }

    static void TestBoardDefinition()
    {
        Console.WriteLine("--- Testing Board Definition ---");
        var board = BoardDefinition_Manual.Create();
        
        Console.WriteLine($"Hole count: {board.HoleCount}");
        Console.WriteLine($"Octagon count: {board.OctagonCount}");
        Console.WriteLine($"Player 0 home bases: [{board.PlayerHomeBases[1][0]}, {board.PlayerHomeBases[1][1]}]");
        Console.WriteLine($"Player 1 home bases: [{board.PlayerHomeBases[0][0]}, {board.PlayerHomeBases[0][1]}]");
        
        // Check some adjacencies
        Console.WriteLine($"\nHole 0 adjacent to: {string.Join(", ", board.Adjacent[0])}");
        Console.WriteLine($"Hole 7 adjacent to: {string.Join(", ", board.Adjacent[7])}");
        
        // Check diagonal jumps
        Console.WriteLine($"\nHole 0 diagonal jumps: {board.DiagJumps[0].Count}");
        foreach (var j in board.DiagJumps[0])
        {
            Console.WriteLine($"  -> {j.ToHoleId} (over: {(j.OverIsHomeBase ? "HomeBase" : $"Oct{j.OverOctagonId}")})");
        }
        
        // Check octagon adjacencies
        Console.WriteLine($"\nOctagon 0 adjacent to: {string.Join(", ", board.OctAdj[0])}");
        
        Console.WriteLine("\n✓ Board definition loaded successfully");
    }

    static void TestMoveGeneration(string[] args)
    {
        Console.WriteLine("--- Testing Move Generation ---");
        
        int player = args.Length > 0 && int.TryParse(args[0], out int p) ? p : 0;
        
        var board = BoardDefinition_Manual.Create();
        var state = CreateInitialGameState();
        
        Console.WriteLine($"Testing moves for Player {player}");
        Console.WriteLine($"Active player: {state.ActivePlayer}");
        Console.WriteLine($"Phase: {state.Phase}");
        
        var moves = Rules.GetLegalMoves(state, board, player);
        Console.WriteLine($"\nFound {moves.Count} legal moves:");
        
        foreach (var move in moves.Take(10))
        {
            var pin = state.Pins[move.PinId];
            Console.WriteLine($"  Pin {move.PinId} @ hole {pin.HoleId} -> {move.ToHoleId} ({move.Kind})");
        }
        
        if (moves.Count > 10)
            Console.WriteLine($"  ... and {moves.Count - 10} more moves");
        
        Console.WriteLine($"\n✓ Move generation complete");
    }

    static void TestPlayMoves(string[] moveSpecs)
    {
        Console.WriteLine("--- Testing Move Execution ---");
        
        var board = BoardDefinition_Manual.Create();
        var state = CreateInitialGameState();
        
        Console.WriteLine("Initial state:");
        PrintGameState(state);
        
        if (moveSpecs.Length == 0)
        {
            Console.WriteLine("\nNo moves specified. Playing first legal move for each player...\n");
            
            for (int turn = 0; turn < 4; turn++)
            {
                var moves = Rules.GetLegalMoves(state, board, state.ActivePlayer);
                if (moves.Count == 0)
                {
                    Console.WriteLine("No legal moves available!");
                    break;
                }
                
                var move = moves[0];
                Console.WriteLine($"\nTurn {state.TurnNumber + 1}: Player {state.ActivePlayer} moves pin {move.PinId}");
                Console.WriteLine($"  From hole {state.Pins[move.PinId].HoleId} -> {move.ToHoleId} ({move.Kind})");
                
                bool success = Rules.ApplyMove(state, board, move, out string reason);
                Console.WriteLine($"  Result: {(success ? "✓ Success" : $"✗ Failed: {reason}")}");
                
                if (!success) break;
                if (state.Phase == Phase.GameOver)
                {
                    Console.WriteLine($"\n*** GAME OVER ***");
                    Console.WriteLine($"Winner: {(state.WinnerPlayer.HasValue ? $"Player {state.WinnerPlayer.Value}" : "Draw")}");
                    Console.WriteLine($"Reason: {state.EndReason}");
                    break;
                }
            }
        }
        else
        {
            // Parse move specs: "pinId:toHole"
            foreach (var spec in moveSpecs)
            {
                var parts = spec.Split(':');
                if (parts.Length != 2 || !int.TryParse(parts[0], out int pinId) || !int.TryParse(parts[1], out int toHole))
                {
                    Console.WriteLine($"\n✗ Invalid move spec: {spec} (use format pinId:toHole)");
                    continue;
                }
                
                var pin = state.Pins[pinId];
                var moves = Rules.GetLegalMoves(state, board, state.ActivePlayer);
                var move = moves.FirstOrDefault(m => m.PinId == pinId && m.ToHoleId == toHole);
                
                if (move.Equals(default(Move)))
                {
                    Console.WriteLine($"\n✗ Move not found in legal moves: pin {pinId} -> {toHole}");
                    continue;
                }
                
                Console.WriteLine($"\nApplying move: pin {pinId} ({pin.HoleId} -> {toHole})");
                bool success = Rules.ApplyMove(state, board, move, out string reason);
                Console.WriteLine($"  Result: {(success ? "✓ Success" : $"✗ Failed: {reason}")}");
            }
        }
        
        Console.WriteLine("\n\nFinal state:");
        PrintGameState(state);
    }

    static void TestWinCondition()
    {
        Console.WriteLine("--- Testing Win Condition ---");
        
        var board = BoardDefinition_Manual.Create();
        var state = CreateInitialGameState();
        
        // Manually create a winning path for player 0
        // Player 0: home bases 0,3; touching octagons 0,4 and 3,9
        Console.WriteLine("Creating winning path for Player 0...");
        Console.WriteLine($"Player 0 homes: {board.PlayerHomeBases[0][0]}, {board.PlayerHomeBases[0][1]}");
        Console.WriteLine($"Home 0 touches: {string.Join(", ", board.HomeBaseTouchesOctagons[0])}");
        Console.WriteLine($"Home 3 touches: {string.Join(", ", board.HomeBaseTouchesOctagons[3])}");
        
        // Set up a path from home 0 to home 3
        state.OctagonTop[0] = Shade.Light;  // touches home 0
        state.OctagonTop[1] = Shade.Light;
        state.OctagonTop[2] = Shade.Light;
        state.OctagonTop[3] = Shade.Light;  // touches home 3
        
        bool wins = Rules.CheckWin(state, board, 0);
        Console.WriteLine($"\nPlayer 0 wins: {wins}");
        
        Console.WriteLine("\n✓ Win condition test complete");
    }

    static void TestPlayGame()
    {
        Console.WriteLine("--- Testing Full Game Playthrough ---");
        
        var board = BoardDefinition_Manual.Create();
        var state = CreateInitialGameState();
        
        Console.WriteLine("Initial state:");
        PrintGameState(state);
        
        while (state.Phase != Phase.GameOver)
        {
            var moves = Rules.GetLegalMoves(state, board, state.ActivePlayer);
            if (moves.Count == 0)
            {
                Console.WriteLine($"\nNo legal moves for Player {state.ActivePlayer}. Skipping turn.");
                state.TurnNumber++;
                state.ActivePlayer = 1 - state.ActivePlayer;
                continue;
            }
            
            var move = moves[new Random().Next(moves.Count)];
            Console.WriteLine($"\nTurn {state.TurnNumber + 1}: Player {state.ActivePlayer} moves pin {move.PinId}");
            Console.WriteLine($"  From hole {state.Pins[move.PinId].HoleId} -> {move.ToHoleId} ({move.Kind})");
            
            bool success = Rules.ApplyMove(state, board, move, out string reason);
            Console.WriteLine($"  Result: {(success ? "✓ Success" : $"✗ Failed: {reason}")}");
            
            if (!success) break;
            if (state.Phase == Phase.GameOver)
            {
                Console.WriteLine($"\n*** GAME OVER ***");
                Console.WriteLine($"Winner: {(state.WinnerPlayer.HasValue ? $"Player {state.WinnerPlayer.Value}" : "Draw")}");
                Console.WriteLine($"Reason: {state.EndReason}");
                break;
            }
        }
        
        Console.WriteLine("\n\nFinal state:");
        PrintGameState(state);
    }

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

    static void PrintGameState(GameState state)
    {
        Console.WriteLine($"  Turn: {state.TurnNumber}, Phase: {state.Phase}, Active: Player {state.ActivePlayer}");
        Console.WriteLine($"  Player 0 pins: {string.Join(", ", state.Pins.Where(p => p.OwnerPlayer == 0 && !p.Captured).Select(p => $"{p.PinId}@{p.HoleId}"))}");
        Console.WriteLine($"  Player 1 pins: {string.Join(", ", state.Pins.Where(p => p.OwnerPlayer == 1 && !p.Captured).Select(p => $"{p.PinId}@{p.HoleId}"))}");
        Console.WriteLine($"  Captured: {string.Join(", ", state.Pins.Where(p => p.Captured).Select(p => $"P{p.OwnerPlayer}:{p.PinId}"))}");
        Console.WriteLine($"  Octagons controlled: Light={state.OctagonTop.Count(o => o == Shade.Light)}, Dark={state.OctagonTop.Count(o => o == Shade.Dark)}");
    }
}
