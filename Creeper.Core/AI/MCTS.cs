using System.Runtime.ConstrainedExecution;
using System.Xml.Serialization;
using Creeper.Core;

namespace AI.MCTS {

    public enum Difficulty
    {
        Easy,
        Medium,
        Hard
    }

    public struct Action
    {
        public Action(int from, int to, string type)
        {
            From = from;
            To = to;
            Type = type;
        }

        public int From { get; }
        public int To { get; }

        public string Type { get; }

        public override string ToString() => $"({From}, {To})";
    }

    /// <summary>
    /// Hi
    /// 
    /// <param name="state">The state of the game wihtin the <c>Node</c></param>
    /// </summary>
    
    class Node
    {

        /// <param name="parent">The parent of the current <c>Node</c></param>
        /// 
        public Node(GameState state, BoardDefinition board, Node? parent = null, Action? action = null, int? player = null, int depth = 0)
        {
            this.state = state;
            this.board = board;
            this.parent = parent;
            this.action = action;
            this.children = [];
            this.visits = 0;
            this.wins = 0.0;
            this.untriedActions = loadIntoStack(Game.GetLegalMoves(state, board, state.ActivePlayer));

        }

        //The state of the game
        public GameState state;

        public BoardDefinition board;

        // previous node
        public Node? parent;

        // move applied @parent to get here
        public Action? action;

        public List<Node> children;
        public double visits;

        public double wins;

        public Stack<Move> untriedActions;

        public bool isTerminal()
        {
            if (state.EndReason is not null) return true;
            return Game.GetLegalMoves(state, board, state.ActivePlayer).Count == 0;
        }

        public Node bestChild(double c = 1.4) // Leaving untouched for now but need to come back and review
        {
            double logParent = Math.Log(Math.Max(1.0, visits));

            Node? bestChild = null;
            double bestScore = double.NegativeInfinity;

            foreach (Node child in children)
            {
                double v = Math.Max(1.0, child.visits);
                double exploit = child.wins / v;
                double explore = c * Math.Sqrt(logParent / v);
                double score = exploit + explore;

                if (score > bestScore) {
                    bestScore = score;      
                    bestChild = child;
                }
            }

            return bestChild ?? (children.Count > 0 ? children[0] : this);
        }

        public Node expand() // Leaving untouched for now 
        {
            var popedAction = untriedActions.Pop();
            int fromHoleId = Game.GetPinHole(state, popedAction.PinId);
            string moveType = getMoveType(popedAction.Kind);
            Action newAction = new Action(fromHoleId, popedAction.ToHoleId, moveType);
            
            GameState newState = Game.CloneState(state); //deep copy constructor

            Game.ApplyAIMove(newState, board, popedAction); //Move Struct for anyone outside of the game only needs the from hole and to hole and pinId is a bit ambigous

            Node child = new Node(newState, board, parent: this, action: newAction, player: state.ActivePlayer); //look at newAction struct after it is passed
            
            children.Add(child);
            return child;
        }

        private string getMoveType(MoveKind kind)
        {
            switch(kind)
            {
                case MoveKind.Step:
                    return "Step";
                case MoveKind.DiagJumpOverOctagon:
                    return "JumpOverOct";
                case MoveKind.DiagJumpOverHomeBase:
                    return "JumpOverHome";
                case MoveKind.CaptureJump:
                    return "Capture";
            }

            return "";
        }

        static int CountLivePins(GameState s, int player)
        {
            int count = 0;
            foreach (var pin in s.Pins)
            {
                if (pin.OwnerPlayer == player && !pin.Captured)
                    count++;
            }
            return count;
        }

        static int CountOwnedOctagons(GameState s, int player)
        {
            Shade shade = s.PlayerShade[player];
            int count = 0;

            foreach (var oct in s.OctagonTop)
            {
                if (oct == shade) count++;
            }

            return count;
        }
        
        public double rollout(int rootPlayer, int maxDepth, Difficulty difficulty) // Need to rewrite this
        {
            var seen = new HashSet<ulong>();

            var s = Game.CloneState(this.state); //deep copy function would be nice
            var b = this.board;

            int depth = 0;
            while (s.EndReason is null && depth < maxDepth)
            //while(true)
            {
                //var copied = Game.shallowCloneState(newState.State);
                
                ulong h = Game.ComputeHash(s);
                if  (!seen.Add(h))
                {
                   return -0.8;
                }

                List<Move> actions = Game.GetLegalMoves(s, b, s.ActivePlayer);
                
                if (actions.Count == 0)
                {
                    s.Phase = Phase.GameOver;
                    s.WinnerPlayer = null;
                    s.EndReason = "Draw_NoLegalMoves";
                    break;
                }

                int current = s.ActivePlayer;
                Move move;
                if (difficulty == Difficulty.Easy)
                    move = randomMove(actions);
                else if (difficulty == Difficulty.Medium)
                {
                    move = playoutMoveFast(actions);
                }
                else if (difficulty == Difficulty.Hard) 
                    move = playoutMoveSmart(s, b, actions, current);
                else 
                    move = randomMove(actions);

                Game.ApplyAIMove(s, b, move);
                
                depth++;
            }

            if (s.EndReason is null)
            {
                int me = rootPlayer;
                int opp = 1 - rootPlayer;

                int myDist = ShortestConnectionCost(s, b, me);
                int oppDist = ShortestConnectionCost(s, b, opp);

                // Convert to bounded score (bigger is better)
                double myScore = 1.0 / (1.0 + myDist);
                double oppScore = 1.0 / (1.0 + oppDist);

                if (difficulty == Difficulty.Hard)
                {

                    int myPins = CountLivePins(s, me);
                    int oppPins = CountLivePins(s, opp);

                    int myOcts = CountOwnedOctagons(s, me);
                    int oppOcts = CountOwnedOctagons(s, opp);

                    double pathScore = (1.0 / (1.0 + myDist)) - (1.0 / (1.0 + oppDist));
                    double pinScore = 0.12 * (myPins - oppPins);
                    double octScore = 0.05 * (myOcts - oppOcts);

                    return pathScore + pinScore + octScore;
                }

                return myScore - oppScore;
            }

            return getTerminalScore(s, rootPlayer);
        }

        public double getTerminalScore(GameState s, int rootPlayer)
        {
            double winner = 
                s.WinnerPlayer == rootPlayer ? 1.0:
                s.WinnerPlayer == (1 - rootPlayer) ? -1.0:
                0.0;

            return s.EndReason switch 
            {
                "WinConditionMet" => winner,
                "Draw_ThreefoldRepetition" => -0.8,
                "Draw_NoLegalMoves" => -0.4,
                _ => -0.1
            };
            
        }

        static int ShortestConnectionCost(GameState sim, BoardDefinition b, int player)
        {
            var shade = sim.PlayerShade[player];

            int homeA = b.PlayerHomeBases[player][0];
            int homeB = b.PlayerHomeBases[player][1];

            var startOcts = b.HomeBaseTouchesOctagons[homeA];
            var goalOcts  = b.HomeBaseTouchesOctagons[homeB];

            int n = b.OctagonCount;
            const int INF = 1_000_000;

            var dist = new int[n];
            Array.Fill(dist, INF);

            // fast goal check
            var isGoal = new bool[n];
            foreach (var go in goalOcts) isGoal[go] = true;

            int OctCost(int octId)
            {
                var top = sim.OctagonTop[octId];
                if (top == shade) return 0;
                if (top is null) return 1;
                return 8; // enemy-controlled
            }

            // Dijkstra: (node, priority=distance)
            var pq = new PriorityQueue<int, int>();

            // multi-source starts
            foreach (var s in startOcts)
            {
                int d0 = OctCost(s);          // include cost of occupying/using the start oct
                if (d0 < dist[s])
                {
                    dist[s] = d0;
                    pq.Enqueue(s, d0);
                }
            }

            while (pq.TryDequeue(out int v, out int dv))
            {
                if (dv != dist[v]) continue;  // stale entry

                if (isGoal[v]) return dv;

                foreach (int nb in b.OctAdj[v])
                {
                    int w = OctCost(nb);
                    int nd = dv + w;

                    if (nd < dist[nb])
                    {
                        dist[nb] = nd;
                        pq.Enqueue(nb, nd);
                    }
                }
            }

            return INF;
        }

        Move playoutMoveFast(List<Move> moves)
        {
            // mostly random but slightly biased toward good move types

            Move best = moves[0];
            double bestScore = double.NegativeInfinity;

            int samples = Math.Min(6, moves.Count);

            for (int i = 0; i < samples; i++)
            {
                var m = moves[Random.Shared.Next(moves.Count)];

                double score = 0;

                // prefer moves that build paths
                if (m.Kind == MoveKind.DiagJumpOverOctagon ||
                    m.Kind == MoveKind.DiagJumpOverHomeBase)
                    score += 1.0;

                // small capture bonus
                if (m.Kind == MoveKind.CaptureJump)
                    score += 0.2;

                // small randomness to avoid deterministic behavior
                score += Random.Shared.NextDouble() * 0.05;

                if (score > bestScore)
                {
                    bestScore = score;
                    best = m;
                }
            }

            return best;
        }

        static bool IsHoleThreatened(GameState s, BoardDefinition b, int holeId, int defenderPlayer)
        {
            int attacker = 1 - defenderPlayer;
            var enemyMoves = Game.GetLegalMoves(s, b, attacker);

            foreach (var m in enemyMoves)
            {
                if (m.Kind == MoveKind.CaptureJump && m.OverHoleId == holeId)
                    return true;
            }

            return false;
        }

        //Hard Move Playout
        Move playoutMoveSmart(GameState sim, BoardDefinition b, List<Move> moves, int rootPlayer)
        {
            // keep some randomness
            if (Random.Shared.NextDouble() < 0.05) // was 0.15
                return moves[Random.Shared.Next(moves.Count)];

            int opp = 1 - rootPlayer;

            // baseline from CURRENT state (not after move)
            int baseMy  = ShortestConnectionCost(sim, b, rootPlayer);
            int baseOpp = ShortestConnectionCost(sim, b, opp);

            double bestScore = double.NegativeInfinity;
            Move best = moves[0];

            // evaluate more than 8 if you can afford it
            int samples = Math.Min(16, moves.Count);

            for (int i = 0; i < samples; i++)
            {
                var m = moves[Random.Shared.Next(moves.Count)];

                var t = Game.CloneState(sim);

                Game.ApplyAIMove(t, b, m);
                //t.Move(t.GetPinHole(m.PinId), m.ToHoleId);

                bool threatened = IsHoleThreatened(t, b, m.ToHoleId, rootPlayer);
                double dangerPenalty = threatened ? -0.8 : 0.0;

                int my  = ShortestConnectionCost(t, b, rootPlayer);
                int op  = ShortestConnectionCost(t, b, opp);

                // improvement is good (lower distance)
                int myDelta  = baseMy - my;    // positive is good
                int oppDelta = op - baseOpp;   // positive is good (they got worse)

                int baseMyPins = CountLivePins(sim, rootPlayer);
                int baseOppPins = CountLivePins(sim, opp);

                int newMyPins = CountLivePins(t, rootPlayer);
                int newOppPins = CountLivePins(t, opp);

                int myPinDelta = newMyPins - baseMyPins;     // negative is bad
                int oppPinDelta = baseOppPins - newOppPins;  // positive is good

                double kindBonus =
                    (m.Kind == MoveKind.DiagJumpOverOctagon || m.Kind == MoveKind.DiagJumpOverHomeBase) ? 0.45 :
                    (m.Kind == MoveKind.CaptureJump) ? 0.10 :
                    0.0;

                double score =
                    (2.5 * myDelta) +
                    (1.2 * oppDelta) +
                    (0.8 * oppPinDelta) +
                    (1.2 * myPinDelta) +
                    kindBonus +
                    dangerPenalty;

                if (score > bestScore)
                {
                    bestScore = score;
                    best = m;
                }
            }

            return best;
        }

        //Easy Move Playout
        Move randomMove(List<Move> moves)
        {
            return moves[Random.Shared.Next(moves.Count)];
        }

        public void backpropagate(double result) //Rewrite
        {
            visits++;
            wins += result;

            if(parent != null) 
            {
                parent.backpropagate(result);
            }
        }

        //Loads the Moves into from a list into a stack after shuffling them so they can be poped one by one.
        public Stack<Move> loadIntoStack(List<Move> moves)
        {
            var rng = Random.Shared;
            moves.Shuffle(rng);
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
        public static int GetTimeDifficulty(Difficulty d)
        {
            return d switch
            {
                Difficulty.Easy => 250,
                Difficulty.Medium => 1200,
                Difficulty.Hard => 3800,
                _ => 3800
            };
        }

        public static int GetRolloutDepth(Difficulty d)
        {
            return d switch
            {
                Difficulty.Easy => 40,
                Difficulty.Medium => 70,
                Difficulty.Hard => 120,
                _ => 80
            };
        }

        static Node TreePolicy(Node node, Difficulty difficulty)
        {
            while (!node.isTerminal())
            {
                if(node.untriedActions.Count > 0)
                {
                    //Console.WriteLine("expand");
                    return node.expand();
                }
                
                //Console.WriteLine("entered bestChild");
                if (difficulty == Difficulty.Hard)
                {
                    node = node.bestChild(1.2);
                }
                else {
                    node = node.bestChild();
                }
            }
            return node;
        }

        public static Action? mctsSearch(GameState rootState, BoardDefinition board, Difficulty difficulty, CancellationToken? token = null)
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();

            Node root = new Node(rootState, board, player: rootState.ActivePlayer);

            while (sw.ElapsedMilliseconds < GetTimeDifficulty(difficulty))
            {
                token?.ThrowIfCancellationRequested();
                Node node = TreePolicy(root, difficulty);

                int rootPlayer = rootState.ActivePlayer;

                double r = node.rollout(rootPlayer, GetRolloutDepth(difficulty), difficulty);
                node.backpropagate(r);
            }
            
            Node? best;
            if (difficulty == Difficulty.Easy)
            {
                var bestIEnum = root.children.OrderByDescending(c => c.visits);
                var bestList = bestIEnum.ToList();
                var bl = bestList.Slice(0, bestList.Count / 2);
                Random.Shared.Shuffle(bl.ToArray());
                bestList = bl.ToList();
                best = bestList.FirstOrDefault();
            }
            else if (difficulty == Difficulty.Hard)
            {
                best = root.children
                    .OrderByDescending(c => c.wins / Math.Max(1.0, c.visits))
                    .ThenByDescending(c => c.visits)
                    .FirstOrDefault();
            }
            else
            {
                best = root.children.OrderByDescending(c => c.visits).FirstOrDefault();
            }
            //Console.WriteLine($"{best.action.Value.From},  {best.action.Value.To} -> {SoftserveCodec.EncodeAction(best.action.Value.From, best.action.Value.To)} Type: {best.action.Value.Type}");
            return best == null ? null : best.action;
        }


    }

    // Link to the Chat used for this function - https://chatgpt.com/s/t_698f4fa5eac88191a9e307a3a440e590 
    public static class ShuffleExtensions
    {
        public static void Shuffle<T>(this IList<T> list, Random rng)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }

}