using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using UnityEngine;

[assembly: InternalsVisibleTo("Assembly-CSharp-Editor")]

namespace Mosaic
{
    internal sealed class Puzzle
    {
        public readonly int Size;
        public readonly int[] Board;
        public readonly Vector2Int[][] Pieces;
        public readonly Vector2Int[] Singles;

        public Puzzle(string[] rows)
        {
            Size = rows.Length;
            Board = new int[Size * Size];
            var singles = new List<Vector2Int>();
            var pieces = new SortedDictionary<char, List<Vector2Int>>();
            for (int y = 0; y < Size; y++)
            {
                if (rows[y].Length != Size)
                    throw new ArgumentException("Board must be square.");
                for (int x = 0; x < Size; x++)
                {
                    char cell = rows[y][x];
                    var position = new Vector2Int(x, y);
                    if (cell == '#')
                        Board[Index(position)] = -1;
                    else if (cell == '.')
                    {
                        Board[Index(position)] = -2 - singles.Count;
                        singles.Add(position);
                    }
                    else
                    {
                        if (!pieces.TryGetValue(cell, out var cells))
                            pieces.Add(cell, cells = new List<Vector2Int>());
                        cells.Add(position);
                    }
                }
            }

            Pieces = pieces.Values.Select(cells => cells.ToArray()).ToArray();
            Singles = singles.ToArray();
            if (Singles.Length != Pieces.Length || Pieces.Any(piece => piece.Length != 4))
                throw new ArgumentException("Each tetromino needs exactly one loose cell.");
            for (int piece = 0; piece < Pieces.Length; piece++)
                foreach (var cell in Pieces[piece])
                    Board[Index(cell)] = piece;
        }

        public int Index(Vector2Int p) => p.y * Size + p.x;

        public bool Touches(int single, int piece) => Pieces[piece].Any(cell =>
            Mathf.Abs(cell.x - Singles[single].x) + Mathf.Abs(cell.y - Singles[single].y) == 1);

        // Rotations and reflections represent the same free pentomino.
        public string Shape(int single, int piece)
        {
            var cells = Pieces[piece].Append(Singles[single]).ToArray();
            string canonical = null;
            for (int transform = 0; transform < 8; transform++)
            {
                var oriented = new Vector2Int[cells.Length];
                for (int i = 0; i < cells.Length; i++)
                {
                    var p = cells[i];
                    if ((transform & 1) != 0) p = new Vector2Int(p.y, p.x);
                    if ((transform & 2) != 0) p.x = -p.x;
                    if ((transform & 4) != 0) p.y = -p.y;
                    oriented[i] = p;
                }
                int left = oriented.Min(p => p.x);
                int top = oriented.Min(p => p.y);
                string key = string.Concat(oriented.Select(p => (char)('A' + p.x - left + 5 * (p.y - top))).OrderBy(c => c));
                if (canonical == null || string.CompareOrdinal(key, canonical) < 0)
                    canonical = key;
            }
            return canonical;
        }

        public static bool Connected(Vector2Int[] cells)
        {
            var seen = new HashSet<Vector2Int> { cells[0] };
            var queue = new Queue<Vector2Int>(seen);
            while (queue.Count > 0)
            {
                var current = queue.Dequeue();
                foreach (var cell in cells)
                    if (Mathf.Abs(current.x - cell.x) + Mathf.Abs(current.y - cell.y) == 1 && seen.Add(cell))
                        queue.Enqueue(cell);
            }
            return seen.Count == cells.Length;
        }
    }
}
