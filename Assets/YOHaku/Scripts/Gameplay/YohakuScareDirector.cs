using System;
using UnityEngine;

namespace Yohaku
{
    /// <summary>
    /// Sparse reveal and near-miss stingers. Authored SCARE clips are used when present;
    /// a short procedural low-frequency stinger is supplied until those recordings exist.
    /// </summary>
    public sealed class YohakuScareDirector : MonoBehaviour
    {
        [SerializeField] private Camera viewCamera;
        [SerializeField] private float revealFovKick = 13f;
        [SerializeField] private float revealDuration = .72f;

        private AudioSource audioSource;
        private AudioClip[] authoredStingers = Array.Empty<AudioClip>();
        private AudioClip fallbackStinger;
        private float normalFov = 78f;
        private float effectUntil;
        private float flashUntil;
        private float effectStrength;
        private bool revealPlayed;
        private float nextNearMissTime;

        public void Configure(Camera cameraReference)
        {
            viewCamera = cameraReference;
            if (viewCamera != null) normalFov = viewCamera.fieldOfView;
        }

        private void Awake()
        {
            if (viewCamera == null) viewCamera = GetComponentInChildren<Camera>(true);
            if (viewCamera != null) normalFov = viewCamera.fieldOfView;

            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.loop = false;
            audioSource.spatialBlend = 0f;
            audioSource.priority = 32;

            var clips = new System.Collections.Generic.List<AudioClip>();
            for (int i = 1; i <= 4; i++)
            {
                AudioClip clip = Resources.Load<AudioClip>($"Sounds/Jumpscares/SCARE_Stinger_{i:00}");
                if (clip != null) clips.Add(clip);
            }
            authoredStingers = clips.ToArray();
            if (authoredStingers.Length == 0) fallbackStinger = CreateFallbackStinger();
        }

        public void TriggerReveal()
        {
            if (revealPlayed) return;
            revealPlayed = true;
            Trigger(1f, revealDuration);
        }

        public void TryTriggerNearMiss()
        {
            if (Time.time < nextNearMissTime) return;
            nextNearMissTime = Time.time + 55f;
            if (UnityEngine.Random.value < .38f)
                Trigger(.68f, .52f);
        }

        private void Trigger(float strength, float duration)
        {
            effectStrength = strength;
            effectUntil = Time.unscaledTime + duration;
            flashUntil = Time.unscaledTime + .12f;

            AudioClip clip = authoredStingers.Length > 0
                ? authoredStingers[UnityEngine.Random.Range(0, authoredStingers.Length)]
                : fallbackStinger;
            if (clip != null)
                audioSource.PlayOneShot(clip, .78f * YohakuSettings.SfxVolume);
        }

        private void LateUpdate()
        {
            if (viewCamera == null) return;

            float remaining = Mathf.Max(0f, effectUntil - Time.unscaledTime);
            float normalized = revealDuration > 0f ? Mathf.Clamp01(remaining / revealDuration) : 0f;
            float pulse = remaining > 0f ? Mathf.Sin((1f - normalized) * Mathf.PI) : 0f;

            viewCamera.fieldOfView = Mathf.Lerp(normalFov, normalFov + revealFovKick * effectStrength,
                Mathf.Clamp01(pulse));

            if (remaining > 0f)
            {
                // A short recoil that is overwritten by the next normal camera input frame.
                Quaternion baseRotation = viewCamera.transform.localRotation;
                float kick = Mathf.Sin((1f - normalized) * Mathf.PI) * 2.4f * effectStrength;
                viewCamera.transform.localRotation = baseRotation * Quaternion.Euler(-kick, 0f, kick * .35f);
            }
            else
            {
                viewCamera.fieldOfView = normalFov;
            }
        }

        private void OnGUI()
        {
            float remaining = flashUntil - Time.unscaledTime;
            if (remaining <= 0f) return;

            float alpha = Mathf.Clamp01(remaining / .12f) * .26f;
            Color old = GUI.color;
            GUI.color = new Color(.72f, .86f, 1f, alpha);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = old;
        }

        private static AudioClip CreateFallbackStinger()
        {
            const int sampleRate = 22050;
            const float duration = .92f;
            int count = Mathf.CeilToInt(sampleRate * duration);
            var samples = new float[count];
            var random = new System.Random(74291);

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)sampleRate;
                float attack = Mathf.Clamp01(t / .018f);
                float decay = Mathf.Exp(-3.8f * t);
                float sweep = 150f - 86f * Mathf.Clamp01(t / duration);
                float low = Mathf.Sin(2f * Mathf.PI * sweep * t);
                float dissonance = Mathf.Sin(2f * Mathf.PI * (sweep * 2.73f) * t);
                float noise = (float)random.NextDouble() * 2f - 1f;
                float noiseEnvelope = Mathf.Exp(-24f * t) * (t < .28f ? 1f : .12f);
                samples[i] = Mathf.Clamp((low * .54f + dissonance * .18f) * decay * attack +
                    noise * noiseEnvelope * .20f, -1f, 1f) * .62f;
            }

            AudioClip clip = AudioClip.Create("YOHaku_Fallback_Stinger", count, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private void OnDestroy()
        {
            if (fallbackStinger != null) Destroy(fallbackStinger);
        }
    }
}