using Modding;
using UnityEngine;

namespace InventoryPointer
{
    // The API calls CursorHook from InputHandler.OnGUI. Do not compete with
    // its visibility decision by changing Cursor.visible in LateUpdate.
    public sealed class CursorInInventory : Mod
    {
        public override string GetVersion() { return "2.0.0"; }
        public override int LoadPriority() { return -100; }

        public override void Initialize()
        {
            var go = new GameObject("Inventory pointer");
            Object.DontDestroyOnLoad(go);
            go.AddComponent<Pointer>();
            Log("Inventory pointer ready");
        }
    }

    public sealed partial class Pointer : MonoBehaviour
    {
        private static Pointer instance;
        private static bool extraPanel;
        private bool listening, controller;
        private bool inventory;
        private Vector3 lastMouse;
        private int sampled = -1;
        private bool pressed;
        public static bool Ready { get { return instance != null; } }

        // Extra panel is the standalone bench list, outside the inventory.
        public static void SetExtraPanel(bool open)
        {
            extraPanel = open;
            if (instance) instance.Refresh();
        }

        public static bool Visible
        {
            get
            {
                if (!instance) return false;
                instance.Sample();
                return instance.listening && !instance.controller && Application.isFocused;
            }
        }

        public static Vector2 Position
        {
            get
            {
                Vector3 v = Input.mousePosition;
                return new Vector2(v.x, Screen.height - v.y);
            }
        }

        public static bool LeftPressed { get { return Visible && instance.pressed; } }

        private void Awake()
        {
            instance = this;
            lastMouse = Input.mousePosition;
        }

        private void Sample()
        {
            if (sampled == Time.frameCount) return;
            sampled = Time.frameCount;
            pressed = Input.GetMouseButtonDown(0);
            var pos = Input.mousePosition;
            var pad = InControl.InputManager.ActiveDevice;
            bool padInput = pad != null && (pad.AnyButtonWasPressed || 
                pad.CommandWasPressed || Mathf.Abs(pad.LeftStickX.Value) > .45f ||
                Mathf.Abs(pad.LeftStickY.Value) > .45f || Mathf.Abs(pad.RightStickX.Value) > .45f ||
                Mathf.Abs(pad.RightStickY.Value) > .45f || pad.DPad.IsPressed);
            bool moved = (pos - lastMouse).sqrMagnitude > 9f;
            if (moved) lastMouse = pos;
            if (pressed || Input.GetMouseButtonDown(1) || Input.mouseScrollDelta.y != 0 ||
                (moved && !padInput) || KeyboardPressed()) controller = false;
            else if (padInput) controller = true;
        }

        private static readonly KeyCode[] Keys = (KeyCode[])System.Enum.GetValues(typeof(KeyCode));

        private static bool KeyboardPressed()
        {
            if (!Input.anyKeyDown) return false;
            // Exclude Unity joystick key codes, which also set anyKeyDown.
            foreach (KeyCode key in Keys)
                if (key >= KeyCode.Backspace && key <= KeyCode.Menu && Input.GetKeyDown(key)) return true;
            return false;
        }

        private void Refresh()
        {
            var gm = GameManager.instance;
            bool valid = gm && gm.inventoryFSM && !gm.IsInSceneTransition &&
                         gm.gameState == GlobalEnums.GameState.PLAYING && Application.isFocused;
            if (valid)
            {
                string state = gm.inventoryFSM.ActiveStateName;
                if (state == "Open" || state == "Opened" || state == "Open Current Pane") inventory = true;
                if (state == "Closed" || state == "Init") inventory = false;
            }
            else if (!gm || gm.IsInSceneTransition || !gm.inventoryFSM) inventory = false;
            bool want = valid && (inventory || extraPanel);
            if (want == listening) return;
            listening = want;
            if (want) ModHooks.CursorHook += Draw;
            else ModHooks.CursorHook -= Draw;
        }

        private void LateUpdate() { Sample(); Refresh(); HandleInventory(); }
        private void Draw() { Cursor.visible = Visible; }
        private void OnDestroy()
        {
            if (listening) ModHooks.CursorHook -= Draw;
            instance = null;
            extraPanel = false;
        }
    }
}
