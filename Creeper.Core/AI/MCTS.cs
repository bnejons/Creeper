using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.Design.Serialization;
using System.Data;
using System.Drawing;
using System.Dynamic;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using Creeper.Core;

namespace AI.MCTS {

    /// <summary>
    /// Hi
    /// </summary>
    
    class Node
    {
        private static int _id = 0;

        private static int getId()
        {
            return ++_id;
        }

        /// <param name="state">The state of the game wihtin the <c>Node</c></param>
        /// <param name="parent">The parent of the current <c>Node</c></param>
        /// 
        public Node(Game state, Node? parent = null, (int, int)? action = null)
        {
            this.id = getId();
            this.state = state;
            this.parent = parent;
            this.action = action;
            this.children = [];
            this.visits = 0;
            this.wins = 0.0;
            this.untriedActions = loadIntoStack(state.GetLegalMoves(state.State.ActivePlayer));

        }

        public Node(Node original)
        {
            id = getId();
            state = original.state;
            parent = original.parent;
            action = original.action;
            children = original.children;
            visits = original.visits;
            wins = original.wins;
            untriedActions = original.untriedActions;


        }

        public int id = 0;

        //Not actually a string needs to be some sort of state
        public Game? state;

        // previous node
        public Node? parent;

        // move applied @parent to get here
        public (int, int)? action;

        private List<Node> children;

        public List<Node> Children
        {
            get {return children;}
            private set {}
        }
        public void AddChild(Node n)
        {
            children.Add(n);
        }

        public int visits;

        private double wins;
        public double Wins
        {
            get { return wins; }
            set
            {
            wins += value;  
            }
        }

        public Stack<Move> untriedActions;

        public bool isTerminal()
        {
                return state.CheckWin(state.State.ActivePlayer) || state.GetLegalMoves(state.State.ActivePlayer).Count == 0;
        }

        public bool isFullyExpanded()
        {
            return untriedActions.Count == 0;
        }

        public Node bestChild(double c = 1.4)
        {
            foreach (Node child in Children)
            {
                if (child.visits == 0)
                {
                    return child;
                }
            }
            double bestScore = double.NegativeInfinity;
            Node? bestChild = null;

            foreach (Node child in Children)
            {
                double exploit = child.wins / child.visits;
                double explore = c * Math.Sqrt(Math.Log(visits) / child.visits);

                double score = exploit + explore;

                if (score > bestScore) {
                    bestScore = score;      
                    bestChild = child;
                }
            }

            return bestChild;
        }

        public Node expand()
        {
            var popedAction = untriedActions.Pop();
            int fromHoleId = state.GetPinHole(popedAction.PinId);
            var newAction = (fromHoleId, popedAction.ToHoleId);
            //Console.WriteLine($"  From: {newAction.fromHoleId}, To: {newAction.ToHoleId}");
            Game newState = new Game(state.State, state.BoardDef); //deep copy constructor
            //Console.WriteLine("After Pop");
            //info();

            newState.Move(newAction.fromHoleId, newAction.ToHoleId); //Move Struct for anyone outside of the game only needs the from hole and to hole and pinId is a bit ambigous

            //Console.WriteLine(newAction);
            Node child = new Node(newState, parent: this, action: newAction); //look at newAction struct after it is passed
            if (child.state == null)
            {
                //Console.WriteLine("Child State null");
            }
            //Console.WriteLine(child.action);
            //Console.WriteLine($"  From: {child.action.Value.Item1}, To: {child.action.Value.Item2}");
            //Console.WriteLine($"Adding Node {child.id} to Node {this.id}");
            AddChild(child);
            return child;
        }

        public int? rollout(int maxDepth = 49)
        {
            Game state = new Game(this.state.State, this.state.BoardDef); //deep copy function would be nice
            int player = state.State.ActivePlayer;
            
            int? winner = null;
            int i = 0;
            //while (i < maxDepth)
            while(true)
            {
                winner = checkWinState();
                if (winner is not null)
                {
                    return winner;
                }
                List<Move> actions = state.GetLegalMoves(state.State.ActivePlayer);
                if(actions.Count == 0)
                {
                    return null;
                }
                Move move = randomMove(actions);
                state.Move(state.GetPinHole(move.PinId), move.ToHoleId);
                i++;
            }
            return winner;
        }

        Move randomMove(List<Move> moves)
        {
            Random rnd = new Random();
            int rndpick = rnd.Next(0, moves.Count);

            return moves[rndpick];
        }

        public void backpropagate(int? winner)
        {
            visits += 1;

            if (winner is not null)
            {
                wins += 0.5;
            }
            else if (winner == state.State.ActivePlayer)
            {
                wins += 1.0;
            }

            if (parent is not null)
            {
                parent.backpropagate(winner);
            }
        }

        public int? checkWinState()
        {
            int? winner = null;

            if(state.CheckWin(state.State.ActivePlayer))
            {
                return state.State.ActivePlayer;
            }

            return winner;
        }

        public void info()
        {
            Console.WriteLine("Node:\n{");
            Console.WriteLine($" Id: {id}");
            Console.WriteLine($" State: {state}");
            if (parent == null)
            {
                Console.WriteLine($" Parent: none");
            }
            else
            {
                Console.WriteLine($" Parent: {parent.id}");
            }
            Console.WriteLine($" Action: {action}");
            Console.WriteLine($" Children: {Children.Count}");
            Console.WriteLine($" Wins: {Wins}");
            Console.WriteLine($" Visits: {visits}");
            Console.WriteLine(" UntriedActions:\n {");
            foreach(Move m in untriedActions)
            {
                Console.WriteLine($"  To: {state.GetPinHole(m.PinId)}, From: {m.ToHoleId}");  
            }
        }

        public Stack<Move> loadIntoStack(List<Move> moves)
        {
            Stack<Move> sMoves = new Stack<Move>();
            foreach (Move move in moves)
            {
                if (!sMoves.Contains(move)) {
                    sMoves.Push(move);
                }
            }
            return sMoves;
        }
    }

    public static class MCTS
    {
        private static Dictionary<int, Node> visitedStates = new();

        public static (int, int)? mctsSearch(Game rootState, int iterations = 200)
        {
            Node root = new Node(rootState);

            for (int i = 0; i < iterations; i++)
            {
                Node node = root;

                //node.info();

                while (!node.isTerminal() && node.isFullyExpanded())
                {
                    Console.WriteLine("Finding Best Child");
                    node = node.bestChild();
                }

                if (!node.isTerminal() && !node.isFullyExpanded())
                {
                    Console.WriteLine("Expanding Node");
                    node = node.expand();
                }

                int? winner = node.rollout(2*49);
                node.backpropagate(winner);
                //visitedStates[node.id] = node;
                //Console.WriteLine($"Iteration {i} completed - winner {winner}"); 
            }

            //Console.WriteLine(root.Children.Count);
            // foreach (Node child in root.Children)
            // {
            //     Console.WriteLine(child.Wins);
            // }

            Node? best = bestAction(root.Children);
            //Console.WriteLine(best.untriedActions.Count);
            Console.WriteLine($"{best.action.Value.Item1},  {best.action.Value.Item2} -> {SoftserveCodec.EncodeAction(best.action.Value.Item1, best.action.Value.Item2)}");
            return best.action;
        }

        private static Node? bestAction(List<Node> children)
        {
            double maxv = double.NegativeInfinity;
            Node? best = null;
            foreach (Node child in children)
            {
                if (child.visits > maxv) 
                {
                    maxv = child.visits;
                    best = child;
                }
            }
            return best;
        }

        public static void Test(Game game)
        {
            Node n = new Node(game);

            n.info();

            Console.WriteLine($"{n.untriedActions.Count}");

            Node c1 = n.expand();

            n.info();

            c1.info();
            
            Console.WriteLine($"Move 1 -> ({c1.action.Value.Item1}, {c1.action.Value.Item2})");

            n.expand();

            var c2 = n.Children[1];

            Console.WriteLine($"Move 2 -> ({c2.action.Value.Item1}, {c2.action.Value.Item2})");

            Console.WriteLine($"{n.untriedActions.Count}");

            
        }
    }
}