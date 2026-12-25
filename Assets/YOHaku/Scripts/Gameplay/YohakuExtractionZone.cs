using UnityEngine;

namespace Yohaku
{
    [RequireComponent(typeof(Collider))]
    public sealed class YohakuExtractionZone : MonoBehaviour
    {
        [SerializeField] private YohakuGameDirector director;

        public void Configure(YohakuGameDirector gameDirector) => director = gameDirector;

        private void Reset()
        {
            GetComponent<Collider>().isTrigger = true;
        }

        private void OnTriggerStay(Collider other)
        {
            if (director == null) director = FindFirstObjectByType<YohakuGameDirector>();
            if (director != null && other.CompareTag("Player"))
                director.PlayerEscaped();
        }
    }
}