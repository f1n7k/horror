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
            if (Physics.SphereCast(ray, .16f, out RaycastHit hit, interactionDistance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                currentTarget = hit.collider.GetComponentInParent<YohakuInteractable>();
                if (currentTarget != null && !currentTarget.IsAvailable) currentTarget = null;
            }

#if UNITY_EDITOR || UNITY_STANDALONE
            if (currentTarget != null && Input.GetKeyDown(KeyCode.E))
                currentTarget.Interact(director);
#endif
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