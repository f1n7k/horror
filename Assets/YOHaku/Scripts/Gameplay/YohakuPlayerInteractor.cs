using UnityEngine;

namespace Yohaku
{
    public sealed class YohakuPlayerInteractor : MonoBehaviour
    {
        [SerializeField] private Camera viewCamera;
        [SerializeField] private YohakuGameDirector director;
        [SerializeField] private float interactionDistance = 4.0f;
        private YohakuInteractable currentTarget;

        public void Configure(Camera cameraReference, YohakuGameDirector gameDirector)
        {
            viewCamera = cameraReference;
            director = gameDirector;
        }

        private void Awake()
        {
            if (viewCamera == null) viewCamera = Camera.main;
            if (director == null) director = FindFirstObjectByType<YohakuGameDirector>();
        }

        private void Update()
        {
            currentTarget = null;
            if (Time.timeScale <= 0f || viewCamera == null || director == null ||
                !director.IsStarted || director.IsTerminal) return;

            Ray ray = viewCamera.ViewportPointToRay(new Vector3(.5f, .5f, 0f));
            if (Physics.SphereCast(ray, .22f, out RaycastHit hit, interactionDistance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                currentTarget = hit.collider.GetComponentInParent<YohakuInteractable>();
                if (currentTarget != null && !currentTarget.IsAvailable) currentTarget = null;
            }

            // Fallback for doors whose visible mesh collider is offset from the interaction pivot.
            if (currentTarget == null)
                currentTarget = FindNearbyTarget();

#if UNITY_EDITOR || UNITY_STANDALONE
            if (currentTarget != null && Input.GetKeyDown(KeyCode.E))
                currentTarget.Interact(director);
#endif
        }

        private YohakuInteractable FindNearbyTarget()
        {
            Vector3 center = viewCamera.transform.position + viewCamera.transform.forward * 1.35f;
            Collider[] nearby = Physics.OverlapSphere(center, 1.45f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            YohakuInteractable best = null;
            float bestDistance = interactionDistance;
            foreach (Collider candidate in nearby)
            {
                YohakuInteractable target = candidate.GetComponentInParent<YohakuInteractable>();
                if (target == null || !target.IsAvailable) continue;
                Vector3 point = candidate.ClosestPoint(viewCamera.transform.position);
                Vector3 delta = point - viewCamera.transform.position;
                float distance = delta.magnitude;
                if (distance > bestDistance || Vector3.Dot(viewCamera.transform.forward, delta.normalized) < .72f) continue;
                if (Physics.Linecast(viewCamera.transform.position, point, out RaycastHit obstruction, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) &&
                    obstruction.collider.GetComponentInParent<YohakuInteractable>() != target) continue;
                best = target;
                bestDistance = distance;
            }
            return best;
        }
        private void OnGUI()
        {
            if (Time.timeScale <= 0f || currentTarget == null || director == null ||
                !director.IsStarted || director.IsTerminal) return;

            float scale = Mathf.Clamp(Screen.width / 430f, .8f, 1.35f);
            float width = 190f * scale;
            float height = 48f * scale;
            Rect rect = new Rect((Screen.width - width) * .5f, Screen.height - 105f * scale, width, height);

            if (Application.isMobilePlatform)
            {
                if (GUI.Button(rect, "INTERACT\n" + currentTarget.Prompt))
                    currentTarget.Interact(director);
            }
            else
            {
                GUIStyle style = new GUIStyle(GUI.skin.box)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = Mathf.RoundToInt(13f * scale),
                    normal = { textColor = Color.white }
                };
                GUI.Box(rect, "E   " + currentTarget.Prompt, style);
            }
        }
    }
}