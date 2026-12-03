using System;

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

    internal sealed class GameSession
    {
        private const float TimeLimit = 30f;
        private const int Reward = 10;

        private readonly Puzzle[] puzzles;
        private int index;

        public GameScreen Screen { get; private set; }
        public GameMessage Message { get; private set; }
        public BoardState Board { get; private set; }
        public int SolvedMask { get; private set; }
        public int SelectedSingle { get; private set; } = -1;
        public int HintPiece { get; private set; } = -1;
        public float TimeLeft { get; private set; }
        public int Earned { get; private set; }
        public int TasksPerLevel => PuzzleCatalog.BoardsPerLevel;
        public int LevelNumber => index / TasksPerLevel + 1;
        public int TaskNumber => index % TasksPerLevel + 1;
        public bool IsComplete => SolvedMask == AllSolvedMask;
        public bool HasNextLevel => LevelStart + TasksPerLevel < puzzles.Length;
        public bool HasUnsolvedInLevel => NextInLevel >= 0;
        public bool CanSkip => NextInLevel >= 0 && NextInLevel != index;

        private int AllSolvedMask => (1 << puzzles.Length) - 1;
        private int LevelStart => (LevelNumber - 1) * TasksPerLevel;
        private int NextInLevel => FindUnsolved(LevelStart, TasksPerLevel, index);

        public GameSession(Puzzle[] puzzles, int solvedMask)
        {
            this.puzzles = puzzles;
            SolvedMask = solvedMask & AllSolvedMask;
        }

        public int Score
        {
            get
            {
                int total = 0;
                for (int puzzle = 0; puzzle < puzzles.Length; puzzle++)
                    if ((SolvedMask & (1 << puzzle)) != 0) total += Reward;
                return total;
            }
        }

        public void Start()
        {
            if (IsComplete) SolvedMask = 0;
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
            TimeLeft = TimeLimit;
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
            if (!correct || (SolvedMask & (1 << index)) != 0) return;
            SolvedMask |= 1 << index;
            Earned = Reward;
        }

        private int FindUnsolved(int start, int count, int after)
        {
            int offset = after < start ? -1 : after - start;
            for (int step = 1; step <= count; step++)
            {
                int candidate = start + (offset + step) % count;
                if ((SolvedMask & (1 << candidate)) == 0) return candidate;
            }
            return -1;
        }
    }
}
