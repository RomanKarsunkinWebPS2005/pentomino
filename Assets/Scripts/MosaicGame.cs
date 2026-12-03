using UnityEngine;

namespace Mosaic
{
    public sealed class MosaicGame : MonoBehaviour
    {
        private const string SaveKey = "Mosaic.Prototype.Solved";

        private GameSession session;
        private MosaicView view;
        private int lastSavedMask;

        private void Awake()
        {
            Application.targetFrameRate = 60;
            Screen.orientation = ScreenOrientation.Portrait;
            lastSavedMask = PlayerPrefs.GetInt(SaveKey, 0);
            session = new GameSession(PuzzleCatalog.Create(), lastSavedMask);
            view = new MosaicView(session);
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                switch (session.Screen)
                {
                    case GameScreen.Play: Pause(); break;
                    case GameScreen.Pause: session.Resume(); break;
                    case GameScreen.Success:
                    case GameScreen.Failed:
                    case GameScreen.End: session.ShowMenu(); break;
                }
            }

            session.Tick(Time.unscaledDeltaTime);
        }

        private void OnGUI()
        {
            view.Draw();
            if (lastSavedMask == session.SolvedMask) return;

            lastSavedMask = session.SolvedMask;
            PlayerPrefs.SetInt(SaveKey, lastSavedMask);
            PlayerPrefs.Save();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused && session != null) Pause();
        }

        private void Pause()
        {
            view.ResetPointer();
            session.Pause();
        }
    }
}
