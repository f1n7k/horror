using UnityEngine;

namespace Yohaku
{
    public sealed class YohakuHUD : MonoBehaviour
    {
        [SerializeField] private ColdAndHeartbeat survival;

        private void Awake()
        {
            if (survival == null) survival = FindFirstObjectByType<ColdAndHeartbeat>();
        }

        private void OnGUI()
        {
            float scale = Mathf.Clamp(Screen.width / 430f, 0.8f, 1.35f);
            GUIStyle style = new GUIStyle(GUI.skin.label)
            {
                fontSize = Mathf.RoundToInt(15 * scale),
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(0.82f, 0.91f, 1f) }
            };
            GUI.Label(new Rect(22f, 18f, 260f, 28f), "YŌHAKU  /  POLAR STATION", style);
            GUI.Label(new Rect(22f, 44f, 220f, 26f),
                survival != null ? $"CORE TEMP  {survival.BodyTemperature:0.0} °C" : "CORE TEMP  --", style);
            GUI.Label(new Rect(22f, 68f, 220f, 24f),
                survival != null && survival.HeartRate > 105f ? $"PULSE  {survival.HeartRate:0} BPM" : "PULSE  —", style);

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
