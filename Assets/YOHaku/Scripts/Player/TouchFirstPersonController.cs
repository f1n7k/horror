using UnityEngine;

namespace Yohaku
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class TouchFirstPersonController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform cameraRoot;
        [SerializeField] private Light flashlight;

        [Header("Movement")]
        [SerializeField] private float walkSpeed = 2.25f;
        [SerializeField] private float sprintSpeed = 4.1f;
        [SerializeField] private float lookSensitivity = 0.12f;
        [SerializeField] private float joystickRadius = 105f;

        private CharacterController character;
        private int moveFinger = -1;
        private int lookFinger = -1;
        private Vector2 moveOrigin;
        private Vector2 moveInput;
        private Vector2 lookDelta;
        private float pitch;
        private bool sprintHeld;
        private bool flashlightOn = true;
        private Vector2 mouseLook;
        private bool desktopCursorCaptured;
        private static Texture2D circleTexture;

        public float AdrenalineSpeedMultiplier { get; set; } = 1f;
        public bool IsSprinting => sprintHeld;
        public float MovementAmount => moveInput.magnitude;
        public float LookSensitivity { get => lookSensitivity; set => lookSensitivity = Mathf.Clamp(value, 0.04f, 0.35f); }

        private void Awake()
        {
            YohakuSettings.Load();
            character = GetComponent<CharacterController>();
            if (cameraRoot == null && Camera.main != null) cameraRoot = Camera.main.transform;
            if (flashlight == null && cameraRoot != null) flashlight = cameraRoot.GetComponentInChildren<Light>();
        }

        private void Update()
        {
            ReadTouchInput();
#if UNITY_EDITOR || UNITY_STANDALONE
            if (Cursor.lockState != CursorLockMode.Locked && (Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1)))
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
            moveInput = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            if (moveInput.sqrMagnitude > 1f) moveInput.Normalize();
            mouseLook = new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y"));
            if (Cursor.lockState == CursorLockMode.Locked)
                ApplyLook(mouseLook * (YohakuSettings.MouseSensitivity * 26.25f));
            sprintHeld = Input.GetKey(KeyCode.LeftShift);
            if (Input.GetKeyDown(KeyCode.F)) ToggleFlashlight();
#endif
            Move();
        }

        private void ReadTouchInput()
        {
            lookDelta = Vector2.zero;
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch t = Input.GetTouch(i);
                if (t.phase == TouchPhase.Began && !IsTouchOverControl(t.position))
                {
                    if (t.position.x < Screen.width * 0.48f && moveFinger < 0)
                    {
                        moveFinger = t.fingerId;
                        moveOrigin = t.position;
                    }
                    else if (t.position.x >= Screen.width * 0.48f && lookFinger < 0)
                    {
                        lookFinger = t.fingerId;
                    }
                }

                if (t.fingerId == moveFinger)
                {
                    if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
                    {
                        moveFinger = -1;
                        moveInput = Vector2.zero;
                    }
                    else
                    {
                        Vector2 d = (t.position - moveOrigin) / joystickRadius;
                        moveInput = Vector2.ClampMagnitude(d, 1f);
                    }
                }
                else if (t.fingerId == lookFinger)
                {
                    if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) lookFinger = -1;
                    else lookDelta += t.deltaPosition;
                }
            }

            if (lookDelta.sqrMagnitude > 0f) ApplyLook(lookDelta * (7.5f * (YohakuSettings.MouseSensitivity / .32f)));
        }

        private static bool IsTouchOverControl(Vector2 screenPosition)
        {
            float scale = Mathf.Clamp(Screen.width / 390f, .8f, 1.35f);
            Vector2 guiPosition = new Vector2(screenPosition.x, Screen.height - screenPosition.y);

            bool topRightControl = guiPosition.x >= Screen.width - 205f * scale && guiPosition.y <= 82f * scale;
            bool bottomRightControl = guiPosition.x >= Screen.width - 122f * scale &&
                                      guiPosition.y >= Screen.height - 122f * scale;
            bool bottomCenterControl = guiPosition.x >= Screen.width * .5f - 100f * scale &&
                                       guiPosition.x <= Screen.width * .5f + 100f * scale &&
                                       guiPosition.y >= Screen.height - 118f * scale;
            return topRightControl || bottomRightControl || bottomCenterControl;
        }

        private void ApplyLook(Vector2 delta)
        {
            if (cameraRoot == null) return;
            float yaw = delta.x * lookSensitivity;
            float vertical = delta.y * lookSensitivity;
            transform.Rotate(Vector3.up, yaw, Space.World);
            pitch = Mathf.Clamp(pitch - vertical, -82f, 82f);
            cameraRoot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        private void Move()
        {
            if (character == null) return;
            Vector3 direction = transform.right * moveInput.x + transform.forward * moveInput.y;
            float speed = (sprintHeld ? sprintSpeed : walkSpeed) * AdrenalineSpeedMultiplier;
            character.SimpleMove(direction * speed);
        }

        private void OnGUI()
        {
            if (Application.isMobilePlatform)
            {
                float s = Mathf.Clamp(Screen.width / 390f, 0.8f, 1.35f);
                if (moveFinger >= 0)
                {
                    Vector2 p = new Vector2(moveOrigin.x, Screen.height - moveOrigin.y);
                    DrawCircle(p, 54f * s, new Color(0.7f, 0.85f, 1f, 0.17f));
                    DrawCircle(p + new Vector2(moveInput.x, -moveInput.y) * 42f * s, 21f * s, new Color(0.8f, 0.9f, 1f, 0.45f));
                }
                GUI.color = new Color(0.82f, 0.9f, 1f, 0.78f);
                if (GUI.Button(new Rect(Screen.width - 112f * s, Screen.height - 100f * s, 92f * s, 54f * s), sprintHeld ? "RUN" : "SPRINT"))
                    sprintHeld = !sprintHeld;
                if (GUI.Button(new Rect(Screen.width - 112f * s, 24f * s, 92f * s, 48f * s), flashlightOn ? "LIGHT ON" : "LIGHT OFF"))
                    ToggleFlashlight();
            }
        }

        private static void DrawCircle(Vector2 center, float radius, Color color)
        {
            if (circleTexture == null)
            {
                circleTexture = new Texture2D(64, 64, TextureFormat.RGBA32, false);
                circleTexture.hideFlags = HideFlags.HideAndDontSave;
                for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                {
                    float dx = (x + 0.5f) / 64f - 0.5f;
                    float dy = (y + 0.5f) / 64f - 0.5f;
                    circleTexture.SetPixel(x, y, dx * dx + dy * dy <= 0.25f ? Color.white : Color.clear);
                }
                circleTexture.Apply();
            }
            Color old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(new Rect(center.x - radius, center.y - radius, radius * 2f, radius * 2f), circleTexture);
            GUI.color = old;
        }

        public void SetFlashlightEnabled(bool enabled)
        {
            flashlightOn = enabled;
            if (flashlight != null) flashlight.enabled = flashlightOn;
        }

        private void ToggleFlashlight()
        {
            SetFlashlightEnabled(!flashlightOn);
        }
    }
}
