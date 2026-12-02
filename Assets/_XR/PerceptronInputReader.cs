using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;

namespace Perceptron.XR
{
    /// <summary>
    /// Reads Meta Quest Touch controllers (OVRInput) and PC Keyboard fallback (WASD / Q-E / +- / Enter / Esc / X / Y / R).
    /// Zero GC allocations per frame.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PerceptronInputReader : MonoBehaviour, IPerceptronInputSource
    {
        [SerializeField, Range(0.05f, 0.5f)] private float stickDeadzone = 0.15f;

        public Vector2 MoveAxis { get; private set; }
        public Vector2 DioramaControlAxis { get; private set; }
        public bool InteractPressedThisFrame { get; private set; }
        public bool CancelPressedThisFrame { get; private set; }
        public bool AgentsMenuPressedThisFrame { get; private set; }
        public bool InventoryPressedThisFrame { get; private set; }
        public bool AgentSkillPressedThisFrame { get; private set; }
        public bool PausePressedThisFrame { get; private set; }
        public bool RecenterPressedThisFrame { get; private set; }
        public bool IsXrDeviceActive => XRSettings.isDeviceActive || OVRManager.isHmdPresent;

        private void Update()
        {
            Vector2 move = ReadDeadzoned(OVRInput.Get(OVRInput.Axis2D.PrimaryThumbstick, OVRInput.Controller.LTouch));
            Vector2 diorama = ReadDeadzoned(OVRInput.Get(OVRInput.Axis2D.PrimaryThumbstick, OVRInput.Controller.RTouch));

            bool interact = OVRInput.GetDown(OVRInput.Button.One, OVRInput.Controller.RTouch);
            bool cancel = OVRInput.GetDown(OVRInput.Button.Two, OVRInput.Controller.RTouch);
            bool agentsMenu = OVRInput.GetDown(OVRInput.Button.One, OVRInput.Controller.LTouch);
            bool inventory = OVRInput.GetDown(OVRInput.Button.Two, OVRInput.Controller.LTouch);
            bool agentSkill = OVRInput.GetDown(OVRInput.Button.PrimaryIndexTrigger, OVRInput.Controller.RTouch);
            bool pause = OVRInput.GetDown(OVRInput.Button.Start, OVRInput.Controller.LTouch);
            bool recenter = OVRInput.GetDown(OVRInput.Button.PrimaryThumbstick, OVRInput.Controller.RTouch);

#if UNITY_EDITOR || UNITY_STANDALONE
            ReadDesktopFallback(ref move, ref diorama, ref interact, ref cancel, ref agentsMenu, ref inventory, ref agentSkill, ref pause, ref recenter);
#endif

            if (move.sqrMagnitude > 1f) move.Normalize();
            if (diorama.sqrMagnitude > 1f) diorama.Normalize();

            MoveAxis = move;
            DioramaControlAxis = diorama;
            InteractPressedThisFrame = interact;
            CancelPressedThisFrame = cancel;
            AgentsMenuPressedThisFrame = agentsMenu;
            InventoryPressedThisFrame = inventory;
            AgentSkillPressedThisFrame = agentSkill;
            PausePressedThisFrame = pause;
            RecenterPressedThisFrame = recenter;
        }

        private Vector2 ReadDeadzoned(Vector2 raw) => raw.magnitude >= stickDeadzone ? raw : Vector2.zero;

#if UNITY_EDITOR || UNITY_STANDALONE
        private static void ReadDesktopFallback(
            ref Vector2 move, ref Vector2 diorama,
            ref bool interact, ref bool cancel, ref bool agentsMenu,
            ref bool inventory, ref bool agentSkill, ref bool pause, ref bool recenter)
        {
            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                float mx = 0f, my = 0f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) mx -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) mx += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) my -= 1f;
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) my += 1f;
                if (mx != 0f || my != 0f) move = new Vector2(mx, my);

                float dx = 0f, dy = 0f;
                if (kb.qKey.isPressed) dx -= 1f;
                if (kb.eKey.isPressed) dx += 1f;
                if (kb.equalsKey.isPressed || kb.pageUpKey.isPressed) dy += 1f;
                if (kb.minusKey.isPressed || kb.pageDownKey.isPressed) dy -= 1f;
                if (dx != 0f || dy != 0f) diorama = new Vector2(dx, dy);

                if (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame) interact = true;
                if (kb.escapeKey.wasPressedThisFrame || kb.backspaceKey.wasPressedThisFrame) cancel = true;
                if (kb.xKey.wasPressedThisFrame) agentsMenu = true;
                if (kb.iKey.wasPressedThisFrame || kb.yKey.wasPressedThisFrame) inventory = true;
                if (kb.fKey.wasPressedThisFrame) agentSkill = true;
                if (kb.tabKey.wasPressedThisFrame || kb.mKey.wasPressedThisFrame) pause = true;
                if (kb.rKey.wasPressedThisFrame) recenter = true;
            }
        }
#endif
    }
}
