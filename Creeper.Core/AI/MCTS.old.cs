// using System;
// using System.Collections.Generic;
// using System.ComponentModel.DataAnnotations;
// using System.ComponentModel.Design.Serialization;
// using System.Data;
// using System.Drawing;
// using System.Dynamic;
// using System.Globalization;
// using System.Linq;
// using System.Runtime.CompilerServices;
// using Creeper.Core;

// namespace AI.MCTS {

//     public struct Action
//     {
//         public Action(int from, int to, string type)
//         {
//             From = from;
//             To = to;
//             Type = type;
//         }

//         public int From { get; }
//         public int To { get; }

//         public string Type { get; }

//         public override string ToString() => $"({From}, {To})";
//     }

//     /// <summary>
//     /// Hi
//     /// </summary>
    
//     class Node
//     {
//         private static int _id = 0;

//         private static int getId()
//         {
//             return ++_id;
//         }

//         /// <param name="state">The state of the game wihtin the <c>Node</c></param>
//         /// <param name="parent">The parent of the current <c>Node</c></param>
//         /// 
//         public Node(Game state, Node? parent = null, Action? action = null, int? player = null, int depth = 0)
//         {
//             this.id = getId();
//             this.state = state;
//             this.parent = parent;
//             this.depth = depth;
//             this.action = action;
//             this.player = player;
//             this.children = [];
//             this.visits = 0;
//             this.wins = 0.0;
//             this.untriedActions = loadIntoStack(state.GetLegalMoves(state.State.ActivePlayer));

//         }

//         public Node(Node original)
//         {
//             id = getId();
//             state = original.state;
//             parent = original.parent;
//             action = original.action;
//             player = original.player;
//             children = original.children;
//             visits = original.visits;
//             wins = original.wins;
//             untriedActions = original.untriedActions;


//         }

//         public int id = 0;

//         //Not actually a string needs to be some sort of state
//         public Game? state;

//         // previous node
//         public Node? parent;

//         // move applied @parent to get here
//         public Action? action;

//         public int? player;

//         public List<Node> children;
//         public double visits;

//         public int depth = 0;

//         private double wins;
//         public double Wins
//         {
//             get { return wins; }
//             set
//             {
//             wins += value;  
//             }
//         }

//         public Stack<Move> untriedActions;

//         public bool isTerminal()
//         {
//                 return state.State.EndReason is not null || untriedActions.Count == 0;
//         }

//         public bool isFullyExpanded()
//         {
//             return untriedActions.Count == 0;
//         }

//         public Node bestChild(double c = 1.4)
//         {
//             foreach (Node child in children)
//             {
//                 if (child.visits == 0)
//                 {
//                     return child;
//                 }
//             }
//             double bestScore = double.NegativeInfinity;
//             Node? bestChild = null;

//             foreach (Node child in children)
//             {
//                 double exploit = child.wins / child.visits;
//                 double explore = c * Math.Sqrt(Math.Log(visits) / child.visits);

//                 double score = exploit + explore;

//                 if (score > bestScore) {
//                     bestScore = score;      
//                     bestChild = child;
//                 }
//             }

//             return bestChild;
//         }

//         public Node expand()
//         {
//             var popedAction = untriedActions.Pop();
//             int fromHoleId = state.GetPinHole(popedAction.PinId);
//             string moveType = getMoveType(popedAction.Kind);
//             Action newAction = new Action(fromHoleId, popedAction.ToHoleId, moveType);
//             Game newState = new Game(state.State, state.BoardDef); //deep copy constructor

//             newState.Move(newAction.From, newAction.To); //Move Struct for anyone outside of the game only needs the from hole and to hole and pinId is a bit ambigous

//             Node child = new Node(newState, parent: this, action: newAction, player: player, depth: depth +1); //look at newAction struct after it is passed
            
//             children.Add(child);
//             return child;
//         }

//         private string getMoveType(MoveKind kind)
//         {
//             switch(kind)
//             {
//                 case MoveKind.Step:
//                     return "Step";
//                 case MoveKind.DiagJumpOverOctagon:
//                     return "JumpOverOct";
//                 case MoveKind.DiagJumpOverHomeBase:
//                     return "JumpOverHome";
//                 case MoveKind.CaptureJump:
//                     return "Capture";
//             }

//             return "";
//         }


//         public int? rollout(int maxDepth = 49)
//         {
//             Game newState = new Game(this.state.State, this.state.BoardDef); //deep copy function would be nice
//             int player = (int)this.player;

//             int? winner = null;
//             int i = 0;
//             while (newState.State.EndReason is null)
//             //while(true)
//             {
//                 List<Move> actions = newState.GetLegalMoves(player);
//                 //Console.WriteLine($"it {i}: {actions.Count}");
//                 if(actions.Count == 0)
//                 {
//                     return null;
//                 }
//                 Move move = randomMove(actions);
//                 state.Move(state.GetPinHole(move.PinId), move.ToHoleId);
//                 i++;
//                 if (player == 0) player = 1; else player = 0;
//             }
//             return player;
//         }

//         Move randomMove(List<Move> moves)
//         {
//             Random rnd = new Random();
//             int rndpick = rnd.Next(0, moves.Count);

//             return moves[rndpick];
//         }

//         public void backpropagate(int? winner)
//         {
//             visits += 1;

            
//             if (winner == player)
//             {
//                 wins += 1.0;
//             }
//             else if (winner is not null)
//             {
//                 wins += -1.0;
//             }
//             else
//             {
//                 wins += -0.8;
//             }

//             if (parent is not null)
//             {
//                 parent.backpropagate(winner);
//             }
//         }

//         // public int? checkWinState()
//         // {

//         //     if(state.CheckWin())
//         //     {
//         //         (state.State.ActivePlayer)
//         //         return 0;
//         //     } 
//         //     else if (state.CheckWin(1))
//         //     {
//         //         return 1;
//         //     }
//         //     else if (state.State.EndReason == "Draw_NoLegalMoves")
//         //     {
//         //         return -1;
//         //     }

//         //     return null;
//         // }

//         public void info()
//         {
//             Console.WriteLine("Node:\n{");
//             Console.WriteLine($" Id: {id}");
//             Console.WriteLine($" State: {state}");
//             if (parent == null)
//             {
//                 Console.WriteLine($" Parent: none");
//             }
//             else
//             {
//                 Console.WriteLine($" Parent: {parent.id}");
//             }
//             Console.WriteLine($" Action: {action}");
//             Console.WriteLine($" Children: {children.Count}");
//             Console.WriteLine($" Wins: {Wins}");
//             Console.WriteLine($" Visits: {visits}");
//             Console.WriteLine(" UntriedActions:\n {");
//             foreach(Move m in untriedActions)
//             {
//                 Console.WriteLine($"  To: {state.GetPinHole(m.PinId)}, From: {m.ToHoleId}");  
//             }
//         }

//         public Stack<Move> loadIntoStack(List<Move> moves)
//         {
//             var rng = Random.Shared;
//             moves.Shuffle(rng);
//             Stack<Move> sMoves = new Stack<Move>();
//             foreach (Move move in moves)
//             {
//                 if (!sMoves.Contains(move)) {
//                     sMoves.Push(move);
//                 }
//             }
//             return sMoves;
//         }

//     }

//     public static class MCTS
//     {
//         private static Dictionary<int, Node> visitedStates = new();

//         public static Action? mctsSearch(Game rootState, int iterations, int maxDepth)
//         {
//             Node root = new Node(rootState, player: rootState.State.ActivePlayer);

//             for (int i = 0; i < iterations; i++)
//             {
//                 Node node = root;

//                 // Console.WriteLine(
//                 //     $"terminal={node.isTerminal()}, fullyExpanded={node.isFullyExpanded()}, " +
//                 //     $"untried={node.untriedActions.Count}, children={node.Children.Count}"
//                 // );

//                 while (!node.isTerminal() && (node.isFullyExpanded() || (node.depth == maxDepth)))
//                 {
//                     Console.WriteLine("Finding Best Child");
//                     node = node.bestChild(2);
//                 }

//                 if (!node.isTerminal() && !node.isFullyExpanded() && node.depth < maxDepth)
//                 {
//                     node = node.expand();
//                 }

//                 int? winner = node.rollout(49);
//                 node.backpropagate(winner);
//             }

//             Node? best = bestAction(root.children);
//             Console.WriteLine(best.player);
//             Console.WriteLine($"{best.action.Value.From},  {best.action.Value.To} -> {SoftserveCodec.EncodeAction(best.action.Value.From, best.action.Value.To)} Type: {best.action.Value.Type}");
//             return best.action;
//         }

//         private static Node? bestAction(List<Node> children)
//         {
//             double maxv = double.NegativeInfinity;
//             Node? best = null;
//             foreach (Node child in children)
//             {
//                 if (child.visits > maxv) 
//                 {
//                     maxv = child.visits;
//                     best = child;
//                 }
//             }
//             return best;
//         }

//         public static void Test(Game game)
//         {
//             Node n = new Node(game);

//             n.info();

//             Console.WriteLine($"{n.untriedActions.Count}");

//             Node c1 = n.expand();

//             n.info();

//             c1.info();
            
//             Console.WriteLine($"Move 1 -> ({c1.action.Value.From}, {c1.action.Value.To})");

//             n.expand();

//             var c2 = n.children[1];

//             Console.WriteLine($"Move 2 -> ({c2.action.Value.From}, {c2.action.Value.To})");

//             Console.WriteLine($"{n.untriedActions.Count}");

            
//         }
//     }

//     // Link to the Chat used for this function - https://chatgpt.com/s/t_698f4fa5eac88191a9e307a3a440e590 
//     public static class ShuffleExtensions
//     {
//         public static void Shuffle<T>(this IList<T> list, Random rng)
//         {
//             for (int i = list.Count - 1; i > 0; i--)
//             {
//                 int j = rng.Next(i + 1);
//                 (list[i], list[j]) = (list[j], list[i]);
//             }
//         }
//     }
// }