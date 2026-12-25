using UnityEngine;

namespace Yohaku
{
    public sealed class AmbienceAudioDirector : MonoBehaviour
    {
        private AudioSource exterior;
        private AudioSource ventilation;
        private AudioSource electrical;
        private AudioSource coolingTicks;
        private AudioSource radioStatic;
        private AudioSource details;
        private bool indoors;
        private bool menuMode;
        private float masterBase = 1f;

        private void Awake()
        {
            exterior = CreateSource(true, 0.32f);
            ventilation = CreateSource(true, 0.2f);
            electrical = CreateSource(true, 0.1f);
            coolingTicks = CreateSource(true, 0.08f);
            radioStatic = CreateSource(true, 0.025f);
            details = CreateSource(false, 0.55f);

            exterior.clip = Load("AMB_Exterior_Wind_Loop");
            ventilation.clip = Load("AMB_Interior_Ventilation_Loop");
            electrical.clip = Load("AMB_Interior_ElectricalHum_Loop");
            coolingTicks.clip = Load("AMB_Interior_CoolingEngine_Tick_Loop");
            radioStatic.clip = Load("AMB_Interior_RadioStatic_Loop");

            PlayIfPresent(exterior);
            PlayIfPresent(ventilation);
            PlayIfPresent(electrical);
            PlayIfPresent(coolingTicks);
            PlayIfPresent(radioStatic);
            InvokeRepeating(nameof(PlayAmbientDetail), 16f, 21f);
        }

        private AudioSource CreateSource(bool loop, float volume)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            source.volume = volume;
            source.spatialBlend = 0f;
            return source;
        }

        private static AudioClip Load(string name) => Resources.Load<AudioClip>("Sounds/Ambience/" + name);
        private static void PlayIfPresent(AudioSource source) { if (source.clip != null) source.Play(); }

        private void Update()
        {
            exterior.volume = Mathf.MoveTowards(exterior.volume, (menuMode ? 0.07f : (indoors ? 0.018f : 0.32f)) * YohakuSettings.AmbienceVolume, Time.deltaTime * 0.12f);
            ventilation.volume = Mathf.MoveTowards(ventilation.volume, (menuMode ? 0f : (indoors ? 0.11f : 0.025f)) * YohakuSettings.AmbienceVolume, Time.deltaTime * 0.1f);
            electrical.volume = Mathf.MoveTowards(electrical.volume, (menuMode ? 0f : (indoors ? 0.075f : 0.012f)) * YohakuSettings.AmbienceVolume, Time.deltaTime * 0.08f);
            coolingTicks.volume = Mathf.MoveTowards(coolingTicks.volume, (menuMode ? 0f : (indoors ? 0.065f : 0f)) * YohakuSettings.AmbienceVolume, Time.deltaTime * 0.06f);
            radioStatic.volume = Mathf.MoveTowards(radioStatic.volume, (menuMode ? 0f : (indoors ? 0.022f : 0f)) * YohakuSettings.AmbienceVolume, Time.deltaTime * 0.04f);
        }

        private void PlayAmbientDetail()
        {
            if (menuMode || details.isPlaying) return;
            string[] keys = indoors
                ? new[] { "AMB_Interior_DistantNoise", "AMB_Interior_DistantNoise", "AMB_Exterior_Metal_Creak" }
                : new[] { "AMB_Exterior_Metal_Creak", "AMB_Exterior_DistantImpact", "AMB_Interior_DistantNoise" };
            AudioClip clip = Load(keys[Random.Range(0, keys.Length)]);
            if (clip != null) details.PlayOneShot(clip, YohakuSettings.AmbienceVolume);
        }

        public void SetIndoors(bool value) => indoors = value;

        public void SetMenuMode(bool value) => menuMode = value;
    }
}
