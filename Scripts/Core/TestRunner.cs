using System;
using System.Linq;
using System.Runtime.InteropServices.Marshalling;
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
        if (command == "play")
        {
            TestPlayMoves(args.Skip(1).ToArray());
        }
        else
        {
            Console.WriteLine($"Unknown command: {command}");
            ShowUsage();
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
        Game game = new Game();
        var board = game.BoardDef;
        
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
        
        Game game = new Game();
        game.Move(3, 10); // Example move to change state
        
    }

    static void TestPlayMoves(string[] moveSpecs)
    {
        Console.WriteLine("--- Testing Move Execution ---");
        
        Game game = new Game();
        PrintGameState(game.State);

        while (true)
        {
            Console.WriteLine("\nPossible moves:");
            var moves = Rules.GetLegalMoves(game.State, game.BoardDef, game.State.ActivePlayer);
            for (int i = 0; i < moves.Count; i++)
            {
                var m = moves[i];
                Console.WriteLine($"{i + 1}  Pin {m.PinId} to Hole {m.ToHoleId} ({m.Kind})");
            }

            Console.Write($"\nSelect a move (1-{moves.Count}): ");
            if (int.TryParse(Console.ReadLine(), out int moveIndex) && moveIndex >= 1 && moveIndex <= moves.Count)
            {
                if (moveIndex == 0) break;
                Move move = moves[moveIndex - 1];
                int fromHole = game.GetFromHole(move.PinId);
                game.Move(fromHole, move.ToHoleId);
                PrintGameState(game.State);
            }
            else
            {
                Console.WriteLine("Invalid selection");
            }
        }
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
