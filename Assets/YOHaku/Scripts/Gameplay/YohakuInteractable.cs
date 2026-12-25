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
        }

        public bool Interact(YohakuGameDirector director)
        {
            if (!IsAvailable || director == null || director.IsTerminal) return false;

            bool succeeded = false;
            switch (kind)
            {
                case YohakuInteractionKind.Door:
                    if (door == null) door = GetComponent<YohakuDoor>();
                    succeeded = door != null && door.Toggle(director);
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
        [SerializeField] private float slideDistance = 1.65f;
        [SerializeField] private float animationSpeed = 3.2f;
        [SerializeField] private bool locked;
        private Vector3 closedPosition;
        private Vector3 openPosition;
        private bool isOpen;
        private bool initialized;

        public bool IsOpen => isOpen;

        private void Awake()
        {
            Initialize();
        }

        private void Initialize()
        {
            if (initialized) return;
            closedPosition = transform.localPosition;
            // Station doors are sliding panels: they retract to the character's left.
            openPosition = closedPosition + Vector3.left * slideDistance;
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
    }
}