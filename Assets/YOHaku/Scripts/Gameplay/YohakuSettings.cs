using UnityEngine;

namespace Yohaku
{
    public static class YohakuSettings
    {
        private const string Prefix = "YOHaku.Settings.";
        private static bool loaded;
        private static float mouseSensitivity = .32f;
        private static float masterVolume = 1f, musicVolume = .8f, ambienceVolume = .75f, sfxVolume = .85f;

        public static float MouseSensitivity { get { Load(); return mouseSensitivity; } set { mouseSensitivity = Mathf.Clamp(value, .05f, 1f); Save(); } }
        public static float MasterVolume { get { Load(); return masterVolume; } set { masterVolume = Mathf.Clamp01(value); AudioListener.volume = masterVolume; Save(); } }
        public static float MusicVolume { get { Load(); return musicVolume; } set { musicVolume = Mathf.Clamp01(value); Save(); } }
        public static float AmbienceVolume { get { Load(); return ambienceVolume; } set { ambienceVolume = Mathf.Clamp01(value); Save(); } }
        public static float SfxVolume { get { Load(); return sfxVolume; } set { sfxVolume = Mathf.Clamp01(value); Save(); } }

        public static void Load()
        {
            if (loaded) return;
            loaded = true;
            mouseSensitivity = PlayerPrefs.GetFloat(Prefix + "Mouse", .32f);
            masterVolume = PlayerPrefs.GetFloat(Prefix + "Master", 1f);
            musicVolume = PlayerPrefs.GetFloat(Prefix + "Music", .8f);
            ambienceVolume = PlayerPrefs.GetFloat(Prefix + "Ambience", .75f);
            sfxVolume = PlayerPrefs.GetFloat(Prefix + "SFX", .85f);
            AudioListener.volume = masterVolume;
        }

        private static void Save()
        {
            Load();
            PlayerPrefs.SetFloat(Prefix + "Mouse", mouseSensitivity);
            PlayerPrefs.SetFloat(Prefix + "Master", masterVolume);
            PlayerPrefs.SetFloat(Prefix + "Music", musicVolume);
            PlayerPrefs.SetFloat(Prefix + "Ambience", ambienceVolume);
            PlayerPrefs.SetFloat(Prefix + "SFX", sfxVolume);
            PlayerPrefs.Save();
        }
    }
}
