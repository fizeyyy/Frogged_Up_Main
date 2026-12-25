using UnityEngine;
using UnityEngine.InputSystem;

namespace FroggedUp
{
    /// <summary>The direction the player wants to go, from the touch joystick, keyboard or gamepad.</summary>
    public class HeroInput : MonoBehaviour
    {
        [SerializeField] private FloatingJoystick joystick;
        [Tooltip("The Player/Move action.")]
        [SerializeField] private InputActionReference move;

        /// <summary>Screen direction, with a length from 0 to 1.</summary>
        public Vector2 Move
        {
            get
            {
                Vector2 value = joystick != null ? joystick.Value : Vector2.zero;
                if (move != null) value += move.action.ReadValue<Vector2>();
                return Vector2.ClampMagnitude(value, 1);
            }
        }

        private void OnEnable()
        {
            if (move != null) move.action.Enable();
        }
    }
}
