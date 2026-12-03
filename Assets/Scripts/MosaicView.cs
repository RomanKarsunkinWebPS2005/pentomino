using System;
using UnityEngine;

namespace Mosaic
{
    internal sealed class MosaicView
    {
        private static readonly Color Ink = Hex(0x282828);
        private static readonly Color Paper = Hex(0xF5F5F5);
        private static readonly Color Grid = Hex(0xDADADA);
        private static readonly Color Light = Hex(0xFFFFFF);
        private static readonly Color Selected = Hex(0xF7DD84);
        private static readonly Color Available = Hex(0xFFF3CC);
        private static readonly Color Matched = Hex(0xB9CCB4);

        private static readonly Rect BoardRect = new(32, 179, 336, 336);

        private readonly GameSession session;
        private Vector2? press;
        private GUIStyle title, body, small, buttonStyle;

        public MosaicView(GameSession session) => this.session = session;

        public void ResetPointer() => press = null;

        private void HandleBoardInput()
        {
            Event input = Event.current;
            if (input.type == EventType.MouseDown && input.button == 0 && BoardRect.Contains(input.mousePosition))
            {
                press = input.mousePosition;
                input.Use();
            }
            else if (input.type == EventType.MouseUp && press.HasValue)
            {
                Vector2 delta = input.mousePosition - press.Value;
                press = null;
                if (delta.magnitude > 35)
                {
                    if (Mathf.Abs(delta.x) > Mathf.Abs(delta.y))
                    {
                        if (delta.x > 0) session.Undo();
                        else session.Redo();
                    }
                    else if (delta.y > 0)
                        session.UseHint();
                }
                else if (BoardRect.Contains(input.mousePosition))
                {
                    int size = session.Board.Puzzle.Size;
                    float cell = BoardRect.width / size;
                    int x = Mathf.Clamp((int)((input.mousePosition.x - BoardRect.x) / cell), 0, size - 1);
                    int y = Mathf.Clamp((int)((input.mousePosition.y - BoardRect.y) / cell), 0, size - 1);
                    session.TapCell(x, y);
                }
                input.Use();
            }
        }

        public void Draw()
        {
            if (session.Screen != GameScreen.Play) ResetPointer();
            SetStyles();
            Rect safe = Screen.safeArea;
            float scale = Mathf.Min(safe.width / 400f, safe.height / 676f);
            if (scale <= 0) return;
            GUI.matrix = Matrix4x4.identity;
            Fill(new Rect(0, 0, Screen.width, Screen.height), Paper);
            GUI.matrix = Matrix4x4.TRS(new Vector3(safe.center.x - 200 * scale, Screen.height - safe.center.y - 338 * scale), Quaternion.identity, new Vector3(scale, scale, 1));
            Badge(new Rect(24, 19, 106, 36), Grid, "Очки: " + session.Score);
            switch (session.Screen)
            {
                case GameScreen.Menu: DrawMenu(); break;
                case GameScreen.Play: DrawPlay(); break;
                case GameScreen.Pause: DrawPause(); break;
                case GameScreen.Success:
                case GameScreen.Failed: DrawResult(); break;
                case GameScreen.End: DrawEnd(); break;
            }
        }

        private void DrawMenu()
        {
            Label(new Rect(20, 200, 360, 64), "Пентамино", title);
            Label(new Rect(33, 278, 334, 100),
                "Соедини каждую клетку с точкой с соседней фигурой. Все получившиеся фигуры должны быть разной формы.", body);
            string start = session.SolvedMask == 0 ? "Старт" : session.IsComplete ? "Играть заново" : "Продолжить";
            Button(new Rect(58, 412, 284, 54), start, Selected, session.Start);
        }

        private void DrawPlay()
        {
            HandleBoardInput();
            if (session.Screen != GameScreen.Play) return;
            Label(new Rect(20, 64, 360, 55), "Уровень " + session.LevelNumber, title);
            Label(new Rect(20, 120, 360, 34), $"Задача {session.TaskNumber} из {session.TasksPerLevel}", body);
            Badge(new Rect(150, 19, 100, 36), session.TimeLeft <= 8 ? Selected : Grid, Mathf.CeilToInt(session.TimeLeft) + " сек");
            Button(new Rect(324, 15, 52, 44), "Ⅱ", Grid, session.Pause);
            DrawBoard(BoardRect);
            Label(new Rect(19, 526, 362, 35), MessageText(session.Message), small);
            Button(new Rect(24, 577, 109, 52), "← Отмена", Grid, session.Undo, session.Board.CanUndo);
            Button(new Rect(141, 577, 109, 52), "Повтор →", Grid, session.Redo, session.Board.CanRedo);
            Button(new Rect(258, 577, 118, 52), "Подсказка", Grid, session.UseHint);
        }

        private void DrawBoard(Rect rect)
        {
            BoardState board = session.Board;
            var puzzle = board.Puzzle;
            int size = puzzle.Size;
            float cell = rect.width / size;
            Fill(new Rect(rect.x - 2, rect.y - 2, rect.width + 4, rect.height + 4), Ink);
            int[] shown = board.CreateDisplayCells();

            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    int i = y * size + x;
                    int item = shown[i];
                    Rect tile = new Rect(rect.x + x * cell, rect.y + y * cell, cell + .4f, cell + .4f);
                    bool joined = item >= 0 && board.IsJoined(item);
                    bool available = item >= 0 && board.CanJoin(session.SelectedSingle, item);
                    Color color = item < 0 ? Grid : joined ? Matched : Light;
                    if (available) color = item == session.HintPiece ? Selected : Available;
                    if (item <= -2 && item == -session.SelectedSingle - 2) color = Selected;
                    Fill(tile, color);
                    if (item <= -2) Fill(new Rect(tile.center.x - 3, tile.center.y - 3, 6, 6), Ink);
                    if (item == -1) Label(tile, "×", body);
                }

            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    int i = y * size + x;
                    float left = rect.x + x * cell;
                    float top = rect.y + y * cell;
                    if (x + 1 < size && shown[i] != shown[i + 1])
                        Fill(new Rect(left + cell - 1.15f, top, 2.3f, cell + 1), Ink);
                    if (y + 1 < size && shown[i] != shown[i + size])
                        Fill(new Rect(left, top + cell - 1.15f, cell + 1, 2.3f), Ink);
                }
        }

        private void DrawPause()
        {
            Heading("Пауза");
            Button(new Rect(58, 235, 284, 54), "Продолжить", Selected, session.Resume);
            Button(new Rect(58, 302, 284, 54), "Начать задачу заново", Grid, session.Restart);
            Button(new Rect(58, 369, 284, 54), "В меню", Grid, session.ShowMenu);
        }

        private void DrawResult()
        {
            bool correct = session.Screen == GameScreen.Success;
            Heading(correct ? "Решение верно" : "Решение неверно");
            DrawBoard(new Rect(89, 169, 222, 222));
            Label(new Rect(20, 405, 360, 45), MessageText(session.Message), body);
            if (correct)
            {
                Label(new Rect(20, 449, 360, 35), "+" + session.Earned + " очков", small);
                string next = session.HasUnsolvedInLevel ? "Следующая задача" :
                    session.HasNextLevel ? "Следующий уровень" : "Завершить игру";
                Button(new Rect(58, 493, 284, 51), next, Selected, session.Advance);
            }
            else
            {
                Button(new Rect(58, 493, 284, 51), "Повторить задачу", Selected, session.Restart);
                if (session.CanSkip)
                    Button(new Rect(58, 552, 284, 51), "Следующая задача", Grid, session.Skip);
            }
            Button(new Rect(58, 612, 284, 46), "В меню", Grid, session.ShowMenu);
        }

        private void DrawEnd()
        {
            Heading("GAME OVER");
            Label(new Rect(24, 270, 352, 70), $"Решены все задачи\nИтого: {session.Score} очков", body);
            Button(new Rect(58, 402, 284, 54), "В меню", Selected, session.ShowMenu);
        }

        private void Heading(string text) => Label(new Rect(17, 79, 366, 66), text, title);

        private static string MessageText(GameMessage message) => message switch
        {
            GameMessage.ChooseCell => "Выбери отдельную клетку",
            GameMessage.ChoosePiece => "Выбери соседнее тетрамино",
            GameMessage.HintReady => "Нажми на выделенную фигуру",
            GameMessage.UndoForHint => "Отмени последний ход, чтобы продолжить",
            GameMessage.DifferentShapes => "Все пентамино разные",
            GameMessage.RepeatedShapes => "Есть одинаковые пентамино",
            GameMessage.NoAvailableJoins => "Больше нет доступных соединений",
            GameMessage.TimeExpired => "Время вышло",
            _ => string.Empty
        };

        private static Color Hex(uint rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);

        private void SetStyles()
        {
            if (title != null) return;
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            title = MakeStyle(font, 36, true);
            body = MakeStyle(font, 21, false);
            small = MakeStyle(font, 17, false);
            buttonStyle = MakeStyle(font, 18, true);
        }

        private static GUIStyle MakeStyle(Font font, int size, bool bold) => new()
        {
            alignment = TextAnchor.MiddleCenter,
            wordWrap = true,
            font = font,
            fontSize = size,
            fontStyle = bold ? FontStyle.Bold : FontStyle.Normal,
            normal = { textColor = Ink },
            hover = { textColor = Ink },
            active = { textColor = Ink },
            focused = { textColor = Ink }
        };

        private static void Label(Rect rect, string text, GUIStyle style) => GUI.Label(rect, text, style);

        private void Button(Rect rect, string text, Color color, Action action, bool enabled = true)
        {
            Color fill = enabled ? color : Hex(0xEBEBEB);
            if (enabled && rect.Contains(Event.current.mousePosition) && Event.current.type == EventType.Repaint)
                fill = Color.Lerp(fill, Ink, .06f);
            Fill(rect, Ink);
            Fill(new Rect(rect.x + 1, rect.y + 1, rect.width - 2, rect.height - 2), fill);
            bool original = GUI.enabled;
            GUI.enabled = enabled;
            bool clicked = GUI.Button(rect, text, buttonStyle);
            GUI.enabled = original;
            if (enabled && clicked) action();
        }

        private void Badge(Rect rect, Color color, string text)
        {
            Fill(rect, color);
            Label(rect, text, buttonStyle);
        }

        private static void Fill(Rect rect, Color color)
        {
            if (Event.current.type != EventType.Repaint) return;
            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = previous;
        }
    }
}
