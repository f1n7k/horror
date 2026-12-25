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
        private bool settingsOpen;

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
                float panelHeight = settingsOpen ? 620f : 420f;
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
                    "ПОЛЯРНАЯ СТАНЦИЯ", subtitle);
                GUI.Label(new Rect(panel.x + 28f, panel.y + 151f, panel.width - 56f, 44f),
                    "С заброшенной исследовательской станции\nповторяется сигнал бедствия.", subtitle);

                Rect button = new Rect(panel.x + panel.width * .2f, panel.y + 218f,
                    panel.width * .6f, 44f);
                if (GUI.Button(button, "НАЧАТЬ ЭКСПЕДИЦИЮ")) BeginEpisode();
                if (GUI.Button(new Rect(panel.x + panel.width * .2f, panel.y + 270f,
                    panel.width * .6f, 38f), "НАСТРОЙКИ")) settingsOpen = !settingsOpen;
                if (settingsOpen) DrawSettings(panel, scale);
                else
                {
                    GUIStyle controls = new GUIStyle(subtitle)
                    {
                        fontSize = Mathf.RoundToInt(11f * scale),
                        wordWrap = true,
                        alignment = TextAnchor.MiddleCenter,
                        clipping = TextClipping.Clip
                    };
                    string controlsText = Application.isMobilePlatform
                        ? "ЛЕВАЯ ЗОНА — ДВИЖЕНИЕ\\nПРАВАЯ ЗОНА — ОБЗОР"
                        : "WASD — ДВИЖЕНИЕ\\nМЫШЬ — ОБЗОР   E — ДЕЙСТВИЕ   F — ФОНАРЬ";
                    GUI.Label(new Rect(panel.x + 18f, panel.y + 316f, panel.width - 36f, 76f),
                        controlsText, controls);
                }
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
            float h = settingsOpen ? 590f : 280f;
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
                pausePanel.width - 40f, 48f), "ПАУЗА", pauseTitle);

            if (GUI.Button(new Rect(pausePanel.x + 55f, pausePanel.y + 91f,
                pausePanel.width - 110f, 40f), "ПРОДОЛЖИТЬ"))
                SetPaused(false);
            if (GUI.Button(new Rect(pausePanel.x + 55f, pausePanel.y + 143f,
                pausePanel.width - 110f, 40f), "НАЧАТЬ ЗАНОВО"))
                RestartEpisode();
            if (GUI.Button(new Rect(pausePanel.x + 55f, pausePanel.y + 195f,
                pausePanel.width - 110f, 38f), "НАСТРОЙКИ"))
                settingsOpen = !settingsOpen;
            if (settingsOpen) DrawSettings(pausePanel, scale);
        }

        private void DrawSettings(Rect panel, float scale)
        {
            float x = panel.x + 28f, width = panel.width - 56f, y = panel.y + 326f;
            GUIStyle label = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(13f * scale), normal = { textColor = new Color(.82f, .9f, 1f) } };
            DrawSettingSlider("Чувствительность мыши", ref y, x, width, YohakuSettings.MouseSensitivity, .05f, 1f, v => YohakuSettings.MouseSensitivity = v, label);
            DrawSettingSlider("Общая громкость", ref y, x, width, YohakuSettings.MasterVolume, 0f, 1f, v => YohakuSettings.MasterVolume = v, label);
            DrawSettingSlider("Музыка", ref y, x, width, YohakuSettings.MusicVolume, 0f, 1f, v => YohakuSettings.MusicVolume = v, label);
            DrawSettingSlider("Окружение", ref y, x, width, YohakuSettings.AmbienceVolume, 0f, 1f, v => YohakuSettings.AmbienceVolume = v, label);
            DrawSettingSlider("Шаги и действия", ref y, x, width, YohakuSettings.SfxVolume, 0f, 1f, v => YohakuSettings.SfxVolume = v, label);
            if (GUI.Button(new Rect(x, y + 3f, width, 34f), "ГОТОВО")) settingsOpen = false;
        }
        private static void DrawSettingSlider(string caption, ref float y, float x, float width, float value, float min, float max, System.Action<float> setter, GUIStyle style)
        {
            GUI.Label(new Rect(x, y, width, 22f), caption + "  " + Mathf.RoundToInt(value * 100f) + "%", style);
            float next = GUI.HorizontalSlider(new Rect(x, y + 22f, width, 18f), value, min, max);
            if (!Mathf.Approximately(next, value)) setter(next);
            y += 43f;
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