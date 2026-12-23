using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MidnightPump
{
    public class StoreItem : MonoBehaviour
    {
        public string Sku;
        public string ItemName;
        public float Price;
        public bool Scanned;

        public static StoreItem Spawn(ItemDef def, Vector3 position, Transform parent)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Item " + def.name;
            go.transform.SetParent(parent, true);
            go.transform.position = position;
            go.transform.localScale = new Vector3(0.09f, 0.12f, 0.07f);
            Color color = Color.gray;
            ColorUtility.TryParseHtmlString(def.color, out color);
            go.GetComponent<Renderer>().sharedMaterial = MaterialUtil.Lit(color);
            var item = go.AddComponent<StoreItem>();
            item.Sku = def.sku;
            item.ItemName = def.name;
            item.Price = def.price;
            var grab = go.AddComponent<Grabbable>();
            grab.DisplayName = def.name;
            var body = go.GetComponent<Rigidbody>();
            body.isKinematic = true;

            var label = new GameObject("Barcode");
            label.transform.SetParent(go.transform, false);
            label.transform.localPosition = new Vector3(0f, 0f, -0.52f);
            label.transform.localScale = Vector3.one * 0.02f;
            var canvas = label.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var rt = label.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(80f, 24f);
            UiFactory.AddText(label.transform, "Sku", def.sku, 14, TextAlignmentOptions.Center, Color.black);
            return item;
        }
    }

    public class IdCard : MonoBehaviour
    {
        public IdCardData Data;
        TextMeshProUGUI _body;

        public static IdCard Spawn(IdCardData data, Vector3 position, Transform parent)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "ID Card";
            go.transform.SetParent(parent, true);
            go.transform.position = position;
            go.transform.localScale = new Vector3(0.12f, 0.002f, 0.078f);
            go.GetComponent<Renderer>().sharedMaterial = MaterialUtil.Lit(new Color(0.86f, 0.88f, 0.82f));
            var card = go.AddComponent<IdCard>();
            card.Data = data;
            var grab = go.AddComponent<Grabbable>();
            grab.DisplayName = "ID Card";
            go.GetComponent<Rigidbody>().isKinematic = true;

            var canvasGo = new GameObject("ID Canvas");
            canvasGo.transform.SetParent(go.transform, false);
            canvasGo.transform.localPosition = new Vector3(0f, 0.6f, 0f);
            canvasGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            canvasGo.transform.localScale = Vector3.one * 0.012f;
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvasGo.GetComponent<RectTransform>().sizeDelta = new Vector2(220f, 140f);
            string seal = !data.HasSeal ? "SEAL: MISSING" : data.SealLooksForged ? "SEAL: IRREGULAR" : "SEAL: VALID";
            string text =
                "MIDNIGHT PUMP ID\n" +
                data.Name + "\n" +
                "DOB " + data.Dob + "\n" +
                "NO " + data.IdNumber + "\n" +
                "EXP " + data.Expires + "\n" +
                data.FurColor + " / " + data.Trait + "\n" +
                seal;
            card._body = UiFactory.AddText(canvasGo.transform, "Body", text, 16, TextAlignmentOptions.TopLeft, new Color(0.08f, 0.1f, 0.12f));
            return card;
        }
    }

    public class BarcodeScanner : MonoBehaviour
    {
        LineRenderer _laser;
        float _beam;
        AudioSource _audio;

        public static BarcodeScanner Create(Vector3 position, Quaternion rotation, Transform parent)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Barcode Scanner";
            go.transform.SetParent(parent, true);
            go.transform.SetPositionAndRotation(position, rotation);
            go.transform.localScale = new Vector3(0.05f, 0.04f, 0.14f);
            go.GetComponent<Renderer>().sharedMaterial = MaterialUtil.Lit(new Color(0.12f, 0.13f, 0.15f));
            var scanner = go.AddComponent<BarcodeScanner>();
            var grab = go.AddComponent<Grabbable>();
            grab.DisplayName = "Scanner";
            grab.OnUsed += _ => scanner.Scan();
            go.GetComponent<Rigidbody>().isKinematic = true;
            scanner._laser = go.AddComponent<LineRenderer>();
            scanner._laser.positionCount = 2;
            scanner._laser.startWidth = 0.004f;
            scanner._laser.endWidth = 0.0015f;
            scanner._laser.material = MaterialUtil.Unlit(new Color(1f, 0.15f, 0.12f, 0.95f));
            scanner._audio = go.AddComponent<AudioSource>();
            scanner._audio.spatialBlend = 0.7f;
            return scanner;
        }

        void Update()
        {
            Vector3 origin = transform.position + transform.forward * 0.08f;
            Vector3 dir = transform.forward;
            _laser.SetPosition(0, origin);
            if (Physics.Raycast(origin, dir, out RaycastHit hit, 1.6f))
                _laser.SetPosition(1, hit.point);
            else
                _laser.SetPosition(1, origin + dir * 1.2f);

            var grab = GetComponent<Grabbable>();
            if (grab != null && grab.IsHeld && (GameSession.Instance?.Player?.TriggerHeld(true) ?? false))
                Scan();
            _beam -= Time.deltaTime;
        }

        public void Scan()
        {
            if (_beam > 0f) return;
            _beam = 0.25f;
            Vector3 origin = transform.position + transform.forward * 0.08f;
            if (!Physics.Raycast(origin, transform.forward, out RaycastHit hit, 1.8f) &&
                !Physics.SphereCast(origin, 0.05f, transform.forward, out hit, 1.8f))
            {
                // Also accept a nearby unscanned item on the counter.
                hit = default;
            }

            StoreItem item = hit.collider != null ? hit.collider.GetComponentInParent<StoreItem>() : null;
            if (item == null)
                item = FindClosestItem(origin, 0.35f);
            if (item == null || item.Scanned) return;

            item.Scanned = true;
            var session = GameSession.Instance;
            if (session == null) return;
            session.Register.Lines.Add(new ScannedLine { Sku = item.Sku, Name = item.ItemName, Price = item.Price });
            session.Register.Subtotal += item.Price;
            session.Counter.ItemsScanned = session.Register.Lines.Count;
            session.Counter.LastScan = item.ItemName;
            session.Register.Status = "Scanned " + item.ItemName;
            session.PublishRegister();
            session.PublishCounter();
            var atmos = FindFirstObjectByType<AtmosphereController>();
            if (_audio != null) _audio.PlayOneShot(atmos != null ? atmos.Beep : ProceduralAudio.Tone("beep", 1400f, 0.08f));
            session.Player?.Pulse(true, 0.45f, 0.06f);
            session.RegisterView?.Refresh();
        }

        static StoreItem FindClosestItem(Vector3 origin, float radius)
        {
            StoreItem best = null;
            float bestDist = radius;
            foreach (var item in FindObjectsByType<StoreItem>(FindObjectsSortMode.None))
            {
                float d = Vector3.Distance(origin, item.transform.position);
                if (d < bestDist)
                {
                    bestDist = d;
                    best = item;
                }
            }
            return best;
        }
    }

    public class RosterClipboard : MonoBehaviour
    {
        public List<LocalDef> Locals;
        int _index;
        TextMeshProUGUI _page;
        TextMeshProUGUI _label;

        public static RosterClipboard Create(Vector3 position, Quaternion rotation, Transform parent, List<LocalDef> locals)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Shift Roster";
            go.transform.SetParent(parent, true);
            go.transform.SetPositionAndRotation(position, rotation);
            go.transform.localScale = new Vector3(0.22f, 0.015f, 0.30f);
            go.GetComponent<Renderer>().sharedMaterial = MaterialUtil.Lit(new Color(0.55f, 0.42f, 0.28f));
            var roster = go.AddComponent<RosterClipboard>();
            roster.Locals = locals;
            var grab = go.AddComponent<Grabbable>();
            grab.DisplayName = "Roster";
            go.GetComponent<Rigidbody>().isKinematic = true;

            var canvas = UiFactory.CreateWorldCanvas("Roster Page", go.transform, new Vector2(420f, 560f), 0.20f);
            canvas.transform.localPosition = new Vector3(0f, 0.7f, 0f);
            canvas.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            roster._page = UiFactory.AddText(canvas.transform, "Page", "", 22, TextAlignmentOptions.TopLeft, Color.white);
            UiFactory.Stretch(roster._page.rectTransform, Vector2.zero, Vector2.one, new Vector2(16f, 70f), new Vector2(-16f, -16f));

            var prev = UiFactory.AddButton(canvas.transform, "Prev", "Prev", new Vector2(-90f, -240f), new Vector2(120f, 48f), new Color(0.2f, 0.25f, 0.32f));
            var next = UiFactory.AddButton(canvas.transform, "Next", "Next", new Vector2(90f, -240f), new Vector2(120f, 48f), new Color(0.2f, 0.25f, 0.32f));
            prev.onClick.AddListener(roster.Prev);
            next.onClick.AddListener(roster.Next);
            roster._label = roster._page;
            roster.Show();
            grab.OnUsed += _ => roster.Next();
            return roster;
        }

        public void Next()
        {
            if (Locals == null || Locals.Count == 0) return;
            _index = (_index + 1) % Locals.Count;
            Show();
        }

        public void Prev()
        {
            if (Locals == null || Locals.Count == 0) return;
            _index = (_index - 1 + Locals.Count) % Locals.Count;
            Show();
        }

        void Show()
        {
            if (_page == null || Locals == null || Locals.Count == 0) return;
            LocalDef local = Locals[_index];
            _page.text =
                "SHIFT ROSTER\n" +
                (_index + 1) + " / " + Locals.Count + "\n\n" +
                local.name + "\n" +
                "ID " + local.idNumber + "\n" +
                "DOB " + local.dob + "\n" +
                "EXP " + local.expires + "\n" +
                "Fur " + local.furColor + "\n" +
                "Trait " + local.trait + "\n\n" +
                "Cross-check every card\nbefore you approve a sale.";
        }
    }

    public class CashRegister : MonoBehaviour
    {
        TextMeshProUGUI _display;
        Transform _drawer;
        Vector3 _drawerClosed;
        Vector3 _drawerOpen;
        AudioSource _audio;

        public static CashRegister Create(StationAnchors anchors, Transform parent)
        {
            var root = new GameObject("Cash Register");
            root.transform.SetParent(parent, false);
            Vector3 pos = anchors.RegisterRight.center;
            pos.y = anchors.CounterTopY + 0.12f;
            root.transform.position = pos;
            root.transform.rotation = Quaternion.LookRotation(-anchors.Forward, Vector3.up);

            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "Register Body";
            body.transform.SetParent(root.transform, false);
            body.transform.localScale = new Vector3(0.34f, 0.18f, 0.26f);
            body.GetComponent<Renderer>().sharedMaterial = MaterialUtil.Lit(new Color(0.12f, 0.13f, 0.15f));

            var register = root.AddComponent<CashRegister>();
            register._audio = root.AddComponent<AudioSource>();
            register._audio.spatialBlend = 0.5f;

            var canvas = UiFactory.CreateWorldCanvas("Register Display", root.transform, new Vector2(520f, 360f), 0.32f);
            canvas.transform.localPosition = new Vector3(0f, 0.16f, -0.02f);
            canvas.transform.localRotation = Quaternion.Euler(-18f, 0f, 0f);
            register._display = UiFactory.AddText(canvas.transform, "Display", "MIDNIGHT PUMP", 22, TextAlignmentOptions.TopLeft, new Color(0.7f, 1f, 0.75f));
            UiFactory.Stretch(register._display.rectTransform, Vector2.zero, Vector2.one, new Vector2(14f, 78f), new Vector2(-14f, -12f));

            AddKey(canvas.transform, "Approve", "Approve", new Vector2(-150f, -145f), new Color(0.16f, 0.45f, 0.28f), () => register.Approve());
            AddKey(canvas.transform, "Deny", "Deny", new Vector2(0f, -145f), new Color(0.5f, 0.18f, 0.16f), () => register.Deny());
            AddKey(canvas.transform, "Clear", "Clear", new Vector2(150f, -145f), new Color(0.25f, 0.28f, 0.34f), () => register.ClearSale());

            var drawer = GameObject.CreatePrimitive(PrimitiveType.Cube);
            drawer.name = "Cash Drawer";
            drawer.transform.SetParent(root.transform, false);
            drawer.transform.localPosition = new Vector3(0f, -0.08f, 0.02f);
            drawer.transform.localScale = new Vector3(0.32f, 0.05f, 0.22f);
            drawer.GetComponent<Renderer>().sharedMaterial = MaterialUtil.Lit(new Color(0.18f, 0.16f, 0.12f));
            register._drawer = drawer.transform;
            register._drawerClosed = drawer.transform.localPosition;
            register._drawerOpen = register._drawerClosed + new Vector3(0f, 0f, -0.16f);

            var drawerButton = drawer.AddComponent<WorldButton>();
            drawerButton.Clicked = () => register.ToggleDrawer();

            GameSession.Instance.RegisterView = register;
            register.Refresh();
            return register;
        }

        void Update()
        {
            if (_drawer == null || GameSession.Instance == null) return;
            Vector3 target = GameSession.Instance.Register.DrawerOpen ? _drawerOpen : _drawerClosed;
            _drawer.localPosition = Vector3.Lerp(_drawer.localPosition, target, Time.deltaTime * 8f);
        }

        public void Refresh()
        {
            if (_display == null || GameSession.Instance == null) return;
            var session = GameSession.Instance;
            var sb = new StringBuilder();
            sb.AppendLine("MIDNIGHT PUMP");
            sb.AppendLine(session.Shift.ClockLabel + "   $" + session.Shift.Earnings.ToString("0.00"));
            sb.AppendLine("Strikes " + session.Shift.Strikes + "/3");
            sb.AppendLine(session.Register.Status);
            sb.AppendLine("----------------");
            if (session.Register.Lines.Count == 0) sb.AppendLine("No items scanned");
            foreach (var line in session.Register.Lines)
                sb.AppendLine(line.Name + "  $" + line.Price.ToString("0.00"));
            sb.AppendLine("----------------");
            sb.AppendLine("TOTAL  $" + session.Register.Subtotal.ToString("0.00"));
            if (session.Customer != null)
                sb.AppendLine(session.Customer.DisplayName);
            _display.text = sb.ToString();
        }

        public void Approve()
        {
            GameSession.Instance?.Customers?.ApproveCurrent();
            Refresh();
        }

        public void Deny()
        {
            GameSession.Instance?.Customers?.DenyCurrent();
            Refresh();
        }

        public void ClearSale()
        {
            var session = GameSession.Instance;
            if (session == null) return;
            session.Register.Lines.Clear();
            session.Register.Subtotal = 0f;
            session.Counter.ItemsScanned = 0;
            session.Register.Status = "Sale cleared";
            session.PublishRegister();
            session.PublishCounter();
            foreach (var item in FindObjectsByType<StoreItem>(FindObjectsSortMode.None))
                item.Scanned = false;
            Refresh();
        }

        public void OpenDrawer()
        {
            var session = GameSession.Instance;
            if (session == null) return;
            session.Register.DrawerOpen = true;
            session.PublishRegister();
            var atmos = FindFirstObjectByType<AtmosphereController>();
            if (_audio != null) _audio.PlayOneShot(atmos != null ? atmos.Cash : ProceduralAudio.Tone("cash", 880f, 0.2f));
        }

        public void CloseDrawer()
        {
            if (GameSession.Instance == null) return;
            GameSession.Instance.Register.DrawerOpen = false;
            GameSession.Instance.PublishRegister();
        }

        void ToggleDrawer()
        {
            if (GameSession.Instance == null) return;
            if (GameSession.Instance.Register.DrawerOpen) CloseDrawer();
            else OpenDrawer();
        }

        static void AddKey(Transform parent, string name, string label, Vector2 pos, Color color, UnityEngine.Events.UnityAction action)
        {
            var button = UiFactory.AddButton(parent, name, label, pos, new Vector2(130f, 46f), color);
            button.onClick.AddListener(action);
        }
    }
}
