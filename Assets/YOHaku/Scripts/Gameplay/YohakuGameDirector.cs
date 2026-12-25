using UnityEngine;
using UnityEngine.SceneManagement;

namespace Yohaku
{
    public sealed class YohakuGameDirector : MonoBehaviour
    {
        public enum EpisodeStage { RestorePower, ContactRadio, Escape, Won, Lost }

        [SerializeField] private float criticalColdTemperature = 27.2f;
        private readonly bool[] breakers = new bool[3];
        [SerializeField] private YohakuListenerAI listener;
        [SerializeField] private Transform player;
        [SerializeField] private TouchFirstPersonController movement;
        [SerializeField] private ColdAndHeartbeat survival;
        private EpisodeStage stage = EpisodeStage.RestorePower;
        private string statusMessage = "The station is silent. Find the generator room.";
        private float statusUntil;

        public EpisodeStage Stage => stage;
        public bool IsTerminal => stage == EpisodeStage.Won || stage == EpisodeStage.Lost;
        public bool PowerRestored => breakers[0] && breakers[1] && breakers[2];
        public Transform Player => player;

        public string Objective
        {
            get
            {
                switch (stage)
                {
                    case EpisodeStage.RestorePower:
                        return "OBJECTIVE  Restore power in the Generator room  (" + CountBreakers() + "/3)";
                    case EpisodeStage.ContactRadio:
                        return "OBJECTIVE  Send an emergency transmission from Operations";
                    case EpisodeStage.Escape:
                        return "OBJECTIVE  Get outside. The Listener heard the transmission.";
                    case EpisodeStage.Won:
                        return "EPISODE COMPLETE";
                    default:
                        return "SIGNAL LOST";
                }
            }
        }

        public string StatusMessage => Time.time < statusUntil ? statusMessage : string.Empty;

        public void Configure(YohakuListenerAI creature, Transform playerTransform,
            TouchFirstPersonController playerMovement, ColdAndHeartbeat coldSystem)
        {
            listener = creature;
            player = playerTransform;
            movement = playerMovement;
            survival = coldSystem;
        }

        private void Update()
        {
            if (IsTerminal) return;
            if (survival != null && survival.BodyTemperature <= criticalColdTemperature)
                PlayerLost("Your body temperature has fallen too low.");
        }

        public bool ActivateBreaker(int index)
        {
            if (stage != EpisodeStage.RestorePower)
            {
                ShowStatus("The electrical panel is already configured.");
                return false;
            }
            if (index < 0 || index >= breakers.Length) return false;
            if (breakers[index])
            {
                ShowStatus("This breaker is already engaged.");
                return false;
            }

            breakers[index] = true;
            ShowStatus("Breaker " + (index + 1) + " engaged. " + CountBreakers() + "/3");
            if (PowerRestored)
            {
                stage = EpisodeStage.ContactRadio;
                ShowStatus("Power restored. The Listener is moving. Find the radio in Operations.");
                if (listener != null) listener.BeginStalking();
            }
            return true;
        }

        public bool ActivateRadio()
        {
            if (stage != EpisodeStage.ContactRadio)
            {
                ShowStatus(PowerRestored ? "The radio is waiting for power." : "The radio has no power. Restore all three breakers first.");
                return false;
            }

            stage = EpisodeStage.Escape;
            ShowStatus("Transmission sent. Something is coming. Get out!");
            if (listener != null) listener.BeginHunt();
            return true;
        }

        public void PlayerEscaped()
        {
            if (stage != EpisodeStage.Escape) return;
            stage = EpisodeStage.Won;
            statusMessage = "You made it out. The signal is still repeating inside.";
            statusUntil = float.PositiveInfinity;
            if (movement != null) movement.enabled = false;
            if (listener != null) listener.StopForEnding();
        }

        public void PlayerLost(string reason)
        {
            if (IsTerminal) return;
            stage = EpisodeStage.Lost;
            statusMessage = reason;
            statusUntil = float.PositiveInfinity;
            if (movement != null) movement.enabled = false;
            if (listener != null) listener.PlayStandOver();
        }

        public void ShowStatus(string message, float seconds = 3.2f)
        {
            statusMessage = message;
            statusUntil = Time.time + seconds;
        }

        private int CountBreakers()
        {
            int total = 0;
            for (int i = 0; i < breakers.Length; i++)
                if (breakers[i]) total++;
            return total;
        }

        private void OnGUI()
        {
            if (!IsTerminal) return;

            float w = Mathf.Min(460f, Screen.width - 36f);
            float h = 190f;
            Rect panel = new Rect((Screen.width - w) * .5f, (Screen.height - h) * .5f, w, h);
            GUI.Box(panel, string.Empty);
            GUIStyle title = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = Mathf.Clamp(Screen.width / 28, 20, 32),
                fontStyle = FontStyle.Bold,
                normal = { textColor = stage == EpisodeStage.Won ? new Color(.55f, .85f, 1f) : new Color(1f, .5f, .45f) }
            };
            GUI.Label(new Rect(panel.x + 16f, panel.y + 22f, panel.width - 32f, 45f),
                stage == EpisodeStage.Won ? "YŌHAKU  /  SURVIVED" : "YŌHAKU  /  LOST", title);

            GUIStyle body = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true,
                fontSize = 14,
                normal = { textColor = Color.white }
            };
            GUI.Label(new Rect(panel.x + 24f, panel.y + 72f, panel.width - 48f, 44f), statusMessage, body);
            if (GUI.Button(new Rect(panel.x + 75f, panel.y + 132f, panel.width - 150f, 38f), "RESTART"))
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}