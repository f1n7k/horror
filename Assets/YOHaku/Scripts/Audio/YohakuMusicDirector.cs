using UnityEngine;

namespace Yohaku
{
    public sealed class YohakuMusicDirector : MonoBehaviour
    {
        [SerializeField] private float menuVolume = .24f;
        [SerializeField] private float exteriorVolume = .2f;
        [SerializeField] private float interiorVolume = .17f;
        [SerializeField] private float crossfadeSpeed = .22f;

        private AudioSource menu;
        private AudioSource exterior;
        private AudioSource interior;
        private bool indoors;
        private bool menuActive = true;

        private void Awake()
        {
            menu = CreateSource();
            exterior = CreateSource();
            interior = CreateSource();

            menu.clip = Resources.Load<AudioClip>("Sounds/Music/01_MainMenu_ColdSilence");
            exterior.clip = Resources.Load<AudioClip>("Sounds/Music/02_Exterior_Blizzard");
            interior.clip = Resources.Load<AudioClip>("Sounds/Music/03_Interior_Abandoned");

            if (menu.clip != null) menu.Play();
            if (exterior.clip != null) exterior.Play();
            if (interior.clip != null) interior.Play();

            menu.volume = menuActive ? menuVolume : 0f;
            exterior.volume = 0f;
            interior.volume = 0f;
        }

        private AudioSource CreateSource()
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.spatialBlend = 0f;
            source.volume = 0f;
            return source;
        }

        private void Update()
        {
            float musicScale = YohakuSettings.MusicVolume;
            float menuTarget = (menuActive ? menuVolume : 0f) * musicScale;
            float outsideTarget = (menuActive ? 0f : (indoors ? .025f : exteriorVolume)) * musicScale;
            float insideTarget = (menuActive ? 0f : (indoors ? interiorVolume : 0f)) * musicScale;

            if (menu != null)
                menu.volume = Mathf.MoveTowards(menu.volume, menuTarget, crossfadeSpeed * Time.deltaTime);
            if (exterior != null)
                exterior.volume = Mathf.MoveTowards(exterior.volume, outsideTarget, crossfadeSpeed * Time.deltaTime);
            if (interior != null)
                interior.volume = Mathf.MoveTowards(interior.volume, insideTarget, crossfadeSpeed * Time.deltaTime);
        }

        public void PlayMainMenu()
        {
            menuActive = true;
        }

        public void StartGameplay()
        {
            menuActive = false;
        }

        public void SetIndoors(bool value) => indoors = value;
    }
}