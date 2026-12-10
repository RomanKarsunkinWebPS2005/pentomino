using System;
using System.Linq;
using UnityEngine;
using UnityEngine.Serialization;

namespace Mosaic
{
    [CreateAssetMenu(menuName = "Mosaic/Puzzle Catalog")]
    public sealed class PuzzleCatalog : ScriptableObject
    {
        public const int BoardsPerLevel = 4;
        [FormerlySerializedAs("seconds"), Min(1)] public int levelOneSeconds = 30;
        [Min(1)] public int levelTwoSeconds = 60;
        [Min(1)] public int reward = 10;
        [Tooltip("Одна задача на элемент. Строки разделяются косой чертой. Точка — свободная клетка, # — препятствие.")]
        public string[] layouts = new string[8];

        internal Puzzle[] Create()
        {
            if (layouts.Length == 0 || layouts.Length % BoardsPerLevel != 0)
                throw new InvalidOperationException("Use complete levels of four puzzles.");
            return layouts.Select(layout =>
            {
                var rows = layout.Split('/').Select(row => row.Trim()).ToArray();
                if (rows.Length < 1 || rows.Length > 7)
                    throw new InvalidOperationException("The board supports up to 7x7 cells.");
                return new Puzzle(rows);
            }).ToArray();
        }
    }
}
