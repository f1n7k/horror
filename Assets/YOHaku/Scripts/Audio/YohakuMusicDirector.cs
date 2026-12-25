using UnityEngine;

namespace Yohaku
{
    public sealed class YohakuMusicDirector : MonoBehaviour
    {
        [SerializeField] private float exteriorVolume = .2f;
        [SerializeField] private float interiorVolume = .17f;
        [SerializeField] private float crossfadeSpeed = .22f;

        private AudioSource exterior;
        private AudioSource interior;
        private bool indoors;

        private void Awake()
        {
            exterior = CreateSource();
            interior = CreateSource();
            exterior.clip = Resources.Load<AudioClip>("Sounds/Music/02_Exterior_Blizzard");
            interior.clip = Resources.Load<AudioClip>("Sounds/Music/03_Interior_Abandoned");

            if (exterior.clip != null) exterior.Play();
            if (interior.clip != null) interior.Play();
            exterior.volume = exteriorVolume;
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
            float outsideTarget = indoors ? .025f : exteriorVolume;
            float insideTarget = indoors ? interiorVolume : 0f;

            if (exterior != null)
                exterior.volume = Mathf.MoveTowards(exterior.volume, outsideTarget, crossfadeSpeed * Time.deltaTime);
            if (interior != null)
                interior.volume = Mathf.MoveTowards(interior.volume, insideTarget, crossfadeSpeed * Time.deltaTime);
        }

        public void SetIndoors(bool value) => indoors = value;
    }
}