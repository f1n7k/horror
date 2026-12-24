using UnityEngine;

namespace Yohaku
{
    public sealed class AmbienceAudioDirector : MonoBehaviour
    {
        private AudioSource exterior;
        private AudioSource interior;
        private AudioSource details;
        private bool indoors;

        private void Awake()
        {
            exterior = gameObject.AddComponent<AudioSource>();
            interior = gameObject.AddComponent<AudioSource>();
            details = gameObject.AddComponent<AudioSource>();
            Configure(exterior, true, 0.32f);
            Configure(interior, true, 0.2f);
            Configure(details, false, 0.55f);
            exterior.clip = Resources.Load<AudioClip>("Sounds/Ambience/AMB_Exterior_Wind_Loop");
            interior.clip = Resources.Load<AudioClip>("Sounds/Ambience/AMB_Interior_Ventilation_Loop");
            if (exterior.clip != null) exterior.Play();
            if (interior.clip != null) interior.Play();
            InvokeRepeating(nameof(PlayAmbientDetail), 14f, 19f);
        }

        private static void Configure(AudioSource source, bool loop, float volume)
        {
            source.playOnAwake = false;
            source.loop = loop;
            source.volume = volume;
            source.spatialBlend = 0f;
        }

        private void Update()
        {
            float targetExterior = indoors ? 0.055f : 0.32f;
            float targetInterior = indoors ? 0.24f : 0.035f;
            exterior.volume = Mathf.MoveTowards(exterior.volume, targetExterior, Time.deltaTime * 0.12f);
            interior.volume = Mathf.MoveTowards(interior.volume, targetInterior, Time.deltaTime * 0.1f);
        }

        private void PlayAmbientDetail()
        {
            string[] keys = indoors
                ? new[] { "AMB_Interior_CoolingEngine_Tick_Loop", "AMB_Interior_DistantNoise", "AMB_Interior_RadioStatic_Loop", "AMB_Interior_ElectricalHum_Loop" }
                : new[] { "AMB_Exterior_Metal_Creak", "AMB_Exterior_DistantImpact" };
            string key = keys[Random.Range(0, keys.Length)];
            AudioClip clip = Resources.Load<AudioClip>("Sounds/Ambience/" + key);
            if (clip != null && !details.isPlaying) details.PlayOneShot(clip);
        }

        public void SetIndoors(bool value) => indoors = value;
    }
}
