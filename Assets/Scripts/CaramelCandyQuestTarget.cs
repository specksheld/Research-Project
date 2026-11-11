using UnityEngine;

[DisallowMultipleComponent]
public sealed class CaramelCandyQuestTarget : MonoBehaviour
{
    private CaramelCandyTutorial tutorial;
    private int stepIndex;

    public void Configure(CaramelCandyTutorial questTutorial, int targetStepIndex)
    {
        tutorial = questTutorial;
        stepIndex = targetStepIndex;
    }

    public void Interact(Transform hand)
    {
        if (tutorial != null)
        {
            tutorial.TryAdvance(stepIndex, hand);
        }
    }
}