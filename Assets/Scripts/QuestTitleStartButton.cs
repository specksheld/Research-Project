using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR;

[DisallowMultipleComponent]
[RequireComponent(typeof(Collider))]
public sealed class QuestTitleStartButton : MonoBehaviour
{
    private const string ScienceLabSceneName = "ScienceLab";
    private const float RayDistance = 5f;

    private InputDevice leftController;
    private InputDevice rightController;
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

        UpdateController(leftController, ref leftTriggerWasPressed);
        UpdateController(rightController, ref rightTriggerWasPressed);
    }

    private void OnMouseDown()
    {
        StartScienceLab();
    }

    private void UpdateController(InputDevice device, ref bool triggerWasPressed)
    {
        bool pressed = IsTriggerPressed(device);
        if (pressed && !triggerWasPressed)
        {
            TryStartFromController(device);
        }

        triggerWasPressed = pressed;
    }

    private bool IsTriggerPressed(InputDevice device)
    {
        if (!device.isValid)
        {
            return false;
        }

        bool buttonPressed = device.TryGetFeatureValue(CommonUsages.triggerButton, out bool buttonValue)
            && buttonValue;
        bool axisPressed = device.TryGetFeatureValue(CommonUsages.trigger, out float triggerValue)
            && triggerValue > 0.65f;
        return buttonPressed || axisPressed;
    }

    private void TryStartFromController(InputDevice device)
    {
        if (!device.TryGetFeatureValue(CommonUsages.devicePosition, out Vector3 position)
            || !device.TryGetFeatureValue(CommonUsages.deviceRotation, out Quaternion rotation))
        {
            return;
        }

        Ray ray = new Ray(position, rotation * Vector3.forward);
        if (Physics.Raycast(ray, out RaycastHit hit, RayDistance)
            && hit.collider.GetComponentInParent<QuestTitleStartButton>() == this)
        {
            StartScienceLab();
        }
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