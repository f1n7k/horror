using UnityEngine;
using UnityEngine.SceneManagement;

namespace Yohaku
{
    public sealed class YohakuMainMenu : MonoBehaviour
    {
        [SerializeField] private YohakuGameDirector director;
        [SerializeField] private TouchFirstPersonController movement;
        [SerializeField] private ColdAndHeartbeat survival;
        [SerializeField] private YohakuMusicDirector music;
        [SerializeField] private AmbienceAudioDirector ambience;

        private bool started;
        private bool paused;

        public void Configure(YohakuGameDirector gameDirector,
            TouchFirstPersonController playerMovement,
            ColdAndHeartbeat coldSystem, YohakuMusicDirector musicDirector)
        {
            director = gameDirector;
            movement = playerMovement;
            survival = coldSystem;
            music = musicDirector;
        }

        private void Awake()
        {
            if (director == null) director = FindFirstObjectByType<YohakuGameDirector>();
            if (movement == null) movement = FindFirstObjectByType<TouchFirstPersonController>();
            if (survival == null) survival = FindFirstObjectByType<ColdAndHeartbeat>();
            if (music == null) music = FindFirstObjectByType<YohakuMusicDirector>();
            if (ambience == null) ambience = FindFirstObjectByType<AmbienceAudioDirector>();

            started = director != null && director.IsStarted;
            if (!started)
            {
                if (movement != null) movement.enabled = false;
                if (survival != null) survival.enabled = false;
                if (music != null) music.PlayMainMenu();
                if (ambience != null) ambience.SetMenuMode(true);
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }

        private void Update()
        {
            if (!started || (director != null && director.IsTerminal)) return;

#if UNITY_EDITOR || UNITY_STANDALONE
            if (Input.GetKeyDown(KeyCode.Escape))
                SetPaused(!paused);
#endif
        }

        public void BeginEpisode()
        {
            if (started) return;
            started = true;
            paused = false;
            Time.timeScale = 1f;
            if (movement != null) movement.enabled = true;
            if (survival != null) survival.enabled = true;
            if (director != null) director.BeginEpisode();
            if (music != null) music.StartGameplay();
            if (ambience != null) ambience.SetMenuMode(false);
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private void SetPaused(bool value)
        {
            if (!started) return;
            paused = value;
            Time.timeScale = paused ? 0f : 1f;
            if (movement != null) movement.enabled = !paused;
            Cursor.lockState = paused ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = paused;
        }

        private void RestartEpisode()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        private void OnGUI()
        {
            float scale = Mathf.Clamp(Screen.width / 430f, .8f, 1.5f);

            if (!started)
            {
                DrawMenuBackground();
                float panelWidth = Mathf.Min(520f, Screen.width - 40f);
                float panelHeight = 330f;
                Rect panel = new Rect((Screen.width - panelWidth) * .5f,
                    (Screen.height - panelHeight) * .5f, panelWidth, panelHeight);
                GUI.Box(panel, string.Empty);

                GUIStyle title = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = Mathf.RoundToInt(48f * scale),
                    fontStyle = FontStyle.Bold,
                    normal = { textColor = new Color(.82f, .91f, 1f) }
                };
                GUI.Label(new Rect(panel.x + 20f, panel.y + 35f, panel.width - 40f, 72f), "YŌHAKU", title);

                GUIStyle subtitle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = Mathf.RoundToInt(14f * scale),
                    normal = { textColor = new Color(.65f, .77f, .88f) }
                };
                GUI.Label(new Rect(panel.x + 20f, panel.y + 112f, panel.width - 40f, 30f),
                    "THE POLAR STATION", subtitle);
                GUI.Label(new Rect(panel.x + 28f, panel.y + 151f, panel.width - 56f, 44f),
                    "A distress signal is repeating from an abandoned research facility.", subtitle);

                Rect button = new Rect(panel.x + panel.width * .2f, panel.y + 220f,
                    panel.width * .6f, 48f);
                if (GUI.Button(button, "BEGIN EXPEDITION"))
                    BeginEpisode();

                GUI.Label(new Rect(panel.x + 20f, panel.y + 281f, panel.width - 40f, 26f),
                    Application.isMobilePlatform
                        ? "LEFT: MOVE     RIGHT: LOOK     INTERACT: USE"
                        : "WASD: MOVE     RMB: LOOK     E: INTERACT     F: LIGHT",
                    subtitle);
                return;
            }

            if (Application.isMobilePlatform && (director == null || !director.IsTerminal))
            {
                if (GUI.Button(new Rect(Screen.width - 190f * scale, 22f * scale,
                    70f * scale, 38f * scale), "Ⅱ"))
                    SetPaused(!paused);
            }

            if (!paused) return;

            DrawMenuBackground();
            float w = Mathf.Min(380f, Screen.width - 40f);
            float h = 220f;
            Rect pausePanel = new Rect((Screen.width - w) * .5f,
                (Screen.height - h) * .5f, w, h);
            GUI.Box(pausePanel, string.Empty);
            GUIStyle pauseTitle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = Mathf.RoundToInt(30f * scale),
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(.82f, .91f, 1f) }
            };
            GUI.Label(new Rect(pausePanel.x + 20f, pausePanel.y + 20f,
                pausePanel.width - 40f, 48f), "PAUSED", pauseTitle);

            if (GUI.Button(new Rect(pausePanel.x + 55f, pausePanel.y + 91f,
                pausePanel.width - 110f, 40f), "RESUME"))
                SetPaused(false);
            if (GUI.Button(new Rect(pausePanel.x + 55f, pausePanel.y + 143f,
                pausePanel.width - 110f, 40f), "RESTART"))
                RestartEpisode();
        }

        private static void DrawMenuBackground()
        {
            Color old = GUI.color;
            GUI.color = new Color(.015f, .035f, .065f, .82f);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = old;
        }

        private void OnDisable()
        {
            if (paused) Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
}