using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace MidnightPump
{
    [Serializable]
    public class LocalDef
    {
        public string id;
        public string name;
        public string dob;
        public string idNumber;
        public string expires;
        public string furColor;
        public string trait;
        public string accessory;
        public string greeting;
    }

    [Serializable]
    public class ItemDef
    {
        public string sku;
        public string name;
        public float price;
        public string color;
    }

    [Serializable]
    public class RosterFile
    {
        public LocalDef[] locals;
        public ItemDef[] items;
    }

    public static class RosterDatabase
    {
        public static RosterFile Load()
        {
            TextAsset asset = Resources.Load<TextAsset>("roster");
            if (asset == null)
            {
                Debug.LogError("Midnight Pump roster.json is missing from Resources.");
                return new RosterFile { locals = Array.Empty<LocalDef>(), items = Array.Empty<ItemDef>() };
            }
            return JsonUtility.FromJson<RosterFile>(asset.text);
        }
    }

    public class NpcCustomer : MonoBehaviour
    {
        public NpcCustomerState State;
        public GorillaAvatar Avatar;
        public bool AtCounter;
        public bool Leaving;

        List<Vector3> _path;
        int _index;
        float _phase;
        TextMeshProUGUI _bubble;
        Transform _bubbleRoot;
        bool _served;

        public void Begin(NpcCustomerState state, GorillaAvatar avatar, List<Vector3> path, Transform bubbleParent)
        {
            State = state;
            Avatar = avatar;
            _path = path;
            _index = 0;
            BuildBubble(bubbleParent);
            BuildAccessory();
        }

        void Update()
        {
            if (State == null) return;
            if (State.Hostile)
            {
                Lunge();
                return;
            }
            if (Leaving)
            {
                WalkToward(_path != null && _path.Count > 0 ? _path[0] : transform.position + Vector3.forward, 1.15f);
                if (_path != null && _path.Count > 0 && Vector3.Distance(Flat(transform.position), Flat(_path[0])) < 0.25f)
                    Destroy(gameObject);
                return;
            }
            if (!AtCounter && _path != null && _index < _path.Count)
            {
                WalkToward(_path[_index], 1.05f);
                if (Vector3.Distance(Flat(transform.position), Flat(_path[_index])) < 0.18f)
                {
                    _index++;
                    if (_index >= _path.Count)
                        Arrive();
                }
            }
            else if (AtCounter && Avatar != null)
            {
                Avatar.AnimateWalk(Time.time * 1.4f, State.IsImpostor ? 0.15f : 0.05f);
            }

            if (_bubbleRoot != null && Camera.main != null)
                _bubbleRoot.rotation = Quaternion.LookRotation(_bubbleRoot.position - Camera.main.transform.position);
        }

        void Arrive()
        {
            AtCounter = true;
            FaceCounter();
            if (_bubble != null) _bubble.text = State.Dialogue;
            GameSession.Instance?.Customers?.OnCustomerArrived(this);
            var atmos = FindFirstObjectByType<AtmosphereController>();
            atmos?.Play(atmos.Chime, 0.8f);
        }

        void WalkToward(Vector3 target, float speed)
        {
            Vector3 pos = transform.position;
            Vector3 flatTarget = target;
            flatTarget.y = pos.y;
            Vector3 next = Vector3.MoveTowards(pos, flatTarget, speed * Time.deltaTime);
            transform.position = next;
            Vector3 dir = flatTarget - pos;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir.normalized, Vector3.up), Time.deltaTime * 6f);
            _phase += Time.deltaTime * 7f;
            Avatar?.AnimateWalk(_phase, 1f);
            State.Position = transform.position;
            State.Yaw = transform.eulerAngles.y;
        }

        void Lunge()
        {
            var player = GameSession.Instance?.Player;
            if (player == null) return;
            Vector3 target = player.Head.position;
            target.y = transform.position.y;
            transform.position = Vector3.MoveTowards(transform.position, target, 1.8f * Time.deltaTime);
            _phase += Time.deltaTime * 12f;
            Avatar?.AnimateWalk(_phase, 1.4f);
            if (Vector3.Distance(Flat(transform.position), Flat(player.transform.position)) < 0.55f && !_served)
            {
                _served = true;
                GameSession.Instance.AddStrike("An impostor reached the counter.", 1);
                Leave();
                GameSession.Instance.Customers?.NotifyResolved();
            }
        }

        public void ReceiveShot()
        {
            if (State == null || Leaving) return;
            if (State.IsImpostor)
            {
                State.Verdict = CustomerVerdict.Neutralized;
                GameSession.Instance.Shift.ImpostorsCaught++;
                GameSession.Instance.Register.Status = "Doppelganger neutralized";
                GameSession.Instance.PublishShift();
                GameSession.Instance.PublishRegister();
                Leave();
                GameSession.Instance.Customers?.NotifyResolved();
            }
            else
            {
                GameSession.Instance.Shift.LegitimateShot++;
                GameSession.Instance.AddStrike("You shot a verified local.", 2);
                Leave();
                GameSession.Instance.Customers?.NotifyResolved();
            }
        }

        public void Leave()
        {
            Leaving = true;
            AtCounter = false;
            if (_bubble != null) _bubble.text = "";
        }

        public void BecomeHostile(string line)
        {
            State.Hostile = true;
            if (_bubble != null) _bubble.text = line;
        }

        void FaceCounter()
        {
            var anchors = GameSession.Instance?.Anchors;
            if (anchors == null) return;
            Vector3 look = anchors.PlayerSpawn - transform.position;
            look.y = 0f;
            if (look.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.LookRotation(look.normalized, Vector3.up);
        }

        void BuildBubble(Transform parent)
        {
            var canvas = UiFactory.CreateWorldCanvas("Dialogue", transform, new Vector2(420f, 140f), 0.55f);
            _bubbleRoot = canvas.transform;
            _bubbleRoot.localPosition = new Vector3(0f, 1.85f, 0f);
            _bubble = UiFactory.AddText(canvas.transform, "Line", "", 26, TextAlignmentOptions.Center, Color.white);
        }

        void BuildAccessory()
        {
            if (Avatar == null || Avatar.Head == null || State == null) return;
            string accessory = State.Accessory ?? "";
            PrimitiveType type = PrimitiveType.Cube;
            Vector3 scale = new Vector3(0.16f, 0.05f, 0.16f);
            Vector3 offset = new Vector3(0f, 0.12f, 0f);
            Color color = new Color(0.7f, 0.15f, 0.15f);
            switch (accessory)
            {
                case "glasses":
                    type = PrimitiveType.Cube;
                    scale = new Vector3(0.16f, 0.03f, 0.04f);
                    offset = new Vector3(0f, 0.04f, 0.08f);
                    color = new Color(0.1f, 0.1f, 0.12f);
                    break;
                case "cap":
                case "beanie":
                    type = PrimitiveType.Sphere;
                    scale = new Vector3(0.18f, 0.08f, 0.18f);
                    color = accessory == "beanie" ? Color.black : new Color(0.7f, 0.12f, 0.12f);
                    break;
                case "scarf":
                    offset = new Vector3(0f, -0.12f, 0.02f);
                    scale = new Vector3(0.18f, 0.05f, 0.12f);
                    color = new Color(0.15f, 0.45f, 0.22f);
                    break;
                case "vest":
                    if (Avatar.Torso != null)
                    {
                        var vest = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        vest.name = "Vest";
                        vest.transform.SetParent(Avatar.Torso, false);
                        vest.transform.localPosition = new Vector3(0f, 0.02f, 0.04f);
                        vest.transform.localScale = new Vector3(0.22f, 0.16f, 0.08f);
                        vest.GetComponent<Renderer>().sharedMaterial = MaterialUtil.Lit(new Color(0.15f, 0.25f, 0.55f));
                        Destroy(vest.GetComponent<Collider>());
                    }
                    SpawnBadge();
                    return;
                default:
                    SpawnBadge();
                    return;
            }

            var go = GameObject.CreatePrimitive(type);
            go.name = "Accessory";
            go.transform.SetParent(Avatar.Head, false);
            go.transform.localPosition = offset;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = MaterialUtil.Lit(color);
            Destroy(go.GetComponent<Collider>());
            SpawnBadge();
        }

        void SpawnBadge()
        {
            if (Avatar?.Torso == null || State == null) return;
            var badge = GameObject.CreatePrimitive(PrimitiveType.Cube);
            badge.name = "Name Badge";
            badge.transform.SetParent(Avatar.Torso, false);
            badge.transform.localPosition = new Vector3(0.06f, 0.04f, 0.08f);
            badge.transform.localScale = new Vector3(0.08f, 0.03f, 0.01f);
            badge.GetComponent<Renderer>().sharedMaterial = MaterialUtil.Lit(Color.white);
            Destroy(badge.GetComponent<Collider>());
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
    }

    public class CustomerDirector : MonoBehaviour
    {
        public GameObject GorillaTemplate;
        public RosterFile Roster;
        public StationAnchors Anchors;

        NpcCustomer _current;
        float _nextSpawn;
        int _visit;
        Transform _propRoot;
        readonly List<GameObject> _props = new List<GameObject>();

        public NpcCustomer Current => _current;

        public void Configure(GameObject gorillaTemplate, RosterFile roster, StationAnchors anchors)
        {
            GorillaTemplate = gorillaTemplate;
            Roster = roster;
            Anchors = anchors;
            _propRoot = new GameObject("Counter Props").transform;
            _propRoot.SetParent(transform, false);
            GameSession.Instance.Customers = this;
        }

        public void BeginShift()
        {
            ClearProps();
            if (_current != null) Destroy(_current.gameObject);
            _current = null;
            _nextSpawn = Time.time + 2.5f;
            _visit = 0;
        }

        void Update()
        {
            var session = GameSession.Instance;
            if (session == null || session.Shift.Phase != ShiftPhase.Playing) return;
            if (_current == null && Time.time >= _nextSpawn)
                SpawnNext();
        }

        void SpawnNext()
        {
            if (Roster == null || Roster.locals == null || Roster.locals.Length == 0 || GorillaTemplate == null) return;
            _visit++;
            LocalDef local = Roster.locals[UnityEngine.Random.Range(0, Roster.locals.Length)];
            bool impostor = UnityEngine.Random.value < 0.45f;
            NpcCustomerState state = BuildVisit(local, impostor);

            var body = Instantiate(GorillaTemplate, Anchors.DoorOutside, Quaternion.LookRotation(Anchors.Forward, Vector3.up));
            body.name = "Customer " + state.DisplayName;
            body.SetActive(true);
            var avatar = GorillaAvatar.Bind(body, 1.58f, FurPalette.Resolve(state.FurColor));
            avatar.StandOn(Anchors.FloorY);

            var npc = body.AddComponent<NpcCustomer>();
            var capsule = body.AddComponent<CapsuleCollider>();
            capsule.height = 1.5f;
            capsule.radius = 0.22f;
            capsule.center = new Vector3(0f, 0.75f, 0f);
            npc.Begin(state, avatar, Anchors.CustomerPath, body.transform);
            _current = npc;

            sessionPublish(state);
        }

        void sessionPublish(NpcCustomerState state)
        {
            var session = GameSession.Instance;
            session.Customer = state;
            session.Counter = new CounterState { ActiveCustomerId = state.VisitId };
            session.Register.Status = "Customer approaching";
            session.PublishCustomer();
            session.PublishCounter();
            session.PublishRegister();
            session.RegisterView?.Refresh();
        }

        public void OnCustomerArrived(NpcCustomer npc)
        {
            if (npc != _current) return;
            PresentCounterProps(npc.State);
            var session = GameSession.Instance;
            session.Counter.IdPresented = true;
            session.Counter.ItemsPlaced = true;
            session.Counter.ItemsExpected = npc.State.ItemSkus.Count;
            session.Register.Status = "Check ID, scan items, then approve or deny";
            session.PublishCounter();
            session.PublishRegister();
            session.RegisterView?.Refresh();
        }

        void PresentCounterProps(NpcCustomerState state)
        {
            ClearProps();
            Vector3 idPos = Anchors.CounterTopCenter + Anchors.Right * -0.15f + Vector3.up * 0.02f - Anchors.Forward * 0.05f;
            var card = IdCard.Spawn(state.Id, idPos, _propRoot);
            card.transform.rotation = Quaternion.LookRotation(Anchors.Forward, Vector3.up) * Quaternion.Euler(90f, 0f, 0f);
            _props.Add(card.gameObject);

            for (int i = 0; i < state.ItemSkus.Count; i++)
            {
                ItemDef def = FindItem(state.ItemSkus[i]);
                if (def == null) continue;
                Vector3 pos = Anchors.CounterTopCenter + Anchors.Right * (0.25f + i * 0.14f) + Vector3.up * 0.07f;
                var item = StoreItem.Spawn(def, pos, _propRoot);
                _props.Add(item.gameObject);
            }
        }

        public void ApproveCurrent()
        {
            var session = GameSession.Instance;
            if (session == null || _current == null || !_current.AtCounter) return;
            if (session.Counter.ItemsScanned < session.Counter.ItemsExpected)
            {
                session.Register.Status = "Scan every item before approving";
                session.PublishRegister();
                return;
            }

            bool impostor = _current.State.IsImpostor;
            _current.State.Verdict = CustomerVerdict.Approved;
            if (impostor)
            {
                session.AddStrike("You approved a doppelganger.", 1);
                _current.BecomeHostile("You should have checked the roster.");
            }
            else
            {
                session.Shift.CustomersServed++;
                session.AddEarnings(session.Register.Subtotal);
                session.RegisterView?.OpenDrawer();
                session.Register.Status = "Sale complete";
                _current.Leave();
                FinishVisit();
            }
            session.PublishCustomer();
            session.RegisterView?.Refresh();
        }

        public void DenyCurrent()
        {
            var session = GameSession.Instance;
            if (session == null || _current == null || !_current.AtCounter) return;
            _current.State.Verdict = CustomerVerdict.Denied;
            if (_current.State.IsImpostor)
            {
                session.Shift.ImpostorsCaught++;
                session.Shift.CustomersServed++;
                session.Register.Status = "Impostor denied";
                if (UnityEngine.Random.value < 0.55f)
                    _current.BecomeHostile("You can't refuse me.");
                else
                {
                    _current.Leave();
                    FinishVisit();
                }
            }
            else
            {
                session.AddStrike("You denied a verified local.", 1);
                _current.Leave();
                FinishVisit();
            }
            session.PublishShift();
            session.PublishCustomer();
            session.RegisterView?.Refresh();
        }

        public void NotifyResolved()
        {
            FinishVisit();
        }

        bool _finishing;

        void FinishVisit()
        {
            if (_finishing) return;
            _finishing = true;
            ClearProps();
            var session = GameSession.Instance;
            session.Register.Lines.Clear();
            session.Register.Subtotal = 0f;
            session.Register.DrawerOpen = false;
            session.Counter = new CounterState();
            session.Customer = null;
            session.PublishAll();
            _current = null;
            _nextSpawn = Time.time + UnityEngine.Random.Range(4f, 7f);
            _finishing = false;
        }

        void LateUpdate()
        {
            if (_current != null && _current.Leaving && !_current.State.Hostile && GameSession.Instance?.Customer != null
                && GameSession.Instance.Customer.Verdict != CustomerVerdict.Pending)
            {
                // Hostile customers finish their visit after leaving or being neutralized.
            }
            if (_current != null && (_current.Leaving || _current.State.Verdict == CustomerVerdict.Neutralized) && !_current.State.Hostile)
            {
                if (GameSession.Instance != null && GameSession.Instance.Customer != null && GameSession.Instance.Register.Status != "Sale complete" && GameSession.Instance.Register.Status != "Impostor denied" && GameSession.Instance.Register.Status != "Doppelganger neutralized")
                {
                    // wait until leave animation starts from a resolved verdict
                }
            }
            if (_current != null && _current.Leaving && Vector3.Distance(_current.transform.position, Anchors.CustomerStop) > 0.4f
                && GameSession.Instance != null && GameSession.Instance.Customer != null
                && GameSession.Instance.Customer.Verdict != CustomerVerdict.Pending
                && !_current.State.Hostile)
            {
                // props already cleared by FinishVisit for normal resolutions
            }
            if (_current != null && _current.State.Hostile && _current.Leaving)
                FinishVisit();
        }

        NpcCustomerState BuildVisit(LocalDef local, bool impostor)
        {
            var state = new NpcCustomerState
            {
                VisitId = "V" + _visit,
                RosterId = local.id,
                DisplayName = local.name,
                IsImpostor = impostor,
                FurColor = local.furColor,
                Trait = local.trait,
                Accessory = local.accessory,
                Dialogue = local.greeting,
                Id = new IdCardData
                {
                    Name = local.name,
                    Dob = local.dob,
                    IdNumber = local.idNumber,
                    Expires = local.expires,
                    FurColor = local.furColor,
                    Trait = local.trait,
                    HasSeal = true,
                    SealLooksForged = false
                }
            };

            int itemCount = UnityEngine.Random.Range(1, 4);
            for (int i = 0; i < itemCount; i++)
            {
                ItemDef item = Roster.items[UnityEngine.Random.Range(0, Roster.items.Length)];
                if (!state.ItemSkus.Contains(item.sku))
                    state.ItemSkus.Add(item.sku);
            }

            if (!impostor) return state;

            DiscrepancyKind kind = (DiscrepancyKind)UnityEngine.Random.Range(1, 9);
            state.Discrepancy = kind;
            switch (kind)
            {
                case DiscrepancyKind.ExpiredId:
                    state.Id.Expires = "2024-01-09";
                    state.Dialogue = "It's fine. The date is just a suggestion.";
                    break;
                case DiscrepancyKind.MismatchedIdNumber:
                    state.Id.IdNumber = "MP-000" + UnityEngine.Random.Range(100, 999);
                    break;
                case DiscrepancyKind.MismatchedDob:
                    state.Id.Dob = "1962-02-02";
                    break;
                case DiscrepancyKind.MisspelledName:
                    state.Id.Name = Misspell(local.name);
                    state.DisplayName = state.Id.Name;
                    break;
                case DiscrepancyKind.MissingSeal:
                    state.Id.HasSeal = false;
                    break;
                case DiscrepancyKind.ForgedSeal:
                    state.Id.SealLooksForged = true;
                    state.Dialogue = "Don't stare at the seal. It's real enough.";
                    break;
                case DiscrepancyKind.FurMismatch:
                    state.FurColor = local.furColor == "Charcoal" ? "Honey" : "Charcoal";
                    state.Id.FurColor = local.furColor;
                    break;
                case DiscrepancyKind.TraitMismatch:
                    state.Accessory = local.accessory == "glasses" ? "cap" : "glasses";
                    state.Trait = "Something borrowed";
                    state.Dialogue = "The roster is wrong, not me.";
                    break;
                default:
                    state.Discrepancy = DiscrepancyKind.SuspiciousDialogue;
                    state.Dialogue = "I have always lived here. You just don't remember my face.";
                    break;
            }
            return state;
        }

        ItemDef FindItem(string sku)
        {
            foreach (var item in Roster.items)
                if (item.sku == sku) return item;
            return null;
        }

        void ClearProps()
        {
            foreach (var prop in _props)
                if (prop != null) Destroy(prop);
            _props.Clear();
        }

        static string Misspell(string name)
        {
            if (string.IsNullOrEmpty(name) || name.Length < 3) return name + "e";
            char[] chars = name.ToCharArray();
            chars[1] = chars[1] == 'a' ? 'e' : 'a';
            return new string(chars);
        }
    }
}
