using System;
using System.Collections.Generic;
using System.Linq;

namespace Mosaic
{
    internal enum GameScreen { Menu, Play, Pause, Success, Failed, End }

    internal enum GameMessage
    {
        ChooseCell,
        ChoosePiece,
        HintReady,
        UndoForHint,
        DifferentShapes,
        RepeatedShapes,
        NoAvailableJoins,
        TimeExpired
    }

    public sealed class GameSession : UnityEngine.MonoBehaviour
    {
        private int levelOneTimeLimit, levelTwoTimeLimit;
        private int reward;

        private Puzzle[] puzzles;
        private int index;

        internal GameScreen Screen { get; private set; }
        internal GameMessage Message { get; private set; }
        internal BoardState Board { get; private set; }
        private readonly HashSet<int> solved = new();
        internal event Action ProgressChanged;
        internal int[] SolvedTasks() => solved.ToArray();

        public bool HasProgress => solved.Count > 0;
        public int SelectedSingle { get; private set; } = -1;
        public int HintPiece { get; private set; } = -1;
        public float TimeLeft { get; private set; }
        public int Earned { get; private set; }
        public int TasksPerLevel => PuzzleCatalog.BoardsPerLevel;
        public int LevelNumber => index / TasksPerLevel + 1;
        public int TaskNumber => index % TasksPerLevel + 1;
        public bool IsComplete => solved.Count == puzzles.Length;
        public bool HasNextLevel => LevelStart + TasksPerLevel < puzzles.Length;
        public bool HasUnsolvedInLevel => NextInLevel >= 0;
        public bool CanSkip => NextInLevel >= 0 && NextInLevel != index;

        private int LevelStart => (LevelNumber - 1) * TasksPerLevel;
        private int NextInLevel => FindUnsolved(LevelStart, TasksPerLevel, index);

        internal void Initialize(Puzzle[] puzzles, int[] savedTasks, int levelOneSeconds, int levelTwoSeconds, int points)
        {
            levelOneTimeLimit = levelOneSeconds;
            levelTwoTimeLimit = levelTwoSeconds;
            reward = points;
            this.puzzles = puzzles;
            solved.Clear();
            foreach (int task in savedTasks)
                if (task >= 0 && task < puzzles.Length) solved.Add(task);
        }

        public int Score => solved.Count * reward;

        private void Update() => Tick(UnityEngine.Time.unscaledDeltaTime);

        public void ContinueResult()
        {
            if (Screen == GameScreen.Success) Advance();
            else if (Screen == GameScreen.Failed) Restart();
        }

        internal int TaskCount => puzzles.Length;
        internal bool IsSolved(int task) => solved.Contains(task);

        internal bool IsUnlocked(int task)
        {
            if (task < 0 || task >= puzzles.Length) return false;
            int first = task / TasksPerLevel * TasksPerLevel;
            for (int i = 0; i < first; i++)
                if (!solved.Contains(i)) return false;
            return true;
        }

        public void SelectTask(int task)
        {
            if (Screen == GameScreen.Menu && IsUnlocked(task)) StartBoard(task);
        }

        public void BeginGame()
        {
            if (IsComplete)
            {
                solved.Clear();
                Earned = 0;
                ProgressChanged?.Invoke();
            }
            StartBoard(FindUnsolved(0, puzzles.Length, -1));
        }

        public void Tick(float seconds)
        {
            if (Screen != GameScreen.Play) return;
            TimeLeft = Math.Max(0, TimeLeft - seconds);
            if (TimeLeft <= 0) Finish(false, GameMessage.TimeExpired);
        }

        public void Pause()
        {
            if (Screen == GameScreen.Play) Screen = GameScreen.Pause;
        }

        public void Resume()
        {
            if (Screen == GameScreen.Pause) Screen = GameScreen.Play;
        }

        public void ShowMenu() => Screen = GameScreen.Menu;

        public void Restart()
        {
            if (Screen == GameScreen.Pause || Screen == GameScreen.Failed)
                StartBoard(index);
        }

        public void Advance()
        {
            if (Screen != GameScreen.Success) return;
            int next = NextInLevel;
            if (next < 0 && HasNextLevel) next = LevelStart + TasksPerLevel;
            if (next < 0)
                Screen = GameScreen.End;
            else
                StartBoard(next);
        }

        public void Skip()
        {
            if (Screen == GameScreen.Failed && CanSkip)
                StartBoard(NextInLevel);
        }

        public void TapCell(int x, int y)
        {
            if (Screen != GameScreen.Play) return;
            int item = Board.Puzzle.Board[y * Board.Puzzle.Size + x];
            if (item <= -2 && Board.IsSingleAvailable(-item - 2))
            {
                int single = -item - 2;
                SelectedSingle = SelectedSingle == single ? -1 : single;
                HintPiece = -1;
                Message = SelectedSingle >= 0 ? GameMessage.ChoosePiece : GameMessage.ChooseCell;
            }
            else if (item >= 0 && Board.Join(SelectedSingle, item))
            {
                ResetSelection();
                CheckBoard();
            }
        }

        public void Undo() => ChangeMove(true);
        public void Redo() => ChangeMove(false);

        public void UseHint()
        {
            if (Screen != GameScreen.Play) return;
            if (!Board.TryGetHint(SelectedSingle, out var hint))
            {
                Message = GameMessage.UndoForHint;
                return;
            }

            SelectedSingle = hint.Single;
            HintPiece = hint.Piece;
            Message = GameMessage.HintReady;
        }

        private void ChangeMove(bool undo)
        {
            if (Screen != GameScreen.Play) return;
            if (undo) Board.Undo();
            else Board.Redo();
            ResetSelection();
            CheckBoard();
        }

        private void CheckBoard()
        {
            if (Board.Full)
            {
                bool correct = Board.FindSolution(out _);
                Finish(correct, correct ? GameMessage.DifferentShapes : GameMessage.RepeatedShapes);
            }
            else if (!Board.HasAvailableJoin())
            {
                Finish(false, GameMessage.NoAvailableJoins);
            }
        }

        private void StartBoard(int target)
        {
            index = target;
            Board = new BoardState(puzzles[index]);
            TimeLeft = LevelNumber == 2 ? levelTwoTimeLimit : levelOneTimeLimit;
            ResetSelection();
            Screen = GameScreen.Play;
        }

        private void ResetSelection()
        {
            SelectedSingle = -1;
            HintPiece = -1;
            Message = GameMessage.ChooseCell;
        }

        private void Finish(bool correct, GameMessage message)
        {
            Message = message;
            Screen = correct ? GameScreen.Success : GameScreen.Failed;
            Earned = 0;
            if (!correct || !solved.Add(index)) return;
            Earned = reward;
            ProgressChanged?.Invoke();
        }

        private int FindUnsolved(int start, int count, int after)
        {
            int offset = after < start ? -1 : after - start;
            for (int step = 1; step <= count; step++)
            {
                int candidate = start + (offset + step) % count;
                if (!solved.Contains(candidate)) return candidate;
            }
            return -1;
        }
    }
}
