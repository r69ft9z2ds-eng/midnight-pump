# Midnight Pump

A midnight-shift horror clerk game for **Meta Quest**, built in Unity 6 with OpenXR, the XR Interaction Toolkit, and glTFast. You stand behind the gas-station counter, check IDs against the shift roster, scan purchases, and decide who is a regular and who is a doppelgänger.

You do **not** need a PC. The Quest APK is built in the cloud with GitHub Actions.

## Build your APK in the cloud (no PC needed)

Do these steps from your phone browser. The Unity editor version is **6000.0.58f2**, the same version in `ProjectSettings/ProjectVersion.txt`.

### 1. Put the project on GitHub

This repository has to live on GitHub for Actions to run. If it is not there yet, create an empty GitHub repo from the GitHub app or mobile site, then push this project to it (GitHub’s website import, or a phone Git client).

### 2. Create a free Unity account

Open https://id.unity.com and sign up for a **Unity Personal** account. Remember the email and password. Use a password made of letters and numbers only. GameCI has trouble with special characters.

### 3. Generate the activation request

1. Open the GitHub repo on your phone.
2. Tap **Actions**.
3. Tap **Request Unity License**.
4. Tap **Run workflow**. Leave the Unity version as `6000.0.58f2`.
5. Wait until the run finishes (a few minutes).
6. Open the finished run and download the **Unity-Activation-Request** artifact.
7. Unzip it. Inside is a `.alf` file.

The workflow starts the published `unityci/editor` image for `6000.0.58f2` and asks Unity to write `Unity_v6000.0.58f2.alf`. GameCI’s `unity-request-activation-file` action rejects Unity 6 version strings such as `6000.0.58f2`, so this repo generates the `.alf` from the editor image. If the editor command does not write the file, the same image’s licensing client creates it. Unity may exit with code 0 or 1 after a successful request; the run succeeds when the `.alf` file exists.

### 4. Turn the `.alf` into a `.ulf`

1. On your phone, open https://license.unity3d.com/manual
2. Sign in with the same Unity account.
3. Upload the `.alf` file.
4. Choose the free **Personal** license.
5. Download the `.ulf` file Unity gives you.
6. Open the `.ulf` in a text viewer and copy **all** of the text.

### 5. Save three GitHub secrets

In the GitHub repo, open **Settings → Secrets and variables → Actions → New repository secret**. Add:

| Secret | What to paste |
| --- | --- |
| `UNITY_LICENSE` | The entire `.ulf` file text |
| `UNITY_EMAIL` | Your Unity account email |
| `UNITY_PASSWORD` | Your Unity account password |

### 6. Build the Quest package

1. Open **Actions**.
2. Tap **Build Quest APK**.
3. Tap **Run workflow**.
4. Choose **apk** for sideloading, or **aab** for the Meta Horizon Store.
5. Wait. The first run downloads Unity 6000.0.58f2 and can take a long time.
6. When it succeeds, open the run and download the artifact named `MidnightPump-apk` or `MidnightPump-aab`.

The APK is `Builds/MidnightPump.apk`. The store bundle is `Builds/MidnightPump.aab`.

That build runs `MidnightPump.Editor.QuestBuildScript.BuildQuestApkBatch` with no editor window. The method first builds the full scene and prefabs, adds `Assets/Scenes/MidnightPump.unity` to the build list, then exports the Android ARM64 IL2CPP player.

### 7. Install the APK on Quest

1. Put the headset in developer mode (Meta phone app → headset → Developer Mode).
2. Install the **Meta Quest Developer Hub** app, or use SideQuest from the phone browser.
3. Connect the headset and install `MidnightPump.apk`.
4. Launch **Midnight Pump** from the unknown-sources / library list.

For the Horizon Store, upload `MidnightPump.aab` in the Meta developer dashboard. Sign the bundle with your upload key if the dashboard asks for one. The package name is `com.midnightpump.game`. Change it before store submission if that name is already taken.

## What the night shift is

Press **Play** on the world-space title (title top-centre, Play mid-left, register on the right, matching the mockup). You spawn behind the counter facing the shop.

- Move with the left stick. Snap-turn with the right stick. Room-scale movement stays inside the clerk zone.
- Grab the roster clipboard, ID cards, items, scanner, and the handgun.
- Scan each item with the barcode scanner. The register lists the sale.
- **Approve** a real local. **Deny** a doppelgänger. About half of the customers are wrong: expired ID, mismatched number or date of birth, misspelled name, missing or forged seal, wrong fur or accessory, or a line that does not match the roster.
- The gun is on the holster behind the counter. Pull the trigger to fire. A doppelgänger goes down. Shooting a real customer is a major strike.
- The clock runs from 12:00 AM to 6:00 AM. Three strikes ends the shift. **Play Again** starts another night.

Desktop editor testing, if you later use a computer: WASD, mouse look, click or E to grab and use, R to reload. Escape unlocks the mouse.

## Open the project in Unity

1. Install **Unity 6000.0.58f2** (or another Unity 6 editor) with **Android Build Support** (SDK, NDK, OpenJDK).
2. Open this folder as a Unity project.
3. Let Package Manager finish. The first open imports the three `.glb` files through glTFast.
4. Open `Assets/Scenes/MidnightPump.unity`.
5. Press Play. The bootstrap loads the station if the scene has not been authored yet.
6. Optional: **Tools → Midnight Pump → Build Complete Scene & Prefabs** saves the authored scene and prefabs.
7. Optional: **Tools → Midnight Pump → Build Quest APK** writes `Builds/MidnightPump.apk`. **Build Quest AAB** writes the store bundle.

### Player settings the build enforces

- Unity splash screen and Unity logo are off (`m_ShowUnitySplashScreen: 0`, `m_ShowUnitySplashLogo: 0`, and the same flags in the Quest build script)
- Android, ARM64 only, IL2CPP
- Minimum SDK 32, target SDK 34
- OpenXR, with an attempt to enable Meta Quest Support and the Quest controller profiles
- `Assets/Plugins/Android/AndroidManifest.xml` declares `android.hardware.vr.headtracking`, `com.oculus.intent.category.VR`, `vr_only`, and `com.oculus.supportedDevices` for Quest 2, Quest Pro, Quest 3, and Quest 3S

## Packages

`Packages/manifest.json` pins:

- `com.unity.xr.interaction.toolkit` 3.3.2
- `com.unity.xr.openxr` 1.14.3
- `com.unity.xr.management` 4.5.1
- `com.unity.cloud.gltfast` 6.18.0
- `com.unity.render-pipelines.universal` 17.0.3
- `com.unity.inputsystem` 1.11.2

## Multiplayer later

Gameplay state lives in `ShiftState`, `CounterState`, `NpcCustomerState`, `RegisterState`, and `PlayerRigPose`. `GameSession` publishes every change through `INetworkBridge`. The default implementation is `LocalNetworkBridge`.

To add co-op behind the counter:

1. Implement `INetworkBridge` with Netcode for GameObjects or Photon Fusion.
2. Return that implementation from `NetworkBridgeFactory.CreateDefault`.
3. Replicate `PublishShift`, `PublishCounter`, `PublishRegister`, `PublishCustomer`, and `PublishLocalPose`.
4. Spawn the gorilla customer from the replicated `NpcCustomerState` instead of from a local random roll on every client. Keep the host as the only machine that rolls impostors.

The rest of the counter, scanner, register, and gun code already reads the session, so it does not need a second set of rules.

## Models

See `CREDITS.md`. `gorilla_rig.glb` and `handgun.glb` had a glTF `byteStride` warning on animation accessors. That stride was removed. Meshes, the skeleton, and the default pose are intact. The handgun’s baked clip is not played; slide, trigger, and shell ejection are procedural.
