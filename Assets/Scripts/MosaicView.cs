using UnityEngine;
using UnityEngine.UI;

namespace Mosaic
{
    public sealed class MosaicView : MonoBehaviour
    {
        public RectTransform content, board, playSlot, resultSlot;
        public GameObject menu, play, pause, result, end;
        public Text score, level, task, timer, message, verdict, reason, reward, total;
        public Button start, stop, undo, redo, hint, resume, restart, back, next, skip, exit, home;
        private BoardController controller;
        public Color ink;
        public ThemeShop shop;
        public ResultFeedback feedback;
        public Image background;
        public Color firstBackground, secondBackground;
        private GameSession session;

        internal void Bind(GameSession game)
        {
            session = game;
            controller = board.GetComponent<BoardController>();
            controller.Bind(game);
            Draw();
        }

        internal void Draw()
        {
            Rect safe = Screen.safeArea;
            content.position = safe.center;
            content.localScale = Vector3.one * Mathf.Min(safe.width / content.rect.width, safe.height / content.rect.height);
            var screen = session.Screen;
            bool won = screen == GameScreen.Success;
            bool finished = won || screen == GameScreen.Failed;

            bool enteringResult = finished && !result.activeSelf;
            background.color = screen != GameScreen.Menu && session.LevelNumber == 2
                ? secondBackground : firstBackground;
            menu.SetActive(screen == GameScreen.Menu);
            play.SetActive(screen == GameScreen.Play);
            pause.SetActive(screen == GameScreen.Pause);
            result.SetActive(finished);
            end.SetActive(screen == GameScreen.End);
            score.text = "Очки: " + session.Score;
            if (screen == GameScreen.Menu && start.gameObject.activeInHierarchy)
                start.GetComponentInChildren<Text>().text = !session.HasProgress ? "Старт" :
                    session.IsComplete ? "Играть заново" : "Продолжить";
            if (screen == GameScreen.End) total.text = $"Решены все задачи\nИтого: {session.Score} очков";
            if (!finished && screen != GameScreen.Play) return;

            controller.Show(finished ? resultSlot : playSlot);

            if (finished)
            {
                if (enteringResult) feedback.Present(won);
                verdict.text = won ? "Решение верно" : "Решение неверно";
                reason.text = MessageText(session.Message);
                reward.text = won ? $"+{session.Earned} очков" : "";
                next.GetComponentInChildren<Text>().text = !won ? "Повторить задачу" :
                    session.HasUnsolvedInLevel ? "Следующая задача" :
                    session.HasNextLevel ? "Следующий уровень" : "Завершить игру";
                skip.gameObject.SetActive(!won && session.CanSkip);
            }
            else
            {
                level.text = session.LevelNumber == 2 ? "Уровень 2 · 7×7" : "Уровень 1 · 5×5";
                task.text = $"Задача {session.TaskNumber} из {session.TasksPerLevel}";
                timer.text = Mathf.CeilToInt(session.TimeLeft) + " сек";
                timer.color = session.TimeLeft <= 8 ? Color.red : ink;
                message.text = MessageText(session.Message);
                undo.interactable = session.Board.CanUndo;
                redo.interactable = session.Board.CanRedo;
            }
        }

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
    }
}
