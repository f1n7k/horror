using UnityEngine;

namespace Yohaku
{
    [RequireComponent(typeof(Collider))]
    public sealed class AmbienceZone : MonoBehaviour
    {
        [SerializeField] private bool isInterior = true;

        private void Reset()
        {
            GetComponent<Collider>().isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag("Player")) return;
            ColdAndHeartbeat cold = other.GetComponent<ColdAndHeartbeat>();
            if (cold != null) cold.SetIndoors(isInterior);
            AmbienceAudioDirector audioDirector = FindFirstObjectByType<AmbienceAudioDirector>();
            if (audioDirector != null) audioDirector.SetIndoors(isInterior);
            YohakuMusicDirector musicDirector = FindFirstObjectByType<YohakuMusicDirector>();
            if (musicDirector != null) musicDirector.SetIndoors(isInterior);
            YohakuPolarWeather weather = FindFirstObjectByType<YohakuPolarWeather>();
            if (weather != null) weather.SetIndoors(isInterior);
        }

        private void OnTriggerExit(Collider other)
        {
            if (!other.CompareTag("Player")) return;
            ColdAndHeartbeat cold = other.GetComponent<ColdAndHeartbeat>();
            if (cold != null) cold.SetIndoors(!isInterior);
            AmbienceAudioDirector audioDirector = FindFirstObjectByType<AmbienceAudioDirector>();
            if (audioDirector != null) audioDirector.SetIndoors(!isInterior);
            YohakuMusicDirector musicDirector = FindFirstObjectByType<YohakuMusicDirector>();
            if (musicDirector != null) musicDirector.SetIndoors(!isInterior);
            YohakuPolarWeather weather = FindFirstObjectByType<YohakuPolarWeather>();
            if (weather != null) weather.SetIndoors(!isInterior);
        }
    }
}
