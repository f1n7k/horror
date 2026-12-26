using UnityEngine;
using UnityEngine.SceneManagement;

namespace Yohaku
{
    public sealed class YohakuGameDirector : MonoBehaviour
    {
        public enum EpisodeStage { RestorePower, StartGenerator, ContactRadio, Escape, Won, Lost }

        [SerializeField] private float criticalColdTemperature = 27.2f;
        private readonly bool[] breakers = new bool[3];
        [SerializeField] private YohakuListenerAI listener;
        [SerializeField] private Transform player;
        [SerializeField] private TouchFirstPersonController movement;
        [SerializeField] private ColdAndHeartbeat survival;
        [SerializeField] private YohakuFlashlightBattery flashlightBattery;
        [SerializeField] private Camera playerCamera;
        [SerializeField] private YohakuScareDirector scareDirector;
        private Vector3 standingCameraPosition;
        private Quaternion standingCameraRotation;
        private float lossElapsed;
        private bool standOverTriggered;
        private bool episodeStarted;
        private EpisodeStage stage = EpisodeStage.RestorePower;
        private string statusMessage = "На станции тихо. Найдите генераторную.";
        private float statusUntil;

        public EpisodeStage Stage => stage;
        public bool IsStarted => episodeStarted;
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
                        return "ЗАДАЧА  Восстановите питание в генераторной  (" + CountBreakers() + "/3)";
                    case EpisodeStage.StartGenerator:
                        return "ЗАДАЧА  Запустите дизельный генератор";
                    case EpisodeStage.ContactRadio:
                        return "ЗАДАЧА  Передайте сигнал из операторской";
                    case EpisodeStage.Escape:
                        return "ЗАДАЧА  Выберитесь наружу. Существо услышало сигнал.";
                    case EpisodeStage.Won:
                        return "ЭПИЗОД ПРОЙДЕН";
                    default:
                        return "СИГНАЛ ПОТЕРЯН";
                }
            }
        }

        public string StatusMessage => Time.time < statusUntil ? statusMessage : string.Empty;

        public void Configure(YohakuListenerAI creature, Transform playerTransform,
            TouchFirstPersonController playerMovement, ColdAndHeartbeat coldSystem,
            YohakuFlashlightBattery batterySystem)
        {
            listener = creature;
            player = playerTransform;
            movement = playerMovement;
            survival = coldSystem;
            flashlightBattery = batterySystem;
            playerCamera = playerTransform != null ? playerTransform.GetComponentInChildren<Camera>(true) : null;
            scareDirector = GetComponent<YohakuScareDirector>();
            if (scareDirector == null)
                scareDirector = gameObject.AddComponent<YohakuScareDirector>();
            scareDirector.Configure(playerCamera);
        }

        // Called by the Listener when it first spots the player.
        public void TriggerListenerReveal()
        {
            if (IsTerminal || !episodeStarted) return;
            if (scareDirector == null)
                scareDirector = GetComponent<YohakuScareDirector>();
            if (scareDirector != null) scareDirector.TriggerReveal();
            ShowStatus("Вы чувствуете, что за вами наблюдают.", 2.4f);
        }

        // Rare near-miss effects are delegated to the scare director, which applies
        // its own cooldown and probability so they cannot fire on every update.
        public void TryTriggerNearMiss()
        {
            if (IsTerminal || !episodeStarted) return;
            if (scareDirector == null)
                scareDirector = GetComponent<YohakuScareDirector>();
            if (scareDirector != null) scareDirector.TryTriggerNearMiss();
        }

        public void BeginEpisode()
        {
            if (episodeStarted || IsTerminal) return;
            episodeStarted = true;
        }

        private void Update()
        {
            if (!episodeStarted) return;
            if (stage == EpisodeStage.Lost)
            {
                UpdateLossSequence();
                return;
            }
            if (stage == EpisodeStage.Won) return;

            if (survival != null && survival.BodyTemperature <= criticalColdTemperature)
                PlayerLost("Вы слишком сильно замёрзли.");
        }

        private void UpdateLossSequence()
        {
            lossElapsed += Time.unscaledDeltaTime;
            const float collapseDuration = 1.15f;
            float t = Mathf.Clamp01(lossElapsed / collapseDuration);
            float eased = t * t * (3f - 2f * t);

            if (playerCamera != null)
            {
                playerCamera.transform.localPosition = Vector3.Lerp(
                    standingCameraPosition, new Vector3(0f, .27f, 0f), eased);
                playerCamera.transform.localRotation = Quaternion.Slerp(
                    standingCameraRotation, Quaternion.Euler(76f, 0f, 0f), eased);
            }

            if (!standOverTriggered && t >= 1f)
            {
                standOverTriggered = true;
                if (listener != null)
                    listener.PlayStandOver(playerCamera != null ? playerCamera.transform : null);
            }
        }

        public bool ActivateBreaker(int index)
        {
            if (stage != EpisodeStage.RestorePower)
            {
                ShowStatus("Электрощит уже настроен.");
                return false;
            }
            if (index < 0 || index >= breakers.Length) return false;
            if (breakers[index])
            {
                ShowStatus("Этот автомат уже включён.");
                return false;
            }

            breakers[index] = true;
            ShowStatus("Автомат " + (index + 1) + " включён. " + CountBreakers() + "/3");
            if (PowerRestored)
            {
                stage = EpisodeStage.StartGenerator;
                ShowStatus("Питание восстановлено. Запустите дизельный генератор.");

            }
            return true;
        }

        public bool ActivateGenerator()
        {
            if (stage != EpisodeStage.StartGenerator)
            {
                ShowStatus("Сначала включите все три автомата.");
                return false;
            }
            stage = EpisodeStage.ContactRadio;
            ShowStatus("Генератор запущен. Существо проснулось. Найдите радиостанцию в операторской.");
            if (listener != null) listener.BeginStalking();
            return true;
        }

        public bool PickupFlashlightBattery()
        {
            if (!episodeStarted || IsTerminal || flashlightBattery == null) return false;
            if (!flashlightBattery.AddCharge(35f))
            {
                ShowStatus("Аккумулятор фонаря уже заряжен.");
                return false;
            }
            ShowStatus("Запасная батарея найдена. Заряд фонаря восстановлен.");
            return true;
        }

        public bool ActivateRadio()
        {
            if (stage != EpisodeStage.ContactRadio)
            {
                ShowStatus(stage == EpisodeStage.Escape ? "Сигнал уже передан." :
                    "Для передачи сигнала сначала запустите генератор.");
                return false;
            }

            stage = EpisodeStage.Escape;
            ShowStatus("Сигнал передан. Что-то приближается. Бегите!");
            if (listener != null) listener.BeginHunt();
            return true;
        }

        public void PlayerEscaped()
        {
            if (stage != EpisodeStage.Escape) return;
            stage = EpisodeStage.Won;
            statusMessage = "Вы выбрались. Сигнал всё ещё повторяется внутри.";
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
            lossElapsed = 0f;
            standOverTriggered = false;
            if (playerCamera != null)
            {
                standingCameraPosition = playerCamera.transform.localPosition;
                standingCameraRotation = playerCamera.transform.localRotation;
            }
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
            if (!episodeStarted || !IsTerminal) return;
            if (stage == EpisodeStage.Lost && lossElapsed < 1.45f) return;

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
                stage == EpisodeStage.Won ? "YŌHAKU  /  ВЫЖИЛИ" : "YŌHAKU  /  ПОГИБЛИ", title);

            GUIStyle body = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true,
                fontSize = 14,
                normal = { textColor = Color.white }
            };
            GUI.Label(new Rect(panel.x + 24f, panel.y + 72f, panel.width - 48f, 44f), statusMessage, body);
            if (GUI.Button(new Rect(panel.x + 75f, panel.y + 132f, panel.width - 150f, 38f), "ЗАНОВО"))
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}