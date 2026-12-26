using UnityEngine;
using System.Collections.Generic;

namespace Yohaku
{
    public sealed class YohakuPlayerInteractor : MonoBehaviour
    {
        [SerializeField] private Camera viewCamera;
        [SerializeField] private YohakuGameDirector director;
        [SerializeField] private float interactionDistance = 4.0f;
        private YohakuInteractable currentTarget;
        private YohakuInteractable[] interactables = System.Array.Empty<YohakuInteractable>();
        private float nextRegistryRefresh;
        private readonly Dictionary<YohakuInteractable, Renderer[]> rendererCache = new Dictionary<YohakuInteractable, Renderer[]>();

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
            if (Time.timeScale <= 0f || viewCamera == null || director == null ||
                !director.IsStarted || director.IsTerminal)
            {
                currentTarget = null;
                return;
            }

            if (Time.unscaledTime >= nextRegistryRefresh)
            {
                interactables = FindObjectsByType<YohakuInteractable>(FindObjectsSortMode.None);
                rendererCache.Clear();
                foreach (var item in interactables)
                    if (item != null) rendererCache[item] = item.GetComponentsInChildren<Renderer>(true);
                nextRegistryRefresh = Time.unscaledTime + 1f;
            }

            currentTarget = FindBestTarget();

#if UNITY_EDITOR || UNITY_STANDALONE
            if (currentTarget != null && Input.GetKeyDown(KeyCode.E))
                TryInteract();
#endif
        }

        private YohakuInteractable FindBestTarget()
        {
            YohakuInteractable best = null;
            float bestScore = float.PositiveInfinity;
            Vector3 origin = viewCamera.transform.position;
            Vector3 forward = viewCamera.transform.forward;

            foreach (YohakuInteractable candidate in interactables)
            {
                if (candidate == null || !candidate.IsAvailable) continue;

                rendererCache.TryGetValue(candidate, out Renderer[] renderers);
                if (renderers == null) renderers = System.Array.Empty<Renderer>();
                Vector3 targetPoint = candidate.transform.position;
                float distance = Vector3.Distance(origin, targetPoint);

                if (renderers.Length > 0)
                {
                    float nearest = float.PositiveInfinity;
                    foreach (Renderer renderer in renderers)
                    {
                        if (renderer == null) continue;
                        Vector3 point = renderer.bounds.ClosestPoint(origin);
                        float d = Vector3.Distance(origin, point);
                        if (d < nearest) { nearest = d; targetPoint = point; }
                    }
                    distance = nearest;
                }
                else
                {
                    Collider collider = candidate.GetComponentInChildren<Collider>(true);
                    if (collider != null)
                    {
                        targetPoint = collider.ClosestPoint(origin);
                        distance = Vector3.Distance(origin, targetPoint);
                    }
                }

                if (distance > interactionDistance + .75f) continue;
                Vector3 direction = targetPoint - origin;
                if (direction.sqrMagnitude < .001f) return candidate;
                float alignment = Vector3.Dot(forward, direction.normalized);
                if (alignment < .28f) continue;

                // Prefer close objects near the screen centre; no collider or raycast is required.
                float score = distance + (1f - alignment) * 2.4f;
                if (score < bestScore) { bestScore = score; best = candidate; }
            }
            return best;
        }

        private void TryInteract()
        {
            if (currentTarget == null || director == null) return;
            YohakuInteractable target = currentTarget;
            bool succeeded = target.Interact(director);
            if (succeeded && target != null && !target.IsAvailable)
                currentTarget = null;
        }

        private void OnGUI()
        {
            if (Time.timeScale <= 0f || currentTarget == null || director == null ||
                !director.IsStarted || director.IsTerminal) return;

            float scale = Mathf.Clamp(Screen.width / 430f, .8f, 1.35f);
            float width = 190f * scale;
            float height = 48f * scale;
            Rect rect = new Rect((Screen.width - width) * .5f, Screen.height - 105f * scale, width, height);

            string label = Application.isMobilePlatform
                ? "ДЕЙСТВИЕ\\n" + currentTarget.Prompt
                : "E   " + currentTarget.Prompt;
            if (GUI.Button(rect, label))
                TryInteract();

            // GUI key events are an independent fallback if the project's legacy
            // Input Manager is not the active backend in the Editor.
            Event currentEvent = Event.current;
            if (!Application.isMobilePlatform && currentEvent.type == EventType.KeyDown &&
                currentEvent.keyCode == KeyCode.E)
            {
                TryInteract();
                currentEvent.Use();
            }
        }
    }
}