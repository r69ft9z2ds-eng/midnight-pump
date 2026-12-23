using UnityEngine;

namespace MidnightPump
{
    /// <summary>
    /// Owns authoritative gameplay state and publishes it through <see cref="INetworkBridge"/>.
    /// </summary>
    public class GameSession : MonoBehaviour
    {
        public static GameSession Instance { get; private set; }

        public INetworkBridge Bridge { get; private set; }
        public ShiftState Shift { get; private set; } = new ShiftState();
        public CounterState Counter { get; set; } = new CounterState();
        public RegisterState Register { get; private set; } = new RegisterState();
        public NpcCustomerState Customer { get; set; }
        public PlayerRigPose LocalPose { get; private set; } = new PlayerRigPose();

        public StationAnchors Anchors { get; set; }
        public PlayerRig Player { get; set; }
        public CustomerDirector Customers { get; set; }
        public CashRegister RegisterView { get; set; }
        public ShiftDirector Director { get; set; }

        void Awake()
        {
            Instance = this;
            Bridge = NetworkBridgeFactory.CreateDefault();
        }

        public void ResetForMenu()
        {
            Shift = new ShiftState { Phase = ShiftPhase.MainMenu };
            Counter = new CounterState();
            Register = new RegisterState { Status = "Midnight Pump — closed" };
            Customer = null;
            PublishAll();
        }

        public void BeginShift()
        {
            Shift = new ShiftState
            {
                Phase = ShiftPhase.Playing,
                ShiftMinutes = 0f,
                Earnings = 0f,
                Strikes = 0
            };
            Counter = new CounterState();
            Register = new RegisterState { Status = "Shift open" };
            Customer = null;
            PublishAll();
        }

        public void PublishAll()
        {
            Bridge.PublishShift(Shift);
            Bridge.PublishCounter(Counter);
            Bridge.PublishRegister(Register);
            Bridge.PublishCustomer(Customer);
        }

        public void PublishShift() => Bridge.PublishShift(Shift);
        public void PublishCounter() => Bridge.PublishCounter(Counter);
        public void PublishRegister()
        {
            Register.ShiftEarnings = Shift.Earnings;
            Bridge.PublishRegister(Register);
        }
        public void PublishCustomer() => Bridge.PublishCustomer(Customer);

        public void PublishPose(PlayerRigPose pose)
        {
            LocalPose = pose;
            Bridge.PublishLocalPose(pose);
        }

        public void AddStrike(string reason, int amount = 1)
        {
            if (Shift.Phase != ShiftPhase.Playing) return;
            Shift.Strikes += amount;
            Shift.Mistakes += amount;
            Register.Status = reason;
            PublishShift();
            PublishRegister();
            if (Shift.Strikes >= 3)
                Director?.EndShift("Three strikes. The night manager sent you home.");
        }

        public void AddEarnings(float amount)
        {
            Shift.Earnings += amount;
            Register.ShiftEarnings = Shift.Earnings;
            PublishShift();
            PublishRegister();
        }
    }
}
