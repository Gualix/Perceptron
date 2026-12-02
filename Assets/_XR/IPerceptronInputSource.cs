using UnityEngine;

namespace Perceptron.XR
{
    /// <summary>
    /// XR-independent input contract consumed by Gameplay so Touch controllers and PC Keyboard work identically.
    /// </summary>
    public interface IPerceptronInputSource
    {
        Vector2 MoveAxis { get; }
        Vector2 DioramaControlAxis { get; } // X = rotate diorama, Y = zoom diorama
        bool InteractPressedThisFrame { get; }
        bool CancelPressedThisFrame { get; }
        bool AgentsMenuPressedThisFrame { get; }
        bool InventoryPressedThisFrame { get; }
        bool AgentSkillPressedThisFrame { get; }
        bool PausePressedThisFrame { get; }
        bool RecenterPressedThisFrame { get; }
        bool IsXrDeviceActive { get; }
    }
}
