using System;
using System.Collections.Generic;
using UnityEngine;

namespace MidnightPump
{
    public enum ShiftPhase
    {
        MainMenu,
        Playing,
        Summary
    }

    public enum CustomerVerdict
    {
        Pending,
        Approved,
        Denied,
        Neutralized
    }

    public enum DiscrepancyKind
    {
        None,
        ExpiredId,
        MismatchedIdNumber,
        MismatchedDob,
        MisspelledName,
        MissingSeal,
        ForgedSeal,
        FurMismatch,
        TraitMismatch,
        SuspiciousDialogue
    }

    [Serializable]
    public class ShiftState
    {
        public ShiftPhase Phase = ShiftPhase.MainMenu;
        public float ShiftMinutes;
        public float Earnings;
        public int Strikes;
        public int CustomersServed;
        public int ImpostorsCaught;
        public int Mistakes;
        public int LegitimateShot;
        public string EndReason = "";

        public string ClockLabel
        {
            get
            {
                float total = Mathf.Clamp(ShiftMinutes, 0f, 360f);
                int hour = Mathf.FloorToInt(total / 60f);
                int minute = Mathf.FloorToInt(total % 60f);
                int displayHour = hour == 0 ? 12 : hour;
                return $"{displayHour}:{minute:00} AM";
            }
        }

        public ShiftState Clone()
        {
            return (ShiftState)MemberwiseClone();
        }
    }

    [Serializable]
    public class ScannedLine
    {
        public string Sku;
        public string Name;
        public float Price;
    }

    [Serializable]
    public class RegisterState
    {
        public List<ScannedLine> Lines = new List<ScannedLine>();
        public float Subtotal;
        public string Status = "Awaiting customer";
        public bool DrawerOpen;
        public float ShiftEarnings;

        public RegisterState Clone()
        {
            var copy = (RegisterState)MemberwiseClone();
            copy.Lines = new List<ScannedLine>(Lines);
            return copy;
        }
    }

    [Serializable]
    public class CounterState
    {
        public string ActiveCustomerId = "";
        public bool IdPresented;
        public bool ItemsPlaced;
        public int ItemsExpected;
        public int ItemsScanned;
        public string LastScan = "";

        public CounterState Clone()
        {
            return (CounterState)MemberwiseClone();
        }
    }

    [Serializable]
    public class IdCardData
    {
        public string Name;
        public string Dob;
        public string IdNumber;
        public string Expires;
        public string FurColor;
        public string Trait;
        public bool HasSeal = true;
        public bool SealLooksForged;
    }

    [Serializable]
    public class NpcCustomerState
    {
        public string VisitId;
        public string RosterId;
        public string DisplayName;
        public bool IsImpostor;
        public DiscrepancyKind Discrepancy;
        public string Dialogue;
        public string FurColor;
        public string Trait;
        public string Accessory;
        public IdCardData Id = new IdCardData();
        public List<string> ItemSkus = new List<string>();
        public CustomerVerdict Verdict = CustomerVerdict.Pending;
        public bool Hostile;
        public Vector3 Position;
        public float Yaw;

        public NpcCustomerState Clone()
        {
            var copy = (NpcCustomerState)MemberwiseClone();
            copy.Id = new IdCardData
            {
                Name = Id.Name,
                Dob = Id.Dob,
                IdNumber = Id.IdNumber,
                Expires = Id.Expires,
                FurColor = Id.FurColor,
                Trait = Id.Trait,
                HasSeal = Id.HasSeal,
                SealLooksForged = Id.SealLooksForged
            };
            copy.ItemSkus = new List<string>(ItemSkus);
            return copy;
        }
    }

    [Serializable]
    public class PlayerRigPose
    {
        public Vector3 HeadPosition;
        public Quaternion HeadRotation;
        public Vector3 LeftHandPosition;
        public Quaternion LeftHandRotation;
        public Vector3 RightHandPosition;
        public Quaternion RightHandRotation;
        public Vector3 BodyPosition;
        public float BodyYaw;

        public PlayerRigPose Clone()
        {
            return (PlayerRigPose)MemberwiseClone();
        }
    }
}
