using System;
using System.Linq;

namespace Mosaic
{
    internal static class PuzzleCatalog
    {
        public const int BoardsPerLevel = 4;

        public static Puzzle[] Create()
        {
            var large = new Puzzle(new[] { "A.B.CCC", "AABBB.C", ".A.#DDD", "EE###D.", "E.HHFFF", "EGGHFII", "GG.H.II" });
            return new[]
            {
                new Puzzle(new[] { "GPPPR", "GGP.R", ".G.RR", "Y.BB.", "YYYBB" }),
                new Puzzle(new[] { ".AAAA", "YY.G.", "Y.GGP", "YTG.P", "TTTPP" }),
                new Puzzle(new[] { "TT.PP", "LTPP.", "LT..U", "LXXXU", "L.XUU" }),
                new Puzzle(new[] { "LLL.F", "L.FFF", "XXX.P", ".XUPP", "UUU.P" }),
                large,
                CreateVariant(large, 0),
                CreateVariant(large, 1),
                CreateVariant(large, 2)
            };
        }

        private static Puzzle CreateVariant(Puzzle source, int offset)
        {
            var solved = new BoardState(source);
            if (!solved.FindSolution(out var solution))
                throw new InvalidOperationException("The source board has no solution.");

            int size = source.Size;
            var rows = new char[size][];
            for (int y = 0; y < size; y++)
                rows[y] = Enumerable.Repeat('#', size).ToArray();
            for (int piece = 0; piece < source.Pieces.Length; piece++)
            {
                var cells = source.Pieces[piece].Append(source.Singles[solution[piece]]).ToArray();
                var removable = cells.Where(cell => Puzzle.Connected(cells.Where(other => other != cell).ToArray())).ToArray();
                var loose = removable[(piece + offset) % removable.Length];
                foreach (var cell in cells)
                    rows[cell.x][size - 1 - cell.y] = cell == loose ? '.' : (char)('A' + piece);
            }
            return new Puzzle(rows.Select(row => new string(row)).ToArray());
        }
    }
}
