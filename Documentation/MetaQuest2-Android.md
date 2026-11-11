# Meta Quest 2 (Android / OpenXR)

This project targets Unity 2021.3.21f1. The XR Plug-in Management and OpenXR
packages are pinned in `Packages/manifest.json`. Android is configured for
ARM64, IL2CPP, and Android API 29 or later.

## Unity Editor setup

1. Open the project in Unity 2021.3.21f1 and wait for Package Manager to finish
   resolving packages.
2. Install Android Build Support, Android SDK & NDK Tools, and OpenJDK from
   Unity Hub if they are not already installed.
3. In **Edit > Project Settings > Player > Other Settings**, set **Active
   Input Handling** to **Both**, then restart the editor if Unity prompts you.
  This preserves existing mouse input while enabling the legacy XR input API
  used by the controller scripts.
4. In **Edit > Project Settings > XR Plug-in Management**, select the Android
  tab and verify that **OpenXR** is enabled. The project includes an Android
  OpenXR Loader configuration with automatic initialization enabled.
5. In the Android OpenXR settings, verify that **Oculus Touch Controller
  Profile** and **Meta Quest Support** are enabled, with **Quest 2** selected.
  The deprecated **Oculus Quest Support** feature should remain disabled.
6. In **File > Build Settings**, select **Android** and choose **Switch
   Platform**.
7. Generate the room with **Tools > Research Project > Create Science Lab
   Scene**. This creates `Assets/Scenes/Title.unity` and
   `Assets/Scenes/ScienceLab.unity`, adds both to Build Settings, and puts the
   title screen first so it opens when the app starts. The lab scene includes a
  floor-tracked XR Origin, a simple cylindrical player body, and tracked
  controller hands rather than a full-body player model.
8. Enable Developer Mode and USB debugging on the Quest 2, connect it to the
   computer, accept the USB debugging prompt in the headset, and use **Build
   And Run** to install and launch the APK.

## Quest 2 controls

- Title screen: press **A/X** or either controller's trigger to start. In the
  Unity Editor, the button can also be clicked with the mouse.
- Left thumbstick: move relative to the headset's facing direction.
- Right thumbstick left/right: smooth turn at up to 45 degrees per second.
- Keyboard F5: switch between first-person and third-person views.
- Press **Esc** in the Unity Editor, or the controller menu button (left
  controller **X** as a fallback) on Quest 2, to open the centered pause menu.
  It has **Resume**, **Settings**, **Reset**, and **Quit** actions. Settings let
  you adjust movement speed and swap the Quest trigger/grip actions on all
  platforms. On PC, you can also adjust mouse sensitivity and remap movement,
  pickup, and extinguisher keys. Settings are saved between runs.
- Trigger: point either controller at a door or window and press to open or
  close it.
- Grip: hold a nearby beaker, flask, test tube, or other experiment item; release
  the grip to drop or throw it.
- When an item is picked up, its name briefly appears at the bottom of the
  screen.
- Trigger: interact with quest targets and panels.
- The player's hands follow the tracked Quest 2 controllers.
- The caramel candy tutorial creates an adjoining material store through the
  right side of the lab; the **NaHCO3** jar is on its labeled shelf.
- If heating is left on too long, a virtual fire spreads through the lab. Pick
  up the extinguisher, aim at a flame, and hold the controller trigger to put it
  out before the room burns down. In the Unity Editor, hold **F** while aiming
  at a flame.
- In the Unity Editor, press **E** to pick up the item in the center of the view
- Use **WASD** to move, hold the right mouse button and move the mouse to look
  around, and left-click quest targets to interact. Left-click ordinary items
  to pick them up; click an empty surface to put the held item down.
- Alternatively, hold **E** to pick up the item at the center of the view and
  release **E** to drop it. While looking around with the right mouse button,
  the cursor is locked to the center of the view.

## Controller input diagnostics

The in-game debug panel works without **Development Build**. In the lab, hold
both controller thumbstick clicks for 1.2 seconds to show or hide it; in the
Unity Editor, press **F8**. A Development Build shows the panel automatically
and also displays a simpler input panel on the title screen. The panel reports
XR runtime, controller detection, trigger/grip/thumbstick values, tracked poses,
hand visibility, each hand's camera-relative viewport position, whether its
center is within the camera view and clip planes, and its distance from the near
clip plane. While the panel is shown, the report is written to Unity's Android
log every three seconds; inspect it with `adb logcat -s Unity` and search for
`[XR Input Debug]`.
`not detected` indicates that Unity did not enumerate that controller, `n/a`
indicates an unavailable input feature, and changing input values with a missing
pose points to controller pose tracking. If the hand is active and tracked but
`inViewport` or `withinClip` is false, its camera-relative position may explain
why it is not visible. Disable **Development Build** for normal distribution to
remove the panel and diagnostic logging.

If the controller profile is not listed, first check **Window > Package
Management > Package Manager > In Project** for **XR Plug-in Management** and
**OpenXR Plugin**, and resolve any package errors in the Console. This project's
`packages-lock.json` is updated by Unity Package Manager after it successfully
resolves `Packages/manifest.json`; the profile cannot appear until OpenXR is
installed and the editor has refreshed its settings.

The Android application ID is `com.researchproject.sciencelab`; change it to a
unique ID before publishing.