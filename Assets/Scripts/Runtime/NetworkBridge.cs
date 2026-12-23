using System;
using UnityEngine;

namespace MidnightPump
{
    /// <summary>
    /// Network-facing seam for co-op. Gameplay writes state through this bridge.
    /// Swap <see cref="LocalNetworkBridge"/> for a Netcode or Fusion implementation later.
    /// </summary>
    public interface INetworkBridge
    {
        bool IsHost { get; }
        bool IsConnected { get; }

        event Action<ShiftState> ShiftChanged;
        event Action<CounterState> CounterChanged;
        event Action<RegisterState> RegisterChanged;
        event Action<NpcCustomerState> CustomerChanged;
        event Action<PlayerRigPose> RemotePoseChanged;

        void PublishShift(ShiftState state);
        void PublishCounter(CounterState state);
        void PublishRegister(RegisterState state);
        void PublishCustomer(NpcCustomerState state);
        void PublishLocalPose(PlayerRigPose pose);

        ShiftState CurrentShift { get; }
        CounterState CurrentCounter { get; }
        RegisterState CurrentRegister { get; }
        NpcCustomerState CurrentCustomer { get; }
    }

    /// <summary>
    /// Single-player bridge. Echoes published state back to local listeners so
    /// gameplay code can already be written as if a session were networked.
    /// </summary>
    public sealed class LocalNetworkBridge : INetworkBridge
    {
        public bool IsHost => true;
        public bool IsConnected => true;

        public event Action<ShiftState> ShiftChanged;
        public event Action<CounterState> CounterChanged;
        public event Action<RegisterState> RegisterChanged;
        public event Action<NpcCustomerState> CustomerChanged;
        public event Action<PlayerRigPose> RemotePoseChanged;

        public ShiftState CurrentShift { get; private set; } = new ShiftState();
        public CounterState CurrentCounter { get; private set; } = new CounterState();
        public RegisterState CurrentRegister { get; private set; } = new RegisterState();
        public NpcCustomerState CurrentCustomer { get; private set; }

        public void PublishShift(ShiftState state)
        {
            CurrentShift = state.Clone();
            ShiftChanged?.Invoke(CurrentShift);
        }

        public void PublishCounter(CounterState state)
        {
            CurrentCounter = state.Clone();
            CounterChanged?.Invoke(CurrentCounter);
        }

        public void PublishRegister(RegisterState state)
        {
            CurrentRegister = state.Clone();
            RegisterChanged?.Invoke(CurrentRegister);
        }

        public void PublishCustomer(NpcCustomerState state)
        {
            CurrentCustomer = state != null ? state.Clone() : null;
            CustomerChanged?.Invoke(CurrentCustomer);
        }

        public void PublishLocalPose(PlayerRigPose pose)
        {
            // Local play has no remote clerk. A future co-op bridge would
            // replicate this pose to the other headset behind the counter.
            RemotePoseChanged?.Invoke(pose.Clone());
        }
    }

    public static class NetworkBridgeFactory
    {
        public static INetworkBridge CreateDefault()
        {
            return new LocalNetworkBridge();
        }
    }
}
