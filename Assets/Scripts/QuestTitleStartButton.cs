using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR;
using System.Collections.Generic;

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

    private void Update()
    {
        if (!leftController.isValid)
        {
            leftController = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
        }

        if (!rightController.isValid)
        {
            rightController = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
        }

        if (!leftController.isValid || !rightController.isValid)
        {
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
        }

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