using UnityEngine;

namespace Yohaku
{
    public sealed class YohakuHUD : MonoBehaviour
    {
        [SerializeField] private ColdAndHeartbeat survival;
        [SerializeField] private YohakuGameDirector director;
        [SerializeField] private YohakuFlashlightBattery battery;

        private void Awake()
        {
            if (survival == null) survival = FindFirstObjectByType<ColdAndHeartbeat>();
            if (director == null) director = FindFirstObjectByType<YohakuGameDirector>();
            if (battery == null) battery = FindFirstObjectByType<YohakuFlashlightBattery>();
        }

        private void OnGUI()
        {
            if (director != null && !director.IsStarted) return;
            float scale = Mathf.Clamp(Screen.width / 430f, 0.8f, 1.35f);
            GUIStyle style = new GUIStyle(GUI.skin.label)
            {
                fontSize = Mathf.RoundToInt(15 * scale),
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(0.82f, 0.91f, 1f) }
            };
            GUI.Label(new Rect(22f, 18f, 300f, 28f), "YŌHAKU  /  ПОЛЯРНАЯ СТАНЦИЯ", style);
            GUI.Label(new Rect(22f, 44f, 220f, 26f),
                survival != null ? $"ТЕМПЕРАТУРА  {survival.BodyTemperature:0.0} °C" : "ТЕМПЕРАТУРА  --", style);
            GUI.Label(new Rect(22f, 68f, 220f, 24f),
                survival != null && survival.HeartRate > 105f ? $"ПУЛЬС  {survival.HeartRate:0} УД/МИН" : "ПУЛЬС  —", style);

            if (battery != null)
            {
                Color previous = style.normal.textColor;
                style.normal.textColor = battery.IsLow ? new Color(1f, .52f, .38f) : new Color(.82f, .91f, 1f);
                GUI.Label(new Rect(22f, 91f, 220f, 24f), $"ФОНАРЬ  {battery.Charge:0}%", style);
                style.normal.textColor = previous;
            }

            if (director != null && !director.IsTerminal)
            {
                GUIStyle objectiveStyle = new GUIStyle(style)
                {
                    fontSize = Mathf.RoundToInt(12 * scale),
                    wordWrap = true,
                    normal = { textColor = new Color(1f, 0.78f, 0.46f) }
                };
                GUI.Label(new Rect(22f, 119f, Mathf.Min(Screen.width - 44f, 520f), 38f),
                    director.Objective, objectiveStyle);

                if (!string.IsNullOrEmpty(director.StatusMessage))
                {
                    GUIStyle statusStyle = new GUIStyle(GUI.skin.box)
                    {
                        alignment = TextAnchor.MiddleCenter,
                        fontSize = Mathf.RoundToInt(13 * scale),
                        wordWrap = true,
                        normal = { textColor = Color.white }
                    };
                    GUI.Box(new Rect((Screen.width - 360f * scale) * .5f, 28f * scale,
                        360f * scale, 48f * scale), director.StatusMessage, statusStyle);
                }
            }

            GUIStyle crosshair = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = Mathf.RoundToInt(18 * scale),
                normal = { textColor = new Color(0.9f, 0.95f, 1f, 0.7f) }
            };
            GUI.Label(new Rect(Screen.width * 0.5f - 12f, Screen.height * 0.5f - 14f, 24f, 28f), "·", crosshair);
        }
    }
}