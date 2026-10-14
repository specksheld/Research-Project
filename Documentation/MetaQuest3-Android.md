# Meta Quest 3 (Android / OpenXR)

This project targets Unity 2021.3.21f1. The XR Plug-in Management and OpenXR
packages are pinned in `Packages/manifest.json`. Android is configured for
ARM64, IL2CPP, and Android API 29 or later.

## Unity Editor setup

1. Open the project in Unity 2021.3.21f1 and wait for Package Manager to finish
   resolving packages.
2. Install Android Build Support, Android SDK & NDK Tools, and OpenJDK from
   Unity Hub if they are not already installed.
3. In **Edit > Project Settings > XR Plug-in Management**, select the Android
   tab and enable **OpenXR**.
4. In the Android OpenXR settings, enable **Meta Quest Support** and the
   **Oculus Touch Controller Profile**. Do not enable the deprecated
   **Oculus Quest Support** feature.
5. In **File > Build Settings**, select **Android** and choose **Switch
   Platform**.
6. Generate the room with **Tools > Research Project > Create Science Lab
   Scene**. This creates `Assets/Scenes/ScienceLab.unity` with a floor-tracked
   XR Origin and adds the scene to Build Settings.
7. Connect a Quest 3 with Developer Mode and USB debugging enabled, then use
   **Build And Run** to install and launch the APK.

The Android application ID is `com.researchproject.sciencelab`; change it to a
unique ID before publishing. The existing door and window click handlers are
mouse-based, so controller ray interaction will need to be added before those
controls can be operated with Quest controllers.