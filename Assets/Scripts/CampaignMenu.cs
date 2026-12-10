using UnityEngine;
using UnityEngine.UI;

namespace Mosaic
{
    [DisallowMultipleComponent]
    public sealed class CampaignMenu : MonoBehaviour
    {
        private const string TimerKey = "Lab8.ShowTimer";
        [SerializeField] private GameSession session;
        [SerializeField] private GameObject main, levels, rules, statistics, settings;
        [SerializeField] private Button[] tasks;
        [SerializeField] private Text[] taskLabels;
        [SerializeField] private Text summary, timerLabel, clock;
        [SerializeField] private Color completed, available, locked;

        private void OnEnable()
        {
            Home();
            ApplyTimer(PlayerPrefs.GetInt(TimerKey, 1) == 1);
        }

        private void Show(GameObject page)
        {
            main.SetActive(page == main);
            levels.SetActive(page == levels);
            rules.SetActive(page == rules);
            statistics.SetActive(page == statistics);
            settings.SetActive(page == settings);
        }

        public void Home() => Show(main);
        public void Rules() => Show(rules);
        public void Settings() => Show(settings);

        public void Levels()
        {
            for (int i = 0; i < tasks.Length; i++)
            {
                bool open = session.IsUnlocked(i);
                bool done = session.IsSolved(i);
                tasks[i].interactable = open;
                tasks[i].image.color = !open ? locked : done ? completed : available;
                taskLabels[i].text = $"{i % session.TasksPerLevel + 1}\n{(!open ? "Закрыто" : done ? "Решено" : "Играть")}";
            }
            Show(levels);
        }

        public void Statistics()
        {
            string text = $"Очки   {session.Score}\nРешено   {session.SolvedTasks().Length} из {session.TaskCount}\n";
            for (int first = 0; first < session.TaskCount; first += session.TasksPerLevel)
            {
                int count = 0;
                for (int i = first; i < first + session.TasksPerLevel; i++)
                    if (session.IsSolved(i)) count++;
                text += $"\nУровень {first / session.TasksPerLevel + 1}      {count} из {session.TasksPerLevel}";
            }
            summary.text = text;
            Show(statistics);
        }

        public void ToggleTimer()
        {
            bool visible = !clock.gameObject.activeSelf;
            ApplyTimer(visible);
            PlayerPrefs.SetInt(TimerKey, visible ? 1 : 0);
            PlayerPrefs.Save();
        }

        private void ApplyTimer(bool visible)
        {
            clock.gameObject.SetActive(visible);
            timerLabel.text = visible ? "Таймер на экране   ·   Вкл" : "Таймер на экране   ·   Выкл";
        }
    }
}
