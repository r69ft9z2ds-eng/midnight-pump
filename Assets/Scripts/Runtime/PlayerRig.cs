using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace MidnightPump
{
    public class PlayerRig : MonoBehaviour
    {
        public XROrigin Origin;
        public Transform Head;
        public Transform LeftHand;
        public Transform RightHand;
        public Camera Camera;
        public GorillaAvatar Avatar;
        public CharacterController Body;
        public bool DesktopMode;

        StationAnchors _anchors;
        float _yaw;
        float _pitch;
        float _snapCooldown;
        Vector3 _desktopHeadLocal = new Vector3(0f, 1.62f, 0f);

        public static PlayerRig Create(Transform parent, StationAnchors anchors, GameObject gorillaPrefabSource)
        {
            var root = new GameObject("XR Origin");
            root.transform.SetParent(parent, false);
            root.transform.position = anchors.PlayerSpawn;
            root.transform.rotation = Quaternion.LookRotation(anchors.Forward, Vector3.up);

            var rig = root.AddComponent<PlayerRig>();
            rig._anchors = anchors;
            rig.Body = root.AddComponent<CharacterController>();
            rig.Body.height = 1.7f;
            rig.Body.radius = 0.18f;
            rig.Body.center = new Vector3(0f, 0.85f, 0f);
            rig.Body.slopeLimit = 40f;
            rig.Body.stepOffset = 0.2f;

            var offset = new GameObject("Camera Offset");
            offset.transform.SetParent(root.transform, false);

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(offset.transform, false);
            camGo.transform.localPosition = rig._desktopHeadLocal;
            rig.Camera = camGo.AddComponent<Camera>();
            rig.Camera.nearClipPlane = 0.02f;
            rig.Camera.fieldOfView = 70f;
            camGo.AddComponent<AudioListener>();
            rig.Head = camGo.transform;

            rig.LeftHand = CreateHand(offset.transform, "Left Controller", new Vector3(-0.22f, 1.15f, 0.28f));
            rig.RightHand = CreateHand(offset.transform, "Right Controller", new Vector3(0.22f, 1.15f, 0.28f));

            rig.Origin = root.AddComponent<XROrigin>();
            rig.Origin.Camera = rig.Camera;
            rig.Origin.CameraFloorOffsetObject = offset;
            rig.Origin.RequestedTrackingOriginMode = XROrigin.TrackingOriginMode.Floor;

            EnsureInteractionManager();
            AddTrackedPose(camGo, "<XRHMD>/centerEyePosition", "<XRHMD>/centerEyeRotation");
            AddTrackedPose(rig.LeftHand.gameObject, "<XRController>{LeftHand}/devicePosition", "<XRController>{LeftHand}/deviceRotation");
            AddTrackedPose(rig.RightHand.gameObject, "<XRController>{RightHand}/devicePosition", "<XRController>{RightHand}/deviceRotation");
            AddInteractor(rig.LeftHand.gameObject);
            AddInteractor(rig.RightHand.gameObject);

            if (gorillaPrefabSource != null)
            {
                var body = Object.Instantiate(gorillaPrefabSource, root.transform);
                body.name = "Clerk Gorilla";
                body.SetActive(true);
                rig.Avatar = GorillaAvatar.Bind(body, 1.62f, FurPalette.Resolve("umber"));
                rig.Avatar.StandOn(anchors.FloorY);
                body.transform.rotation = root.transform.rotation;
            }

            rig.DesktopMode = !HasHeadset();
            if (rig.DesktopMode)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }

            return rig;
        }

        void Update()
        {
            if (_anchors == null) return;
            DesktopMode = !HasHeadset();
            if (DesktopMode) UpdateDesktop();
            else UpdateXr();
            ClampToCounter();
            DriveAvatar();
            PublishPose();
        }

        void UpdateDesktop()
        {
            if (Cursor.lockState != CursorLockMode.Locked && Input.GetMouseButtonDown(0))
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }

            _yaw += Input.GetAxis("Mouse X") * 2.2f;
            _pitch = Mathf.Clamp(_pitch - Input.GetAxis("Mouse Y") * 2.2f, -80f, 80f);
            transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
            Head.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
            Head.localPosition = _desktopHeadLocal;

            Vector3 input = new Vector3(Input.GetAxisRaw("Horizontal"), 0f, Input.GetAxisRaw("Vertical"));
            Vector3 move = transform.TransformDirection(input.normalized) * 1.7f;
            Body.Move((move + Vector3.down * 2f) * Time.deltaTime);

            // Desktop hands hover in front of the camera.
            LeftHand.position = Head.TransformPoint(new Vector3(-0.18f, -0.22f, 0.42f));
            RightHand.position = Head.TransformPoint(new Vector3(0.18f, -0.22f, 0.42f));
            LeftHand.rotation = Head.rotation;
            RightHand.rotation = Head.rotation;
        }

        void UpdateXr()
        {
            Vector2 stick = ReadStick(XRNode.LeftHand);
            Vector2 turn = ReadStick(XRNode.RightHand);
            Vector3 move = transform.TransformDirection(new Vector3(stick.x, 0f, stick.y)) * 1.55f;
            Body.Move((move + Vector3.down * 2f) * Time.deltaTime);

            _snapCooldown -= Time.deltaTime;
            if (_snapCooldown <= 0f && Mathf.Abs(turn.x) > 0.7f)
            {
                transform.Rotate(0f, Mathf.Sign(turn.x) * 45f, 0f);
                _snapCooldown = 0.28f;
            }
        }

        void ClampToCounter()
        {
            Vector3 head = Head.position;
            Vector3 clamped = _anchors.ClampToClerkZone(head);
            Vector3 delta = clamped - head;
            delta.y = 0f;
            if (delta.sqrMagnitude > 0.00001f)
                transform.position += delta;
        }

        void DriveAvatar()
        {
            if (Avatar == null) return;
            Vector3 flat = Head.position;
            flat.y = _anchors.FloorY;
            Avatar.transform.position = new Vector3(flat.x, Avatar.transform.position.y, flat.z);
            Avatar.StandOn(_anchors.FloorY);
            Vector3 face = Head.forward;
            face.y = 0f;
            if (face.sqrMagnitude > 0.001f)
                Avatar.transform.rotation = Quaternion.LookRotation(face.normalized, Vector3.up);
            Avatar.FollowHead(Head, 0.65f);
            Avatar.SolveArms(LeftHand.position, LeftHand.rotation, RightHand.position, RightHand.rotation);
        }

        void PublishPose()
        {
            if (GameSession.Instance == null) return;
            GameSession.Instance.PublishPose(new PlayerRigPose
            {
                HeadPosition = Head.position,
                HeadRotation = Head.rotation,
                LeftHandPosition = LeftHand.position,
                LeftHandRotation = LeftHand.rotation,
                RightHandPosition = RightHand.position,
                RightHandRotation = RightHand.rotation,
                BodyPosition = transform.position,
                BodyYaw = transform.eulerAngles.y
            });
        }

        public Ray AimRay()
        {
            if (DesktopMode) return new Ray(Head.position, Head.forward);
            return new Ray(RightHand.position, RightHand.forward);
        }

        public bool UsePressed()
        {
            if (DesktopMode) return Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.E);
            return ButtonDown(XRNode.RightHand, UnityEngine.XR.CommonUsages.triggerButton)
                || ButtonDown(XRNode.LeftHand, UnityEngine.XR.CommonUsages.triggerButton);
        }

        public bool GrabHeld(bool right)
        {
            if (DesktopMode) return Input.GetMouseButton(0) || Input.GetKey(KeyCode.E);
            XRNode node = right ? XRNode.RightHand : XRNode.LeftHand;
            return ButtonHeld(node, UnityEngine.XR.CommonUsages.gripButton)
                || ButtonHeld(node, UnityEngine.XR.CommonUsages.triggerButton);
        }

        public bool TriggerHeld(bool right)
        {
            if (DesktopMode) return Input.GetMouseButton(0);
            return Axis(right ? XRNode.RightHand : XRNode.LeftHand, UnityEngine.XR.CommonUsages.trigger) > 0.7f;
        }

        public void Pulse(bool right, float amplitude, float duration)
        {
            var device = InputDevices.GetDeviceAtXRNode(right ? XRNode.RightHand : XRNode.LeftHand);
            if (device.isValid)
                device.SendHapticImpulse(0u, amplitude, duration);
        }

        static Transform CreateHand(Transform parent, string name, Vector3 local)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            var vis = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            vis.name = "Hand Visual";
            vis.transform.SetParent(go.transform, false);
            vis.transform.localScale = Vector3.one * 0.045f;
            Object.Destroy(vis.GetComponent<Collider>());
            var renderer = vis.GetComponent<Renderer>();
            renderer.sharedMaterial = MaterialUtil.Lit(new Color(0.15f, 0.16f, 0.18f));
            return go.transform;
        }

        static void AddTrackedPose(GameObject go, string pos, string rot)
        {
            var driver = go.AddComponent<TrackedPoseDriver>();
            driver.trackingType = TrackedPoseDriver.TrackingType.RotationAndPosition;
            driver.updateType = TrackedPoseDriver.UpdateType.UpdateAndBeforeRender;
            var positionAction = new InputAction("pos", InputActionType.Value, pos);
            var rotationAction = new InputAction("rot", InputActionType.Value, rot);
            positionAction.Enable();
            rotationAction.Enable();
            driver.positionInput = new InputActionProperty(positionAction);
            driver.rotationInput = new InputActionProperty(rotationAction);
        }

        static void AddInteractor(GameObject hand)
        {
            var direct = hand.AddComponent<XRDirectInteractor>();
            direct.attachTransform = hand.transform;
            var ray = hand.AddComponent<XRRayInteractor>();
            ray.attachTransform = hand.transform;
            var line = hand.AddComponent<LineRenderer>();
            line.startWidth = 0.004f;
            line.endWidth = 0.001f;
            line.positionCount = 2;
            line.material = MaterialUtil.Unlit(new Color(0.6f, 0.85f, 1f, 0.8f));
        }

        static void EnsureInteractionManager()
        {
            if (FindFirstObjectByType<XRInteractionManager>() != null) return;
            var go = new GameObject("XR Interaction Manager");
            go.AddComponent<XRInteractionManager>();
        }

        static bool HasHeadset()
        {
            var head = InputDevices.GetDeviceAtXRNode(XRNode.Head);
            return head.isValid && XRSettings.isDeviceActive;
        }

        static Vector2 ReadStick(XRNode node)
        {
            var device = InputDevices.GetDeviceAtXRNode(node);
            if (device.TryGetFeatureValue(UnityEngine.XR.CommonUsages.primary2DAxis, out Vector2 axis))
                return axis;
            return Vector2.zero;
        }

        static bool ButtonDown(XRNode node, InputFeatureUsage<bool> usage)
        {
            var device = InputDevices.GetDeviceAtXRNode(node);
            return device.TryGetFeatureValue(usage, out bool value) && value;
        }

        static bool ButtonHeld(XRNode node, InputFeatureUsage<bool> usage) => ButtonDown(node, usage);

        static float Axis(XRNode node, InputFeatureUsage<float> usage)
        {
            var device = InputDevices.GetDeviceAtXRNode(node);
            return device.TryGetFeatureValue(usage, out float value) ? value : 0f;
        }
    }

    public static class MaterialUtil
    {
        public static Material Lit(Color color)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var mat = new Material(shader);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            return mat;
        }

        public static Material Unlit(Color color)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color") ?? Shader.Find("Sprites/Default");
            var mat = new Material(shader);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            return mat;
        }
    }
}
