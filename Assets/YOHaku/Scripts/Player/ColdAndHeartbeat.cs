using UnityEngine;

namespace Yohaku
{
    [RequireComponent(typeof(AudioSource))]
    public sealed class ColdAndHeartbeat : MonoBehaviour
    {
        [SerializeField] private TouchFirstPersonController controller;
        [SerializeField] private Camera playerCamera;
        [SerializeField] private float bodyTemperature = 36.8f;
        [SerializeField] private float outdoorCoolingPerSecond = 0.0045f;
        [SerializeField] private float indoorWarmingPerSecond = 0.012f;

        private AudioSource heartbeatSource;
        private AudioClip heartbeatClip;
        private bool indoors;
        private float nextBeat;
        private float pulseRemaining;
        private float baseFov;
        private float currentBpm = 80f;

        public float BodyTemperature => bodyTemperature;
        public float HeartRate => currentBpm;
        public bool IsCritical => bodyTemperature <= 32f;

        private void Awake()
        {
            heartbeatSource = GetComponent<AudioSource>();
            heartbeatSource.playOnAwake = false;
            heartbeatSource.loop = false;
            heartbeatSource.volume = 1f;
            heartbeatClip = Resources.Load<AudioClip>("Sounds/Player/PLAYER_Heartbeat_OneShot");
            if (playerCamera == null) playerCamera = Camera.main;
            if (playerCamera != null) baseFov = playerCamera.fieldOfView;
            if (controller == null) controller = GetComponent<TouchFirstPersonController>();
            nextBeat = Time.time + 0.75f;
            Application.targetFrameRate = 60;
        }

        private void Update()
        {
            bodyTemperature = Mathf.Clamp(bodyTemperature + (indoors ? indoorWarmingPerSecond : -outdoorCoolingPerSecond) * Time.deltaTime, 25f, 37f);
            float danger = Mathf.Clamp01((36.5f - bodyTemperature) / 5.5f);
            float sigmoid = 1f / (1f + Mathf.Exp(-8f * (danger - 0.48f)));
            currentBpm = Mathf.Lerp(80f, 150f, sigmoid);
            if (controller != null) controller.AdrenalineSpeedMultiplier = 1f + 0.07f * sigmoid;

            float audible = Mathf.InverseLerp(105f, 145f, currentBpm);
            float interval = 60f / currentBpm;
            if (Time.time >= nextBeat)
            {
                nextBeat = Time.time + interval;
                if (heartbeatClip != null && audible > 0.01f)
                {
                    heartbeatSource.PlayOneShot(heartbeatClip, audible * 0.72f);
                    pulseRemaining = 0.2f;
                }
            }

            pulseRemaining = Mathf.Max(0f, pulseRemaining - Time.deltaTime);
            if (playerCamera != null)
            {
                float phase = pulseRemaining > 0f ? 1f - pulseRemaining / 0.2f : 0f;
                float envelope = pulseRemaining > 0f ? Mathf.Sin(phase * Mathf.PI) : 0f;
                playerCamera.fieldOfView = Mathf.Lerp(playerCamera.fieldOfView, baseFov - envelope * 1.2f, Time.deltaTime * 18f);
            }
        }

        public void SetIndoors(bool value) => indoors = value;

        private void OnGUI()
        {
            if (pulseRemaining <= 0f) return;
            float alpha = 0.15f * Mathf.Sin((1f - pulseRemaining / 0.2f) * Mathf.PI);
            Color old = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, alpha);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = old;
        }
    }
}
