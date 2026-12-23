using System.Threading.Tasks;
using UnityEngine;

namespace MidnightPump
{
    public static class WorldAssembler
    {
        public static async Task AssembleAsync(Transform root)
        {
            if (GameObject.Find("GasStation") != null && GameSession.Instance != null && GameSession.Instance.Player != null)
                return;

            var sessionGo = GameObject.Find("Game Session") ?? new GameObject("Game Session");
            sessionGo.transform.SetParent(root, false);
            var session = sessionGo.GetComponent<GameSession>() ?? sessionGo.AddComponent<GameSession>();

            DisablePlaceholderCamera();

            GameObject station = FindSceneObject("GasStation");
            if (station == null)
            {
                station = await ModelLoader.LoadAsync("gas_station.glb", root);
                if (station == null) return;
                station.name = "GasStation";
            }

            AddStationColliders(station);
            StationAnchors anchors = StationAnchors.FromStation(station.transform);
            session.Anchors = anchors;

            GameObject gorillaTemplate = FindSceneObject("GorillaTemplate");
            if (gorillaTemplate == null)
            {
                gorillaTemplate = await ModelLoader.LoadAsync("gorilla_rig.glb", root);
                if (gorillaTemplate != null)
                {
                    gorillaTemplate.name = "GorillaTemplate";
                    gorillaTemplate.SetActive(false);
                }
            }

            PlayerRig player = session.Player;
            if (player == null)
            {
                player = PlayerRig.Create(root, anchors, gorillaTemplate);
                session.Player = player;
            }

            var interaction = root.GetComponent<InteractionSystem>() ?? root.gameObject.AddComponent<InteractionSystem>();
            interaction.Player = player;

            var atmosGo = GameObject.Find("Atmosphere") ?? new GameObject("Atmosphere");
            atmosGo.transform.SetParent(root, false);
            var atmos = atmosGo.GetComponent<AtmosphereController>() ?? atmosGo.AddComponent<AtmosphereController>();
            atmos.Build(anchors);

            BuildCounterZoneBlockers(anchors, root);
            PlaceTools(anchors, root, gorillaTemplate);
            await PlaceGun(anchors, root);

            var roster = RosterDatabase.Load();
            var directorGo = GameObject.Find("Customer Director") ?? new GameObject("Customer Director");
            directorGo.transform.SetParent(root, false);
            var director = directorGo.GetComponent<CustomerDirector>() ?? directorGo.AddComponent<CustomerDirector>();
            director.Configure(gorillaTemplate, roster, anchors);

            var menu = MainMenuController.Create(anchors, root);
            var shiftGo = GameObject.Find("Shift Director") ?? new GameObject("Shift Director");
            shiftGo.transform.SetParent(root, false);
            var shift = shiftGo.GetComponent<ShiftDirector>() ?? shiftGo.AddComponent<ShiftDirector>();
            shift.Configure(menu);

            Debug.Log("Midnight Pump world assembled. Floor Y " + anchors.FloorY + " counter top " + anchors.CounterTopY);
        }

        static void DisablePlaceholderCamera()
        {
            foreach (var camera in UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (camera.gameObject.name == "Main Camera" && camera.transform.parent == null)
                    camera.gameObject.SetActive(false);
            }
        }

        static GameObject FindSceneObject(string name)
        {
            foreach (var candidate in Resources.FindObjectsOfTypeAll<GameObject>())
            {
                if (candidate.name == name && candidate.scene.IsValid())
                    return candidate;
            }
            return null;
        }

        static void AddStationColliders(GameObject station)
        {
            foreach (var filter in station.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.sharedMesh == null) continue;
                if (filter.GetComponent<Collider>() != null) continue;
                var collider = filter.gameObject.AddComponent<MeshCollider>();
                collider.sharedMesh = filter.sharedMesh;
            }
        }

        static void BuildCounterZoneBlockers(StationAnchors anchors, Transform root)
        {
            // Invisible walls keep room-scale drift from walking through the counter or back wall.
            CreateBlocker("Clerk Block Counter", anchors, root, true);
            CreateBlocker("Clerk Block Back", anchors, root, false);
        }

        static void CreateBlocker(string name, StationAnchors anchors, Transform root, bool counterSide)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            float z = counterSide
                ? (anchors.Forward.z > 0f ? anchors.ClerkZone.max.z : anchors.ClerkZone.min.z)
                : (anchors.Forward.z > 0f ? anchors.ClerkZone.min.z : anchors.ClerkZone.max.z);
            go.transform.position = new Vector3(anchors.ClerkZone.center.x, anchors.FloorY + 1f, z);
            var box = go.AddComponent<BoxCollider>();
            box.size = new Vector3(anchors.ClerkZone.size.x + 0.2f, 2.2f, 0.08f);
        }

        static void PlaceTools(StationAnchors anchors, Transform root, GameObject gorillaTemplate)
        {
            var roster = RosterDatabase.Load();
            Quaternion faceClerk = Quaternion.LookRotation(-anchors.Forward, Vector3.up);
            BarcodeScanner.Create(anchors.ScannerSpot, faceClerk, root);
            var locals = new System.Collections.Generic.List<LocalDef>(roster.locals ?? new LocalDef[0]);
            RosterClipboard.Create(anchors.RosterSpot, faceClerk * Quaternion.Euler(70f, 0f, 0f), root, locals);
            CashRegister.Create(anchors, root);
        }

        static async Task PlaceGun(StationAnchors anchors, Transform root)
        {
            GameObject gun = FindSceneObject("Handgun");
            if (gun == null)
            {
                gun = await ModelLoader.LoadAsync("handgun.glb", root);
                if (gun == null) return;
                gun.name = "Handgun";
            }

            var holster = GameObject.Find("Gun Holster") ?? GameObject.CreatePrimitive(PrimitiveType.Cube);
            holster.name = "Gun Holster";
            holster.transform.SetParent(root, true);
            holster.transform.position = anchors.Holster;
            holster.transform.rotation = Quaternion.LookRotation(anchors.Right, Vector3.up);
            holster.transform.localScale = new Vector3(0.08f, 0.04f, 0.22f);
            var holsterRenderer = holster.GetComponent<Renderer>();
            if (holsterRenderer != null)
                holsterRenderer.sharedMaterial = MaterialUtil.Lit(new Color(0.15f, 0.1f, 0.08f));

            gun.transform.SetParent(holster.transform, true);
            gun.transform.position = anchors.Holster + Vector3.up * 0.05f;
            gun.transform.rotation = Quaternion.LookRotation(anchors.Forward, Vector3.up);
            var controller = gun.GetComponent<HandgunController>() ?? gun.AddComponent<HandgunController>();
            controller.Configure(gun);
            var grab = gun.GetComponent<Grabbable>();
            if (grab != null)
                grab.RememberHome();
        }
    }
}
