using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;

using UnityEngine;

namespace Mosaic
{
    internal static class MosaicProject
    {
        private const string ScenePath = "Assets/Scenes/Mosaic.unity";

        public static void Configure()
        {
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            PlayerSettings.productName = "Пентамино - Lab 8";
            PlayerSettings.companyName = "Pentomino";
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, "com.pentomino.mosaic.lab8");
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.defaultScreenWidth = 480;
            PlayerSettings.defaultScreenHeight = 820;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel36;
            PlayerSettings.Android.applicationEntry = AndroidApplicationEntry.Activity;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android,
                new[] { UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3 });
            PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, Array.Empty<Texture2D>(), IconKind.Any);
            AssetDatabase.SaveAssets();
            Verify();
        }

        public static void Verify()
        {
            Puzzle[] puzzles = AssetDatabase.LoadAssetAtPath<PuzzleCatalog>("Assets/Campaign.asset").Create();
            if (puzzles.Length != 8) throw new Exception("Expected eight puzzles.");
            for (int i = 0; i < puzzles.Length; i++)
            {
                var puzzle = puzzles[i];
                int expectedSize = i < 4 ? 5 : 7;
                int expectedBlocks = i < 4 ? 0 : 4;
                if (puzzle.Size != expectedSize || puzzle.Board.Count(cell => cell == -1) != expectedBlocks)
                    throw new Exception($"Wrong difficulty layout on board {i + 1}.");
                if (puzzle.Pieces.Any(piece => !Puzzle.Connected(piece)))
                    throw new Exception($"Disconnected starting piece on board {i + 1}.");
                var board = new BoardState(puzzle);
                if (!board.FindSolution(out var solution))
                    throw new Exception($"Board {i + 1} has no solution.");
                for (int piece = 0; piece < solution.Length; piece++)
                    if (!board.Join(solution[piece], piece))
                        throw new Exception($"Board {i + 1} rejected a solution move.");
                board.Undo();
                if (board.Full || !board.CanRedo)
                    throw new Exception("Undo failed.");
                board.Redo();
                if (!board.Full || !board.FindSolution(out _))
                    throw new Exception("Redo failed.");
                string[] rows = Enumerable.Range(0, puzzle.Size).Select(row =>
                    new string(puzzle.Board.Skip(row * puzzle.Size).Take(puzzle.Size)
                        .Select(cell => cell == -1 ? '#' : cell < -1 ? '.' : (char)('A' + cell)).ToArray())).ToArray();
                Debug.Log($"Verified board {i + 1} ({solution.Length} pieces): {string.Join(" / ", rows)}");
            }
            var host = new GameObject("Session verification") { hideFlags = HideFlags.HideAndDontSave };
            try { VerifySession(puzzles, host); }
            finally { UnityEngine.Object.DestroyImmediate(host); }
        }

        private static void VerifySession(Puzzle[] puzzles, GameObject host)
        {
            var session = host.AddComponent<GameSession>();
            session.Initialize(puzzles, Array.Empty<int>(), 30, 60, 10);
            session.BeginGame();
            session.Pause();
            session.Tick(30);
            if (session.TimeLeft != 30 || session.Screen != GameScreen.Pause)
                throw new Exception("The timer ran during a pause.");

            session.Resume();
            session.Tick(30);
            if (session.Screen != GameScreen.Failed || session.Message != GameMessage.TimeExpired)
                throw new Exception("The timer did not end the task.");
            session.Restart();
            if (session.Screen != GameScreen.Play || session.TimeLeft != 30)
                throw new Exception("Restart did not reset the task.");
            session.Tick(30);
            session.Skip();
            if (session.TaskNumber != 2 || session.Screen != GameScreen.Play)
                throw new Exception("Skipping did not advance to the next task.");

            for (int solved = 0; solved < puzzles.Length; solved++)
            {
                BoardState board = session.Board;
                for (int move = 0; move < board.Puzzle.Pieces.Length; move++)
                {
                    session.UseHint();
                    if (session.HintPiece < 0 || !board.CanJoin(session.SelectedSingle, session.HintPiece))
                        throw new Exception("A hint did not resolve to a legal move.");
                    var target = board.Puzzle.Pieces[session.HintPiece][0];
                    session.TapCell(target.x, target.y);
                }

                if (session.Screen != GameScreen.Success || session.Score != (solved + 1) * 10)
                    throw new Exception("A solved task did not award points.");
                if (solved == 2 && session.LevelNumber != 1)
                    throw new Exception("Skipping let the player bypass an unfinished level.");

                session.Advance();
                if (solved == 2 && session.TaskNumber != 1)
                    throw new Exception("The skipped task did not return.");
                if (solved == 3 && (session.LevelNumber != 2 || session.TimeLeft != 60))
                    throw new Exception("The second level did not unlock with the configured time limit.");
            }

            if (session.Screen != GameScreen.End || !session.IsComplete)
                throw new Exception("Finishing all tasks did not complete the game.");

            var restored = host.AddComponent<GameSession>();
            restored.Initialize(puzzles, session.SolvedTasks(), 30, 60, 10);
            if (!restored.IsComplete || restored.Score != 80)
                throw new Exception("The saved campaign did not restore correctly.");
            restored.BeginGame();
            if (restored.Score != 0 || restored.LevelNumber != 1 || restored.TaskNumber != 1)
                throw new Exception("Starting over did not reset progress.");
            var extended = Enumerable.Range(0, 40).Select(i => puzzles[i % puzzles.Length]).ToArray();
            restored.Initialize(extended, new[] { 0, 32, 39, 39, -1, 40 }, 30, 60, 10);
            restored.BeginGame();
            if (restored.Score != 30 || restored.TaskNumber != 2 || !restored.SolvedTasks().Contains(39))
                throw new Exception("Progress did not restore across a large campaign.");

            Debug.Log("Verified game session: pause, timeout, retry, skip, hints, scoring, both levels and saved progress.");
        }

        public static void BuildWindows() => Build(BuildTarget.StandaloneWindows64, "Builds/Prototype/Pentomino.exe");

        private static void Build(BuildTarget target, string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var report = BuildPipeline.BuildPlayer(new[] { ScenePath }, path, target, BuildOptions.None);
            if (report.summary.result != BuildResult.Succeeded)
                throw new Exception("Player build failed: " + report.summary.result);
        }
    }
}
