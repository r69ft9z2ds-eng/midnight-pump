using System.Collections.Generic;
using UnityEngine;

namespace MidnightPump
{
    public class StationAnchors
    {
        public Transform Station;
        public Bounds Floor;
        public Bounds Counter;
        public Bounds RegisterLeft;
        public Bounds RegisterRight;
        public float FloorY;
        public float CounterTopY;
        public Vector3 Forward;
        public Vector3 Right;
        public Vector3 PlayerSpawn;
        public Vector3 CustomerStop;
        public Vector3 DoorInside;
        public Vector3 DoorOutside;
        public Vector3 Mat;
        public Vector3 Aisle;
        public Vector3 Holster;
        public Vector3 ScannerSpot;
        public Vector3 RosterSpot;
        public Vector3 MenuCenter;
        public Bounds ClerkZone;
        public List<Vector3> CustomerPath = new List<Vector3>();

        public static StationAnchors FromStation(Transform station)
        {
            var anchors = new StationAnchors { Station = station };
            Renderer floor = FindRenderer(station, "Plane.001_floor");
            Renderer counter = FindRenderer(station, "Cube.008");
            Renderer regA = FindRenderer(station, "Cube.049");
            Renderer regB = FindRenderer(station, "Cube.009");
            Renderer mat = FindRenderer(station, "Plane.006") ?? FindRenderer(station, "Plane.007");

            anchors.Floor = floor != null ? floor.bounds : EncapsulateNamed(station, "floor");
            anchors.Counter = EncapsulateNamed(station, "Cube.008");
            if (anchors.Counter.size.sqrMagnitude < 0.01f && counter != null)
                anchors.Counter = counter.bounds;
            anchors.RegisterLeft = regA != null ? EncapsulateNamed(station, "Cube.049") : anchors.Counter;
            anchors.RegisterRight = regB != null ? EncapsulateNamed(station, "Cube.009") : anchors.Counter;

            anchors.FloorY = anchors.Floor.max.y;
            anchors.CounterTopY = anchors.Counter.max.y;

            Vector3 floorCenter = anchors.Floor.center;
            Vector3 counterCenter = anchors.Counter.center;
            Bounds matBounds = mat != null ? mat.bounds : anchors.Floor;

            // Entrance is the floor edge closest to the door mat.
            float doorX = Mathf.Abs(matBounds.center.x - anchors.Floor.min.x) < Mathf.Abs(matBounds.center.x - anchors.Floor.max.x)
                ? anchors.Floor.min.x
                : anchors.Floor.max.x;
            float inward = Mathf.Sign(floorCenter.x - doorX);
            if (Mathf.Abs(inward) < 0.01f) inward = 1f;

            // Customer side of the counter is the Z face toward the shop / door.
            float customerSign = Mathf.Sign(floorCenter.z - counterCenter.z);
            if (Mathf.Abs(customerSign) < 0.01f) customerSign = 1f;
            float counterCustomerZ = customerSign > 0f ? anchors.Counter.max.z : anchors.Counter.min.z;
            float counterClerkZ = customerSign > 0f ? anchors.Counter.min.z : anchors.Counter.max.z;
            float backWallZ = customerSign > 0f ? anchors.Floor.min.z : anchors.Floor.max.z;

            anchors.Forward = new Vector3(0f, 0f, customerSign);
            anchors.Right = Vector3.Cross(Vector3.up, anchors.Forward).normalized;
            // Keep "right" pointing toward the register that sits on the player's right when facing customers.
            Vector3 registerMid = (anchors.RegisterLeft.center + anchors.RegisterRight.center) * 0.5f;
            if (Vector3.Dot(registerMid - counterCenter, anchors.Right) < 0f)
                anchors.Right = -anchors.Right;

            float clerkZ = (counterClerkZ + backWallZ) * 0.5f;
            float spawnX = counterCenter.x;
            anchors.PlayerSpawn = new Vector3(spawnX, anchors.FloorY, clerkZ);
            anchors.CustomerStop = new Vector3(counterCenter.x, anchors.FloorY, counterCustomerZ + customerSign * 0.75f);
            anchors.DoorInside = new Vector3(doorX + inward * 1.15f, anchors.FloorY, matBounds.center.z);
            anchors.DoorOutside = new Vector3(doorX - inward * 0.85f, anchors.FloorY, matBounds.center.z);
            anchors.Mat = new Vector3(matBounds.center.x, anchors.FloorY, matBounds.center.z);
            anchors.Aisle = Vector3.Lerp(anchors.Mat, anchors.CustomerStop, 0.45f);
            anchors.Aisle.y = anchors.FloorY;

            // Holster sits on the clerk side, left of the registers.
            anchors.Holster = new Vector3(
                counterCenter.x - anchors.Right.x * 1.6f,
                anchors.CounterTopY - 0.28f,
                clerkZ);
            anchors.ScannerSpot = new Vector3(
                counterCenter.x - anchors.Right.x * 0.35f,
                anchors.CounterTopY + 0.04f,
                counterCenter.z);
            anchors.RosterSpot = new Vector3(
                counterCenter.x - anchors.Right.x * 1.15f,
                anchors.CounterTopY + 0.03f,
                counterClerkZ + customerSign * -0.15f);

            float zoneMinX = Mathf.Min(anchors.Counter.min.x, anchors.Counter.max.x) + 0.18f;
            float zoneMaxX = Mathf.Max(anchors.Counter.min.x, anchors.Counter.max.x) - 0.12f;
            float zoneMinZ = Mathf.Min(counterClerkZ, backWallZ) + 0.12f;
            float zoneMaxZ = Mathf.Max(counterClerkZ, backWallZ) - 0.08f;
            anchors.ClerkZone = new Bounds();
            anchors.ClerkZone.SetMinMax(
                new Vector3(zoneMinX, anchors.FloorY, zoneMinZ),
                new Vector3(zoneMaxX, anchors.FloorY + 2.4f, zoneMaxZ));

            anchors.MenuCenter = anchors.PlayerSpawn + anchors.Forward * 1.15f + Vector3.up * 1.45f;

            anchors.CustomerPath.Add(anchors.DoorOutside);
            anchors.CustomerPath.Add(new Vector3(doorX, anchors.FloorY, matBounds.center.z));
            anchors.CustomerPath.Add(anchors.Mat);
            anchors.CustomerPath.Add(anchors.Aisle);
            anchors.CustomerPath.Add(anchors.CustomerStop);
            return anchors;
        }

        public Vector3 ClampToClerkZone(Vector3 world)
        {
            Vector3 p = world;
            p.x = Mathf.Clamp(p.x, ClerkZone.min.x, ClerkZone.max.x);
            p.z = Mathf.Clamp(p.z, ClerkZone.min.z, ClerkZone.max.z);
            return p;
        }

        public Vector3 FloorCenter => new Vector3(Floor.center.x, FloorY, Floor.center.z);
        public Vector3 CounterTopCenter => new Vector3(Counter.center.x, CounterTopY, Counter.center.z);

        static Renderer FindRenderer(Transform root, string token)
        {
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                if (r.name.IndexOf(token, System.StringComparison.OrdinalIgnoreCase) >= 0)
                    return r;
                if (r.transform.parent != null && r.transform.parent.name.IndexOf(token, System.StringComparison.OrdinalIgnoreCase) >= 0)
                    return r;
            }
            return null;
        }

        static Bounds EncapsulateNamed(Transform root, string token)
        {
            Bounds? bounds = null;
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                bool hit = r.name.IndexOf(token, System.StringComparison.OrdinalIgnoreCase) >= 0
                    || (r.transform.parent != null && r.transform.parent.name.IndexOf(token, System.StringComparison.OrdinalIgnoreCase) >= 0);
                if (!hit) continue;
                if (bounds == null) bounds = r.bounds;
                else
                {
                    var b = bounds.Value;
                    b.Encapsulate(r.bounds);
                    bounds = b;
                }
            }
            return bounds ?? new Bounds(root.position, Vector3.one);
        }
    }
}
