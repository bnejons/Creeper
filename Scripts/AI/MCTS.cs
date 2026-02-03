using System;
using System.Collections.Generic;
using System.Drawing;
using System.Dynamic;
using System.Linq;
using Creeper.Core;

namespace AI.MCTS {

    /// <summary>
    /// board <value> board </value>
    /// </summary>
    class Node
    {

        //Not actually a string needs to be some sort of state
        public Game? game = null;

        // previous node
        public Node? parent;

        // move applied @parent to get here
        public string? action = null;

        //who made the move
        public int player;

        private List<Node> children = [];

        public void AddChild(Node n)
        {
            children.Add(n);
        }

        public int visits = 0;

        private double wins = 0.0;
        public double Wins
        {
            get { return wins; }
            set
            {
            wins += value;  
            }
        }

        private List<string> untriedActions = [];

        public string? popAction()
        {
            string? action = null;

            if (untriedActions.Count > 0)
            {
                action = untriedActions.ElementAt(untriedActions.Count-1);

                untriedActions.RemoveAt(untriedActions.Count-1);
            }

            return action;
        }
        
    }

    class MCTS
    {

        public Node n;

        public MCTS (Game game) {
            n = new Node();
            
        }

        
        bool IsTerminal()
        {   
            bool isTerminal = false;

            isTerminal = Rules.CheckWin(n.game.State, n.game.BoardDef, n.game.State.ActivePlayer); //somefunction to determine if the game is over or not

            return isTerminal;
        }
        

    }
}