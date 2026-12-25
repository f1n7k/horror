using UnityEngine;

namespace Yohaku
{
    public sealed class YohakuFlashlightBattery : MonoBehaviour
    {
        [SerializeField] private float maximumCharge = 100f;
        [SerializeField] private float drainPerSecond = .075f;
        [SerializeField] private float lowChargeThreshold = 15f;

        [SerializeField] private Light flashlight;
        [SerializeField] private YohakuGameDirector director;
        [SerializeField] private TouchFirstPersonController movement;
        private bool depletionReported;
        private float charge = 100f;
        private float baseIntensity = 1f;

        public float Charge => charge;
        public bool IsLow => charge <= lowChargeThreshold;

        public void Configure(Light light, YohakuGameDirector gameDirector,
            TouchFirstPersonController playerMovement)
        {
            flashlight = light;
            director = gameDirector;
            movement = playerMovement;
            if (flashlight != null) baseIntensity = flashlight.intensity;
        }

        private void Awake()
        {
            if (flashlight == null && Camera.main != null)
                flashlight = Camera.main.GetComponentInChildren<Light>(true);
            if (flashlight != null) baseIntensity = flashlight.intensity;
            if (movement == null) movement = GetComponent<TouchFirstPersonController>();
        }

        private void Update()
        {
            if (director == null || !director.IsStarted || director.IsTerminal || flashlight == null)
                return;

            if (charge <= 0f)
            {
                if (flashlight.enabled)
                {
                    if (movement != null) movement.SetFlashlightEnabled(false);
                    else flashlight.enabled = false;
                }
                if (!depletionReported)
                {
                    depletionReported = true;
                    director.ShowStatus("Flashlight battery depleted. Find a spare battery.");
                }
                return;
            }

            if (flashlight.enabled)
            {
                charge = Mathf.Max(0f, charge - drainPerSecond * Time.deltaTime);
                if (charge <= 0f)
                {
                    if (movement != null) movement.SetFlashlightEnabled(false);
                    else flashlight.enabled = false;
                    if (!depletionReported)
                    {
                        depletionReported = true;
                        director.ShowStatus("Flashlight battery depleted. Find a spare battery.");
                    }
                    return;
                }
            }

            if (charge <= lowChargeThreshold && charge > 0f && flashlight.enabled)
            {
                float flicker = Mathf.PerlinNoise(Time.time * 12f, .37f);
                flashlight.intensity = baseIntensity * Mathf.Lerp(.42f, 1f, flicker);
            }
            else if (flashlight != null)
            {
                flashlight.intensity = baseIntensity;
            }
        }

        public bool AddCharge(float amount)
        {
            if (amount <= 0f || charge >= maximumCharge - .01f) return false;
            charge = Mathf.Min(maximumCharge, charge + amount);
            depletionReported = false;
            return true;
        }
    }
}