using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MidnightPump
{
    public class MainMenuController : MonoBehaviour
    {
        Canvas _menu;
        Canvas _summary;
        TextMeshProUGUI _summaryText;
        StationAnchors _anchors;

        public static MainMenuController Create(StationAnchors anchors, Transform parent)
        {
            var root = new GameObject("Main Menu");
            root.transform.SetParent(parent, false);
            var menu = root.AddComponent<MainMenuController>();
            menu._anchors = anchors;
            menu.Build();
            return menu;
        }

        void Build()
        {
            UiFactory.EnsureEventSystem();

            // Mockup layout: title top-centre, Play mid-left, register already on the right.
            _menu = UiFactory.CreateWorldCanvas("Midnight Pump Menu", transform, new Vector2(900f, 620f), 1.15f);
            _menu.transform.position = _anchors.MenuCenter;
            _menu.transform.rotation = Quaternion.LookRotation(_anchors.Forward, Vector3.up);
            var menuBg = _menu.GetComponent<Image>();
            menuBg.color = new Color(0.02f, 0.03f, 0.05f, 0.18f);

            var title = UiFactory.AddButton(_menu.transform, "Title", "Midnight Pump", new Vector2(40f, 190f), new Vector2(620f, 140f), new Color(0.92f, 0.93f, 0.95f, 0.92f));
            var titleLabel = title.GetComponentInChildren<TextMeshProUGUI>();
            titleLabel.color = new Color(0.08f, 0.08f, 0.1f);
            titleLabel.fontSize = 54;
            title.interactable = false;

            var play = UiFactory.AddButton(_menu.transform, "Play", "Play", new Vector2(-250f, -20f), new Vector2(180f, 110f), new Color(0.95f, 0.95f, 0.97f, 0.94f));
            var playLabel = play.GetComponentInChildren<TextMeshProUGUI>();
            playLabel.color = new Color(0.08f, 0.08f, 0.1f);
            playLabel.fontSize = 42;
            play.onClick.AddListener(StartShift);

            var hint = UiFactory.AddText(_menu.transform, "Hint", "Desktop: WASD move, mouse look, click / E grab and use", 22, TextAlignmentOptions.Center, Color.white);
            UiFactory.Stretch(hint.rectTransform, new Vector2(0.1f, 0.02f), new Vector2(0.9f, 0.16f), Vector2.zero, Vector2.zero);

            _summary = UiFactory.CreateWorldCanvas("Shift Summary", transform, new Vector2(720f, 480f), 0.9f);
            _summary.transform.position = _anchors.MenuCenter;
            _summary.transform.rotation = Quaternion.LookRotation(_anchors.Forward, Vector3.up);
            _summaryText = UiFactory.AddText(_summary.transform, "Summary", "", 28, TextAlignmentOptions.Center, Color.white);
            UiFactory.Stretch(_summaryText.rectTransform, new Vector2(0.08f, 0.28f), new Vector2(0.92f, 0.92f), Vector2.zero, Vector2.zero);
            var again = UiFactory.AddButton(_summary.transform, "Play Again", "Play Again", new Vector2(0f, -170f), new Vector2(240f, 70f), new Color(0.18f, 0.42f, 0.3f));
            again.onClick.AddListener(StartShift);
            _summary.gameObject.SetActive(false);
        }

        void LateUpdate()
        {
            if (Camera.main == null) return;
            Face(_menu);
            Face(_summary);
        }

        void Face(Canvas canvas)
        {
            if (canvas == null || !canvas.gameObject.activeSelf) return;
            Vector3 toCam = canvas.transform.position - Camera.main.transform.position;
            toCam.y = 0f;
            if (toCam.sqrMagnitude > 0.001f)
                canvas.transform.rotation = Quaternion.LookRotation(toCam.normalized, Vector3.up);
        }

        public void StartShift()
        {
            _menu.gameObject.SetActive(false);
            _summary.gameObject.SetActive(false);
            GameSession.Instance?.Director?.StartShift();
        }

        public void ShowMenu()
        {
            _summary.gameObject.SetActive(false);
            _menu.gameObject.SetActive(true);
        }

        public void ShowSummary(ShiftState shift)
        {
            _menu.gameObject.SetActive(false);
            _summary.gameObject.SetActive(true);
            _summaryText.text =
                "SHIFT OVER\n\n" +
                shift.EndReason + "\n\n" +
                "Earnings  $" + shift.Earnings.ToString("0.00") + "\n" +
                "Customers  " + shift.CustomersServed + "\n" +
                "Impostors caught  " + shift.ImpostorsCaught + "\n" +
                "Strikes  " + shift.Strikes + "\n" +
                "Mistakes  " + shift.Mistakes;
        }
    }
}
