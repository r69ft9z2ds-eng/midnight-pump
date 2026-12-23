using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace MidnightPump
{
    public class Grabbable : MonoBehaviour
    {
        public string DisplayName;
        public bool CanGrab = true;
        public Rigidbody Body;
        public Transform HoldAnchor;
        public System.Action<Grabbable> OnGrabbed;
        public System.Action<Grabbable> OnReleased;
        public System.Action<Grabbable> OnUsed;

        public bool IsHeld { get; private set; }
        public Transform Holder { get; private set; }

        Vector3 _homePos;
        Quaternion _homeRot;
        Transform _homeParent;
        bool _homeKinematic;

        void Awake()
        {
            Body = GetComponent<Rigidbody>();
            if (Body == null) Body = gameObject.AddComponent<Rigidbody>();
            Body.mass = 0.35f;
            Body.interpolation = RigidbodyInterpolation.Interpolate;
            Body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            RememberHome();
            EnsureXrGrab();
        }

        public void RememberHome()
        {
            _homeParent = transform.parent;
            _homePos = transform.localPosition;
            _homeRot = transform.localRotation;
            _homeKinematic = Body != null && Body.isKinematic;
        }

        public void Grab(Transform holder)
        {
            if (!CanGrab || IsHeld) return;
            IsHeld = true;
            Holder = holder;
            if (Body != null)
            {
                Body.isKinematic = true;
                Body.linearVelocity = Vector3.zero;
                Body.angularVelocity = Vector3.zero;
            }
            transform.SetParent(holder, true);
            OnGrabbed?.Invoke(this);
        }

        public void Release(bool returnHome)
        {
            if (!IsHeld) return;
            IsHeld = false;
            Holder = null;
            transform.SetParent(_homeParent, true);
            if (returnHome)
            {
                transform.localPosition = _homePos;
                transform.localRotation = _homeRot;
                if (Body != null) Body.isKinematic = _homeKinematic;
            }
            else if (Body != null)
            {
                Body.isKinematic = false;
            }
            OnReleased?.Invoke(this);
        }

        public void Use()
        {
            OnUsed?.Invoke(this);
        }

        void LateUpdate()
        {
            if (!IsHeld || Holder == null) return;
            transform.position = Holder.position;
            transform.rotation = Holder.rotation;
        }

        void EnsureXrGrab()
        {
            if (GetComponent<XRGrabInteractable>() != null) return;
            var grab = gameObject.AddComponent<XRGrabInteractable>();
            grab.movementType = XRBaseInteractable.MovementType.Kinematic;
            grab.throwOnDetach = false;
            grab.selectEntered.AddListener(_ =>
            {
                IsHeld = true;
                OnGrabbed?.Invoke(this);
            });
            grab.selectExited.AddListener(_ =>
            {
                IsHeld = false;
                OnReleased?.Invoke(this);
            });
            grab.activated.AddListener(_ => OnUsed?.Invoke(this));
        }
    }

    public class InteractionSystem : MonoBehaviour
    {
        public PlayerRig Player;
        Grabbable _held;
        bool _useWasDown;
        LineRenderer _aim;

        public Grabbable Held => _held;

        void Start()
        {
            _aim = gameObject.AddComponent<LineRenderer>();
            _aim.positionCount = 2;
            _aim.startWidth = 0.003f;
            _aim.endWidth = 0.001f;
            _aim.material = MaterialUtil.Unlit(new Color(1f, 0.85f, 0.35f, 0.7f));
        }

        void Update()
        {
            if (Player == null) return;
            Ray ray = Player.AimRay();
            _aim.SetPosition(0, ray.origin);
            _aim.SetPosition(1, ray.origin + ray.direction * 2.4f);

            bool grabHeld = Player.GrabHeld(true) || Player.GrabHeld(false);
            if (_held == null && grabHeld)
                TryGrab(ray);
            else if (_held != null && !grabHeld && !Player.DesktopMode)
                DropHeld(false);
            else if (_held != null && Player.DesktopMode && (Input.GetMouseButtonUp(0) || Input.GetKeyUp(KeyCode.E)))
                DropHeld(false);

            bool useDown = Player.DesktopMode
                ? (Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.E))
                : Player.TriggerHeld(true) || Player.TriggerHeld(false);
            if (useDown && !_useWasDown)
                TryUse(ray);
            _useWasDown = useDown;

            if (_held != null && _held.GetComponent<HandgunController>() != null)
            {
                var gun = _held.GetComponent<HandgunController>();
                if (Player.TriggerHeld(true) || (Player.DesktopMode && Input.GetMouseButton(0)))
                    gun.TryFire();
                if (Input.GetKeyDown(KeyCode.R) || ReloadPressed())
                    gun.Reload();
            }
        }

        void TryGrab(Ray ray)
        {
            if (!Physics.Raycast(ray, out RaycastHit hit, 3.2f)) return;
            var grab = hit.collider.GetComponentInParent<Grabbable>();
            if (grab == null || !grab.CanGrab) return;
            Transform hand = Player.DesktopMode || Player.GrabHeld(true) ? Player.RightHand : Player.LeftHand;
            grab.Grab(hand);
            _held = grab;
            Player.Pulse(true, 0.35f, 0.05f);
        }

        void TryUse(Ray ray)
        {
            if (_held != null)
            {
                _held.Use();
                return;
            }
            if (!Physics.Raycast(ray, out RaycastHit hit, 3.2f)) return;
            var grab = hit.collider.GetComponentInParent<Grabbable>();
            if (grab != null) grab.Use();
            var button = hit.collider.GetComponentInParent<WorldButton>();
            if (button != null) button.Press();
        }

        void DropHeld(bool home)
        {
            if (_held == null) return;
            _held.Release(home || _held.GetComponent<HandgunController>() == null);
            _held = null;
        }

        static bool ReloadPressed()
        {
            var device = UnityEngine.XR.InputDevices.GetDeviceAtXRNode(UnityEngine.XR.XRNode.RightHand);
            return device.TryGetFeatureValue(UnityEngine.XR.CommonUsages.primaryButton, out bool pressed) && pressed;
        }
    }

    public class WorldButton : MonoBehaviour
    {
        public System.Action Clicked;
        public void Press() => Clicked?.Invoke();
    }
}
