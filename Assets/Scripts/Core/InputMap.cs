using UnityEngine;

namespace WarHeroes
{
    public static class InputMap
    {
        public static bool Left { get { return Input.GetKey(KeyCode.A); } }
        public static bool Right { get { return Input.GetKey(KeyCode.D); } }
        public static bool Down { get { return Input.GetKey(KeyCode.S); } }
        public static bool Up { get { return Input.GetKey(KeyCode.W); } }
        public static bool Fire { get { return Input.GetMouseButton(0); } }
        public static bool FireDown { get { return Input.GetMouseButtonDown(0); } }
        public static bool Reload { get { return Input.GetKeyDown(KeyCode.R); } }
        public static bool Pickup { get { return Input.GetKeyDown(KeyCode.F); } }
        public static bool Pause { get { return Input.GetKeyDown(KeyCode.Escape); } }
        public static bool Objectives { get { return Input.GetKey(KeyCode.Tab); } }
        public static bool Confirm { get { return Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return); } }
        public static bool Slot1 { get { return Input.GetKeyDown(KeyCode.Alpha1); } }
        public static bool Slot2 { get { return Input.GetKeyDown(KeyCode.Alpha2); } }
        public static bool Slot3 { get { return Input.GetKeyDown(KeyCode.Alpha3); } }
        public static bool Slot4 { get { return Input.GetKeyDown(KeyCode.Alpha4); } }

        // 角色技能：Q / E / Shift
        public static bool Skill1 { get { return Input.GetKeyDown(KeyCode.Q); } }
        public static bool Skill2 { get { return Input.GetKeyDown(KeyCode.E); } }
        public static bool Skill3 { get { return Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKeyDown(KeyCode.RightShift); } }

        public static float Horizontal { get { return (Right ? 1f : 0f) - (Left ? 1f : 0f); } }
    }
}