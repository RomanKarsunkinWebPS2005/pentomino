using System;
using System.Collections.Generic;
using System.Linq;

namespace Mosaic
{
    internal sealed class BoardState
    {
        public readonly Puzzle Puzzle;
        private readonly int[] assignments;
        private readonly string[,] shapes;
        private readonly List<(int single, int piece)> history = new();
        private int cursor;
        public int Version { get; private set; }

        public bool CanUndo => cursor > 0;
        public bool CanRedo => cursor < history.Count;
        public bool Full => cursor == assignments.Length;

        public BoardState(Puzzle puzzle)
        {
            Puzzle = puzzle;
            assignments = Enumerable.Repeat(-1, puzzle.Pieces.Length).ToArray();
            shapes = new string[puzzle.Singles.Length, puzzle.Pieces.Length];
            for (int single = 0; single < puzzle.Singles.Length; single++)
                for (int piece = 0; piece < puzzle.Pieces.Length; piece++)
                    if (puzzle.Touches(single, piece))
                        shapes[single, piece] = puzzle.Shape(single, piece);
        }

        public bool IsSingleAvailable(int single) => Array.IndexOf(assignments, single) < 0;
        public bool IsJoined(int piece) => assignments[piece] >= 0;

        public int[] CreateDisplayCells()
        {
            var cells = (int[])Puzzle.Board.Clone();
            for (int piece = 0; piece < assignments.Length; piece++)
                if (IsJoined(piece))
                    cells[Puzzle.Index(Puzzle.Singles[assignments[piece]])] = piece;
            return cells;
        }

        public bool HasAvailableJoin()
        {
            for (int single = 0; single < Puzzle.Singles.Length; single++)
                for (int piece = 0; piece < Puzzle.Pieces.Length; piece++)
                    if (CanJoin(single, piece))
                        return true;
            return false;
        }

        public bool TryGetHint(int preferredSingle, out (int Single, int Piece) hint)
        {
            hint = default;
            if (!FindSolution(out var solution)) return false;

            int fallbackPiece = -1;
            for (int piece = 0; piece < solution.Length; piece++)
            {
                if (IsJoined(piece)) continue;
                if (fallbackPiece < 0) fallbackPiece = piece;
                if (solution[piece] != preferredSingle) continue;
                hint = (solution[piece], piece);
                return true;
            }

            if (fallbackPiece < 0) return false;
            hint = (solution[fallbackPiece], fallbackPiece);
            return true;
        }

        public bool CanJoin(int single, int piece) => single >= 0 && piece >= 0 &&
            shapes[single, piece] != null && assignments[piece] < 0 && IsSingleAvailable(single);

        public bool Join(int single, int piece)
        {
            if (!CanJoin(single, piece)) return false;
            history.RemoveRange(cursor, history.Count - cursor);
            history.Add((single, piece));
            Redo();
            return true;
        }

        public void Undo()
        {
            if (!CanUndo) return;
            Version++;
            assignments[history[--cursor].piece] = -1;
        }

        public void Redo()
        {
            if (!CanRedo) return;
            Version++;
            var move = history[cursor++];
            assignments[move.piece] = move.single;
        }

        public bool FindSolution(out int[] answer)
        {
            answer = (int[])assignments.Clone();
            var used = new bool[Puzzle.Singles.Length];
            var types = new HashSet<string>();
            for (int piece = 0; piece < answer.Length; piece++)
            {
                int single = answer[piece];
                if (single < 0) continue;
                used[single] = true;
                if (!types.Add(shapes[single, piece])) return false;
            }
            return Search(answer, used, types);
        }

        private bool Search(int[] assignment, bool[] used, HashSet<string> types)
        {
            int best = -1;
            List<int> options = null;
            for (int piece = 0; piece < assignment.Length; piece++)
            {
                if (assignment[piece] >= 0) continue;
                var candidates = new List<int>();
                for (int single = 0; single < Puzzle.Singles.Length; single++)
                {
                    string shape = shapes[single, piece];
                    if (!used[single] && shape != null && !types.Contains(shape))
                        candidates.Add(single);
                }
                if (candidates.Count == 0) return false;
                if (options == null || candidates.Count < options.Count)
                {
                    options = candidates;
                    best = piece;
                }
            }
            if (best == -1) return true;
            foreach (int single in options)
            {
                string shape = shapes[single, best];
                assignment[best] = single;
                types.Add(shape);
                used[single] = true;
                if (Search(assignment, used, types)) return true;
                used[single] = false;
                types.Remove(shape);
                assignment[best] = -1;
            }
            return false;
        }
    }
}
