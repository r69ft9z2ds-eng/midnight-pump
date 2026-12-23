using System.Collections.Generic;
using UnityEngine;

namespace MidnightPump
{
    public class HandgunController : MonoBehaviour
    {
        public Transform Muzzle;
        public int MagazineSize = 10;
        public int Ammo;
        public int Reserve = 20;

        Transform _slide;
        Transform _trigger;
        Transform _magazine;
        readonly List<Transform> _shells = new List<Transform>();
        Vector3 _slideRest;
        Quaternion _triggerRest;
        float _blowback;
        float _cooldown;
        bool _triggerHeldVisual;
        AudioSource _audio;

        public void Configure(GameObject gunRoot)
        {
            DisableBakedAnimation(gunRoot);
            FitScale(gunRoot);
            _slide = GorillaAvatar.FindBone(gunRoot.transform, "Slide");
            _trigger = GorillaAvatar.FindBone(gunRoot.transform, "polySurface3");
            _magazine = GorillaAvatar.FindBone(gunRoot.transform, "Magazine");
            Transform gun = GorillaAvatar.FindBone(gunRoot.transform, "Gun") ?? gunRoot.transform;
            for (int i = 0; i <= 9; i++)
            {
                string name = i == 0 ? "Gating_Shell" : "Gating_Shell" + i;
                Transform shell = GorillaAvatar.FindBone(gunRoot.transform, name);
                if (shell != null)
                {
                    shell.gameObject.SetActive(false);
                    _shells.Add(shell);
                }
            }

            if (_slide != null) _slideRest = _slide.localPosition;
            if (_trigger != null) _triggerRest = _trigger.localRotation;

            Muzzle = new GameObject("Muzzle").transform;
            Muzzle.SetParent(gun, false);
            Muzzle.localPosition = new Vector3(0f, 0.04f, 0.16f);
            Muzzle.localRotation = Quaternion.identity;

            Ammo = MagazineSize;
            _audio = gameObject.AddComponent<AudioSource>();
            _audio.spatialBlend = 0.6f;
            _audio.playOnAwake = false;

            var grab = GetComponent<Grabbable>() ?? gameObject.AddComponent<Grabbable>();
            grab.DisplayName = "Handgun";
            grab.OnUsed += _ => TryFire();

            EnsureCollider(gunRoot);
        }

        void Update()
        {
            _cooldown -= Time.deltaTime;
            _blowback = Mathf.MoveTowards(_blowback, 0f, Time.deltaTime * 8f);
            if (_slide != null)
                _slide.localPosition = _slideRest + Vector3.back * (_blowback * 0.035f);
            if (_trigger != null)
            {
                float pull = _triggerHeldVisual ? 18f : 0f;
                _trigger.localRotation = _triggerRest * Quaternion.Euler(pull, 0f, 0f);
                _triggerHeldVisual = false;
            }
        }

        public void TryFire()
        {
            _triggerHeldVisual = true;
            if (_cooldown > 0f) return;
            if (Ammo <= 0)
            {
                Play(ProceduralAudio.Tone("dry", 220f, 0.05f, 0.2f, 20f));
                return;
            }

            Ammo--;
            _cooldown = 0.22f;
            _blowback = 1f;
            EjectShell();
            Flash();
            Play(FindAtmosphere()?.Gunshot ?? ProceduralAudio.NoiseBurst("shot", 0.25f, 0.65f));
            GameSession.Instance?.Player?.Pulse(true, 0.9f, 0.12f);

            Vector3 origin = Muzzle != null ? Muzzle.position : transform.position;
            Vector3 dir = Muzzle != null ? Muzzle.forward : transform.forward;
            if (Physics.Raycast(origin, dir, out RaycastHit hit, 18f))
            {
                var npc = hit.collider.GetComponentInParent<NpcCustomer>();
                if (npc != null) npc.ReceiveShot();
            }
        }

        public void Reload()
        {
            if (Reserve <= 0 || Ammo >= MagazineSize) return;
            int need = MagazineSize - Ammo;
            int take = Mathf.Min(need, Reserve);
            Ammo += take;
            Reserve -= take;
            if (_magazine != null)
                _magazine.localPosition += Vector3.down * 0.01f;
            Play(FindAtmosphere()?.Reload ?? ProceduralAudio.Tone("reload", 400f, 0.1f, 0.25f, 12f));
            GameSession.Instance?.Player?.Pulse(true, 0.4f, 0.08f);
        }

        void EjectShell()
        {
            if (_shells.Count == 0) return;
            Transform source = _shells[(MagazineSize - Ammo) % _shells.Count];
            var visual = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            visual.name = "Ejected Shell";
            visual.transform.position = (_slide != null ? _slide.position : transform.position) + transform.right * 0.04f;
            visual.transform.rotation = transform.rotation * Quaternion.Euler(0f, 0f, 90f);
            visual.transform.localScale = new Vector3(0.012f, 0.018f, 0.012f);
            visual.GetComponent<Renderer>().sharedMaterial = MaterialUtil.Lit(new Color(0.72f, 0.58f, 0.22f));
            var body = visual.AddComponent<Rigidbody>();
            body.mass = 0.02f;
            body.linearVelocity = transform.right * 1.6f + Vector3.up * 1.1f + transform.forward * 0.2f;
            Destroy(visual, 4f);
            source.gameObject.SetActive(false);
        }

        void Flash()
        {
            var flash = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            flash.name = "Muzzle Flash";
            flash.transform.position = Muzzle != null ? Muzzle.position : transform.position;
            flash.transform.localScale = Vector3.one * 0.06f;
            Destroy(flash.GetComponent<Collider>());
            flash.GetComponent<Renderer>().sharedMaterial = MaterialUtil.Unlit(new Color(1f, 0.82f, 0.35f));
            var light = flash.AddComponent<Light>();
            light.color = new Color(1f, 0.75f, 0.35f);
            light.intensity = 3.5f;
            light.range = 2.5f;
            Destroy(flash, 0.05f);
        }

        void Play(AudioClip clip)
        {
            if (_audio != null && clip != null) _audio.PlayOneShot(clip);
        }

        static AtmosphereController FindAtmosphere()
        {
            return FindFirstObjectByType<AtmosphereController>();
        }

        static void DisableBakedAnimation(GameObject root)
        {
            foreach (var animation in root.GetComponentsInChildren<Animation>(true))
            {
                animation.Stop();
                animation.enabled = false;
            }
            foreach (var animator in root.GetComponentsInChildren<Animator>(true))
                animator.enabled = false;
        }

        static void FitScale(GameObject root)
        {
            var renderers = root.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return;
            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
            float longest = Mathf.Max(bounds.size.x, Mathf.Max(bounds.size.y, bounds.size.z));
            if (longest > 0.55f)
                root.transform.localScale *= 0.30f / longest;
        }

        static void EnsureCollider(GameObject root)
        {
            if (root.GetComponentInChildren<Collider>() != null) return;
            var box = root.AddComponent<BoxCollider>();
            box.size = new Vector3(0.08f, 0.16f, 0.28f);
            box.center = new Vector3(0f, 0.02f, 0.04f);
        }
    }
}
