using System.Collections.Generic;
using UnityEngine;

namespace Yohaku
{
    [RequireComponent(typeof(AudioSource))]
    [RequireComponent(typeof(CharacterController))]
    public sealed class YohakuFootstepAudio : MonoBehaviour
    {
        [SerializeField] private TouchFirstPersonController movement;
        [SerializeField] private float walkInterval = .53f;
        [SerializeField] private float runInterval = .34f;
        [SerializeField] private float walkVolume = .72f;
        [SerializeField] private float runVolume = .88f;

        private AudioSource source;
        private CharacterController character;
        private readonly Dictionary<string, AudioClip[]> cache = new Dictionary<string, AudioClip[]>();
        private float nextStepTime;

        private void Awake()
        {
            source = GetComponent<AudioSource>();
            character = GetComponent<CharacterController>();
            if (movement == null) movement = GetComponent<TouchFirstPersonController>();

            source.playOnAwake = false;
            source.loop = false;
            source.spatialBlend = .28f;
            source.dopplerLevel = 0f;
            source.minDistance = .7f;
            source.maxDistance = 8f;
        }

        private void Update()
        {
            if (Time.timeScale <= 0f || movement == null || !movement.enabled ||
                character == null || !character.isGrounded || movement.MovementAmount < .12f)
                return;

            bool running = movement.IsSprinting;
            if (Time.time < nextStepTime) return;

            nextStepTime = Time.time + (running ? runInterval : walkInterval);
            PlayStep(running);
        }

        private void PlayStep(bool running)
        {
            string surface = DetectSurface();
            AudioClip[] clips = GetClips(surface, running);

            if (clips.Length == 0 && surface != "Concrete")
                clips = GetClips("Concrete", running);
            if (clips.Length == 0 && running)
                clips = GetClips(surface, false);
            if (clips.Length == 0) return;

            AudioClip clip = clips[Random.Range(0, clips.Length)];
            if (clip != null) source.PlayOneShot(clip, running ? runVolume : walkVolume);
        }

        private AudioClip[] GetClips(string surface, bool running)
        {
            string movementType = running ? "Run" : "Walk";
            string key = surface + "_" + movementType;
            if (cache.TryGetValue(key, out AudioClip[] cached)) return cached;

            var found = new List<AudioClip>(6);
            for (int i = 1; i <= 6; i++)
            {
                string clipName = $"FOOT_{surface}_{movementType}_{i:00}";
                AudioClip clip = Resources.Load<AudioClip>("Sounds/Footsteps/" + surface + "/" + clipName);
                if (clip != null) found.Add(clip);
            }

            AudioClip[] result = found.ToArray();
            cache.Add(key, result);
            return result;
        }

        private string DetectSurface()
        {
            Vector3 origin = transform.position + Vector3.up * .12f;
            if (!Physics.Raycast(origin, Vector3.down, out RaycastHit hit, .75f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                return "Snow";

            string objectName = hit.collider.name.ToLowerInvariant();
            if (objectName.Contains("snow")) return "Snow";

            Renderer renderer = hit.collider.GetComponent<Renderer>();
            if (renderer == null) renderer = hit.collider.GetComponentInParent<Renderer>();
            string materialName = renderer != null && renderer.sharedMaterial != null
                ? renderer.sharedMaterial.name.ToLowerInvariant()
                : string.Empty;

            if (materialName.Contains("snow")) return "Snow";
            if (materialName.Contains("metal") || objectName.Contains("metal")) return "Metal";
            return "Concrete";
        }
    }
}