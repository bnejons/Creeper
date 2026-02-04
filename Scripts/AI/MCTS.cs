using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.Design.Serialization;
using System.Drawing;
using System.Dynamic;
using System.Linq;
using Creeper.Core;
using Godot;

namespace AI.MCTS {

    /// <summary>
    /// board <value> board </value>
    /// </summary>
    class Node
    {

        public Node(Game state, Node? parent = null, Move? action = null, int? player = null)
        {
            this.state = state;
            this.parent = parent;
            this.action = action;
            //this.player = player;
            this.children = [];
            this. visits = 0;
            this.wins = 0.0;
            this.untriedActions = state.GetLegalMoves(state.State.ActivePlayer);

        }

        public Node(Node original)
        {
            state = original.state;
            parent = original.parent;
            action = original.action;
            children = original.children;
            visits = original.visits;
            wins = original.wins;
            untriedActions = original.untriedActions;


        }

        //Not actually a string needs to be some sort of state
        public Game? state;

        // previous node
        public Node? parent;

        // move applied @parent to get here
        public Move? action;

        //who made the move
        public int? player;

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

        private List<Move> untriedActions;

        public Move? popAction()
        {
            Move? action = null;

            if (untriedActions.Count > 0)
            {
                action = untriedActions.ElementAt(untriedActions.Count-1);

                untriedActions.RemoveAt(untriedActions.Count-1);
            }

            return action;
        }

        internal bool isTerminal()
        {
            return state.CheckWin(state.State.ActivePlayer) || state.GetLegalMoves(state.State.ActivePlayer).Count == 0;
        }

        internal bool isFullyExpanded()
        {
            return untriedActions.Count == 0;
        }

        internal Node bestChild(double c = 1.4)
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

        internal Node expand()
        {
            action = popAction();
            Game newState = new Game(state.State, state.BoardDef);

            int playerToMove = state.State.ActivePlayer; 

            newState.Move(action.Value.PinId, action.Value.ToHoleId);

            Node child = new Node(newState, parent: this, action: action, player: playerToMove);
            AddChild(child);
            return child;
        }

        internal int? rollout()
        {
            Game state = new Game(this.state.State, this.state.BoardDef);
            int player = state.State.ActivePlayer;

            while (true)
            {
                int? winner = checkWinState();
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
                state.Move(move.PinId, move.ToHoleId);
            }
        }

        Move randomMove(List<Move> moves)
        {
            Random rnd = new Random();
            int rndpick = rnd.Next(0, moves.Count);

            return moves[rndpick];
        }

        internal void backpropagate(int? winner)
        {
            visits += 1;

            if (player is not null)
            {
                if (winner is not null)
                {
                    wins += 0.5;
                }
                else if (winner == player)
                {
                    wins += 1.0;
                }
            }

            if (parent is not null)
            {
                backpropagate(winner);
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
    }

    class MCTS
    {
        public Move? mctsSearch(Game rootState, int iterations = 500)
        {
            Node root = new Node(rootState, player: null);

            for (int i = 1; i < iterations; i++)
            {
                Node node = root;

                while (!node.isTerminal() && node.isFullyExpanded())
                {
                    node = node.bestChild();
                }

                if (!node.isTerminal() && !node.isFullyExpanded())
                {
                    node = node.expand();
                }

                int? winner = node.rollout();
                node.backpropagate(winner);
            }

            Node best = bestAction(root.Children);
            return best.action;
        }

        private Node bestAction(List<Node> children)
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
    }
}