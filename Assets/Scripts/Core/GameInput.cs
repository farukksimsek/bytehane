using UnityEngine;
using UnityEngine.InputSystem;

namespace RigRepair
{
    /// <summary>Input System eylemleri. Tek yerde tanımlı olduğundan tuş ataması kolayca değiştirilir.</summary>
    public static class GameInput
    {
        static InputActionMap map;
        public static InputAction Move, Interact, Cancel, Zoom, Rotate, Click, AltClick, Point, Delete, Menu, Orders;

        public static void Enable()
        {
            if (map != null) { map.Enable(); return; }
            map = new InputActionMap("Oyun");
            Move = map.AddAction("Hareket", InputActionType.Value);
            Move.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s").With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            Move.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow").With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            Interact = map.AddAction("Etkileşim", binding: "<Keyboard>/e");
            Cancel = map.AddAction("Geri", binding: "<Keyboard>/escape");
            Menu = map.AddAction("Yönetim", binding: "<Keyboard>/tab");
            Orders = map.AddAction("İşler", binding: "<Keyboard>/j");
            Zoom = map.AddAction("Yakınlaştır", InputActionType.PassThrough, "<Mouse>/scroll/y");
            Rotate = map.AddAction("Döndür", binding: "<Keyboard>/r");
            Delete = map.AddAction("Kaldır", binding: "<Keyboard>/delete"); Delete.AddBinding("<Keyboard>/x");
            Click = map.AddAction("Tıkla", binding: "<Mouse>/leftButton");
            AltClick = map.AddAction("Sağ tık", binding: "<Mouse>/rightButton");
            Point = map.AddAction("İmleç", InputActionType.PassThrough, "<Mouse>/position");
            map.Enable();
        }

        /// <summary>Otomatik testin fareyi sürebilmesi için.</summary>
        public static Vector2? PointerOverride;
        public static Vector2 Pointer => PointerOverride ?? (Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero);
        public static float ZoomDelta { get { float z = Zoom.ReadValue<float>(); return Mathf.Abs(z) < .01f ? 0 : Mathf.Clamp(z, -1, 1); } }
        public static bool ClickDown => Click.WasPressedThisFrame();
        public static bool ClickHeld => Click.IsPressed();
        public static bool ClickUp => Click.WasReleasedThisFrame();
    }
}
