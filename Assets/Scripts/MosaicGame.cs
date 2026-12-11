using UnityEngine;
using UnityEngine.InputSystem;

namespace Mosaic
{
    public sealed class MosaicGame : MonoBehaviour
    {
        private const string SaveKey = "Mosaic.Progress";

        [System.Serializable]
        private class Progress
        {
            public int[] solvedTasks;
        }

        [SerializeField] private PuzzleCatalog catalog;
        [SerializeField] private GameSession session;
        [SerializeField] private MosaicView view;


        [SerializeField] private InputAction back = new("Back", InputActionType.Button, "<Keyboard>/escape");

        [System.NonSerialized] private bool initialized;

        private void OnEnable()
        {
            back.performed += OnBack;
            back.Enable();
            if (initialized) return;
            Application.targetFrameRate = 60;
            Screen.orientation = ScreenOrientation.Portrait;
            var progress = LoadProgress();
            session.Initialize(catalog.Create(), progress, catalog.levelOneSeconds, catalog.levelTwoSeconds, catalog.reward);
            view.shop.Load(session.Score);
            session.ProgressChanged += SaveProgress;
            if (!PlayerPrefs.HasKey(SaveKey) && progress.Length > 0) SaveProgress();
            session.ShowMenu();
            view.Bind(session);
            initialized = true;
        }

        private void OnDisable()
        {
            back.Disable();
            back.performed -= OnBack;
        }

        private void OnBack(InputAction.CallbackContext context)
        {
            if (view.shop.Close()) return;
            switch (session.Screen)
            {
                case GameScreen.Menu: view.menu.GetComponent<CampaignMenu>().Home(); break;
                case GameScreen.Play: session.Pause(); break;
                case GameScreen.Pause: session.Resume(); break;
                case GameScreen.Success:
                case GameScreen.Failed:
                case GameScreen.End: session.ShowMenu(); break;
            }
        }

        private void LateUpdate() => view.Draw();

        private static int[] LoadProgress()
        {
            if (PlayerPrefs.HasKey(SaveKey))
                return JsonUtility.FromJson<Progress>(PlayerPrefs.GetString(SaveKey))?.solvedTasks
                    ?? System.Array.Empty<int>();

            // Import the original eight-task campaign once, retaining the old save as a backup.
            const string legacyKey = "Mosaic.Prototype.Solved";
            if (!PlayerPrefs.HasKey(legacyKey)) return System.Array.Empty<int>();
            string legacy = System.Convert.ToString(PlayerPrefs.GetInt(legacyKey), 2);
            var tasks = new System.Collections.Generic.List<int>();
            for (int i = 0; i < legacy.Length && i < 8; i++)
                if (legacy[legacy.Length - i - 1] == '1') tasks.Add(i);
            return tasks.ToArray();
        }

        private void SaveProgress()
        {
            if (session.Earned > 0) view.shop.Credit(session.Earned);
            var progress = new Progress { solvedTasks = session.SolvedTasks() };
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(progress));
            PlayerPrefs.Save();
        }

        private void OnDestroy()
        {
            if (session != null) session.ProgressChanged -= SaveProgress;
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused && session != null) session.Pause();
        }
    }
}
