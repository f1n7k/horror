using UnityEngine;

namespace Yohaku
{
    public enum YohakuInteractionKind { Door, Breaker, Generator, Radio, Battery }

    public sealed class YohakuInteractable : MonoBehaviour
    {
        [SerializeField] private YohakuInteractionKind kind;
        [SerializeField] private string prompt = "INTERACT";
        [SerializeField] private int breakerIndex = -1;
        [SerializeField] private YohakuDoor door;
        private bool used;
        private Quaternion restRotation;
        private Quaternion engagedRotation;

        public string Prompt
        {
            get
            {
                if (used) return string.Empty;
                switch (kind)
                {
                    case YohakuInteractionKind.Door: return "ОТКРЫТЬ / ЗАКРЫТЬ";
                    case YohakuInteractionKind.Breaker: return "ВКЛЮЧИТЬ АВТОМАТ";
                    case YohakuInteractionKind.Generator: return "ЗАПУСТИТЬ ГЕНЕРАТОР";
                    case YohakuInteractionKind.Radio: return "ПЕРЕДАТЬ СИГНАЛ";
                    case YohakuInteractionKind.Battery: return "ЗАБРАТЬ БАТАРЕЮ";
                    default: return "ВЗАИМОДЕЙСТВОВАТЬ";
                }
            }
        }
        public bool IsAvailable => !used && isActiveAndEnabled;

        private void Awake()
        {
            restRotation = transform.localRotation;
            engagedRotation = restRotation * Quaternion.Euler(-38f, 0f, 0f);
            ResolveDoorReference();
        }

        private void OnValidate()
        {
            if (kind == YohakuInteractionKind.Door)
                ResolveDoorReference();
        }

        private YohakuDoor ResolveDoorReference()
        {
            if (door != null) return door;

            // Imported FBX hierarchies sometimes put the interaction marker and
            // moving mesh on different levels. Search the whole local hierarchy.
            door = GetComponent<YohakuDoor>();
            if (door == null) door = GetComponentInChildren<YohakuDoor>(true);
            if (door == null) door = GetComponentInParent<YohakuDoor>();
            return door;
        }

        private void Update()
        {
            if (kind == YohakuInteractionKind.Breaker && used)
                transform.localRotation = Quaternion.Slerp(transform.localRotation, engagedRotation,
                    1f - Mathf.Exp(-10f * Time.deltaTime));
        }

        public void Configure(YohakuInteractionKind interactionKind, string interactionPrompt,
            int index = -1, YohakuDoor doorMechanism = null)
        {
            kind = interactionKind;
            prompt = interactionPrompt;
            breakerIndex = index;
            door = doorMechanism;
            if (kind == YohakuInteractionKind.Door)
                ResolveDoorReference();
        }

        public bool Interact(YohakuGameDirector director)
        {
            if (!IsAvailable || director == null || director.IsTerminal) return false;

            bool succeeded = false;
            switch (kind)
            {
                case YohakuInteractionKind.Door:
                    YohakuDoor mechanism = ResolveDoorReference();
                    succeeded = mechanism != null && mechanism.Toggle(director);
                    if (mechanism == null && director != null)
                        director.ShowStatus("Не найдена механика этой двери. Проверьте Door в Inspector.");
                    break;
                case YohakuInteractionKind.Breaker:
                    succeeded = director.ActivateBreaker(breakerIndex);
                    break;
                case YohakuInteractionKind.Generator:
                    succeeded = director.ActivateGenerator();
                    break;
                case YohakuInteractionKind.Radio:
                    succeeded = director.ActivateRadio();
                    break;
                case YohakuInteractionKind.Battery:
                    succeeded = director.PickupFlashlightBattery();
                    break;
            }

            if (succeeded && kind == YohakuInteractionKind.Battery)
                Destroy(gameObject);
            else if (succeeded && kind != YohakuInteractionKind.Door)
                used = true;
            return succeeded;
        }
    }

    public sealed class YohakuDoor : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] private float openDistance = 1.3f;
        [SerializeField, Min(0.1f)] private float animationSpeed = 3.6f;
        [SerializeField] private bool locked;
        [SerializeField] private Vector3 localSlideDirection = Vector3.left;

        private Vector3 closedPosition;
        private Vector3 openPosition;
        private bool isOpen;
        private bool initialized;

        public bool IsOpen => isOpen;

        private void Awake()
        {
            Initialize();
        }

        private void OnValidate()
        {
            openDistance = Mathf.Max(.1f, openDistance);
            animationSpeed = Mathf.Max(.1f, animationSpeed);
            if (localSlideDirection.sqrMagnitude < .001f)
                localSlideDirection = Vector3.left;
            localSlideDirection.Normalize();
        }

        private void Initialize()
        {
            if (initialized) return;
            closedPosition = transform.localPosition;
            Vector3 direction = localSlideDirection.sqrMagnitude > .001f
                ? localSlideDirection.normalized : Vector3.left;
            openPosition = closedPosition + direction * openDistance;
            initialized = true;
        }

        private void Update()
        {
            if (!initialized) Initialize();
            Vector3 target = isOpen ? openPosition : closedPosition;
            transform.localPosition = Vector3.Lerp(transform.localPosition, target,
                1f - Mathf.Exp(-animationSpeed * Time.deltaTime));
        }

        public bool Toggle(YohakuGameDirector director)
        {
            Initialize();
            if (locked)
            {
                if (director != null) director.ShowStatus("Дверь заперта.");
                return false;
            }
            isOpen = !isOpen;
            return true;
        }

        public void OpenForCreature()
        {
            Initialize();
            if (!locked) isOpen = true;
        }

        public void SetLocked(bool value)
        {
            locked = value;
        }
    }
}
