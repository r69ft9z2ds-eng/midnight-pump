using TMPro;
using UnityEngine;

namespace MidnightPump
{
    public class ShiftDirector : MonoBehaviour
    {
        public float ShiftLengthSeconds = 360f;
        MainMenuController _menu;
        TextMeshProUGUI _hud;
        bool _running;

        public void Configure(MainMenuController menu)
        {
            _menu = menu;
            GameSession.Instance.Director = this;
            BuildHud();
            GameSession.Instance.ResetForMenu();
            _menu.ShowMenu();
        }

        void Update()
        {
            if (!_running || GameSession.Instance == null) return;
            var shift = GameSession.Instance.Shift;
            if (shift.Phase != ShiftPhase.Playing) return;

            shift.ShiftMinutes += Time.deltaTime * (360f / Mathf.Max(30f, ShiftLengthSeconds));
            GameSession.Instance.PublishShift();
            RefreshHud();
            GameSession.Instance.RegisterView?.Refresh();

            if (shift.ShiftMinutes >= 360f)
                EndShift("6:00 AM. You survived the midnight shift.");
        }

        public void StartShift()
        {
            var session = GameSession.Instance;
            session.BeginShift();
            session.Customers?.BeginShift();
            _running = true;
            RefreshHud();
        }

        public void EndShift(string reason)
        {
            if (GameSession.Instance == null) return;
            _running = false;
            var shift = GameSession.Instance.Shift;
            shift.Phase = ShiftPhase.Summary;
            shift.EndReason = reason;
            GameSession.Instance.PublishShift();
            _menu.ShowSummary(shift);
            RefreshHud();
        }

        void BuildHud()
        {
            var canvas = UiFactory.CreateWorldCanvas("Shift HUD", transform, new Vector2(640f, 90f), 0.7f);
            canvas.transform.SetParent(Camera.main != null ? Camera.main.transform : transform, false);
            canvas.transform.localPosition = new Vector3(0f, -0.28f, 0.7f);
            canvas.transform.localRotation = Quaternion.identity;
            _hud = UiFactory.AddText(canvas.transform, "HudText", "MIDNIGHT PUMP", 26, TextAlignmentOptions.Center, Color.white);
        }

        void RefreshHud()
        {
            if (_hud == null || GameSession.Instance == null) return;
            var shift = GameSession.Instance.Shift;
            _hud.text = shift.ClockLabel + "    $" + shift.Earnings.ToString("0.00") + "    Strikes " + shift.Strikes + "/3";
        }
    }
}
