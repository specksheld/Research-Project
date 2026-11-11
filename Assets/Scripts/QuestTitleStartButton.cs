using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR;

[DisallowMultipleComponent]
[RequireComponent(typeof(Collider))]
public sealed class QuestTitleStartButton : MonoBehaviour
{
    private const string ScienceLabSceneName = "ScienceLab";

    private InputDevice leftController;
    private InputDevice rightController;
    private readonly List<InputDevice> controllerDevices = new List<InputDevice>();
    private bool leftTriggerWasPressed;
    private bool rightTriggerWasPressed;
    private Text debugLabel;
    private float nextDebugRefreshAt;
    private float nextDebugLogAt;

    private void Start()
    {
        CreateDebugOverlay();
    }

    private void Update()
    {
        if (!IsControllerDevice(leftController) || !IsControllerDevice(rightController))
        {
            leftController = default;
            rightController = default;
            InputDevices.GetDevicesWithCharacteristics(
                InputDeviceCharacteristics.Controller,
                controllerDevices);
            foreach (InputDevice device in controllerDevices)
            {
                InputDeviceCharacteristics characteristics = device.characteristics;
                if (!leftController.isValid
                    && (characteristics & InputDeviceCharacteristics.Left) != 0)
                {
                    leftController = device;
                }
                else if (!rightController.isValid
                    && (characteristics & InputDeviceCharacteristics.Right) != 0)
                {
                    rightController = device;
                }
            }

            if (!leftController.isValid)
            {
                leftController = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
            }

            if (!rightController.isValid)
            {
                rightController = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
            }
        }

        UpdateDebugOverlay();
        UpdateController(leftController, ref leftTriggerWasPressed);
        UpdateController(rightController, ref rightTriggerWasPressed);
    }

    private void OnMouseDown()
    {
        StartScienceLab();
    }

    private void UpdateController(InputDevice device, ref bool triggerWasPressed)
    {
        bool pressed = IsStartPressed(device);
        if (pressed && !triggerWasPressed)
        {
            StartScienceLab();
        }

        triggerWasPressed = pressed;
    }

    private bool IsStartPressed(InputDevice device)
    {
        if (!device.isValid)
        {
            return false;
        }

        bool primaryButtonPressed = device.TryGetFeatureValue(CommonUsages.primaryButton, out bool primaryButtonValue)
            && primaryButtonValue;
        bool buttonPressed = device.TryGetFeatureValue(CommonUsages.triggerButton, out bool buttonValue)
            && buttonValue;
        bool axisPressed = device.TryGetFeatureValue(CommonUsages.trigger, out float triggerValue)
            && triggerValue > 0.65f;
        return primaryButtonPressed || buttonPressed || axisPressed;
    }

    private static bool IsControllerDevice(InputDevice device)
    {
        return device.isValid
            && (device.characteristics & InputDeviceCharacteristics.Controller) != 0;
    }

    private void CreateDebugOverlay()
    {
        if (!Debug.isDebugBuild)
        {
            return;
        }

        GameObject canvasObject = new GameObject(
            "XR title input debug HUD",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        Camera debugCamera = Camera.main;
        if (debugCamera == null)
        {
            Destroy(canvasObject);
            return;
        }

        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = debugCamera;
        canvas.planeDistance = 0.75f;
        canvas.sortingOrder = 200;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        GameObject panel = new GameObject(
            "XR title input debug background",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image));
        RectTransform panelTransform = panel.GetComponent<RectTransform>();
        panelTransform.SetParent(canvasObject.transform, false);
        panelTransform.anchorMin = new Vector2(0f, 1f);
        panelTransform.anchorMax = new Vector2(0f, 1f);
        panelTransform.pivot = new Vector2(0f, 1f);
        panelTransform.anchoredPosition = new Vector2(20f, -20f);
        panelTransform.sizeDelta = new Vector2(900f, 170f);
        panel.GetComponent<Image>().color = new Color(0.015f, 0.025f, 0.035f, 0.88f);

        GameObject labelObject = new GameObject(
            "XR title input debug text",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Text));
        RectTransform labelTransform = labelObject.GetComponent<RectTransform>();
        labelTransform.SetParent(panelTransform, false);
        labelTransform.anchorMin = Vector2.zero;
        labelTransform.anchorMax = Vector2.one;
        labelTransform.offsetMin = new Vector2(16f, 12f);
        labelTransform.offsetMax = new Vector2(-16f, -12f);

        debugLabel = labelObject.GetComponent<Text>();
        debugLabel.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        debugLabel.fontSize = 25;
        debugLabel.alignment = TextAnchor.UpperLeft;
        debugLabel.horizontalOverflow = HorizontalWrapMode.Wrap;
        debugLabel.verticalOverflow = VerticalWrapMode.Overflow;
        debugLabel.color = Color.white;
        debugLabel.raycastTarget = false;
    }

    private void UpdateDebugOverlay()
    {
        if (debugLabel == null || Time.unscaledTime < nextDebugRefreshAt)
        {
            return;
        }

        nextDebugRefreshAt = Time.unscaledTime + 0.5f;
        string status = "XR INPUT DEBUG  (Development Build)\n"
            + "Runtime: active=" + XRSettings.isDeviceActive
            + " name=" + XRSettings.loadedDeviceName + "\n"
            + GetDeviceDebugLine("Left", leftController) + "\n"
            + GetDeviceDebugLine("Right", rightController);
        debugLabel.text = status;
        if (Time.unscaledTime >= nextDebugLogAt)
        {
            nextDebugLogAt = Time.unscaledTime + 3f;
            Debug.Log("[XR Input Debug]\n" + status);
        }
    }

    private static string GetDeviceDebugLine(string side, InputDevice device)
    {
        if (!device.isValid)
        {
            return side + ": not detected";
        }

        bool hasTrigger = device.TryGetFeatureValue(CommonUsages.trigger, out float trigger);
        bool hasPrimary = device.TryGetFeatureValue(CommonUsages.primaryButton, out bool primary);
        return side + ": detected name=" + device.name
            + " chars=" + device.characteristics
            + " trigger=" + (hasTrigger ? trigger.ToString("F2") : "n/a")
            + " primary=" + (hasPrimary ? primary.ToString() : "n/a");
    }

    private void StartScienceLab()
    {
        if (!Application.CanStreamedLevelBeLoaded(ScienceLabSceneName))
        {
            Debug.LogError("ScienceLab scene is not included in Build Settings.");
            return;
        }

        SceneManager.LoadScene(ScienceLabSceneName);
    }
}