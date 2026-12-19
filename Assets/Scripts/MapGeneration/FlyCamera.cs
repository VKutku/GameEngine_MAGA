using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace LowPolyMapGen
{
    /// <summary>
    /// Simple fly camera for exploring generated maps in Play Mode.
    /// Hold Right-Click to look around, WASD + Q/E to move, Shift to sprint.
    /// </summary>
    public class FlyCamera : MonoBehaviour
    {
        public float moveSpeed = 35f;
        public float sprintMultiplier = 2.5f;
        public float lookSensitivity = 0.2f;

        private float _yaw;
        private float _pitch;

        private void Start()
        {
            Vector3 angles = transform.eulerAngles;
            _yaw = angles.y;
            _pitch = angles.x > 180f ? angles.x - 360f : angles.x;
        }

        private void Update()
        {
            Vector3 dir = Vector3.zero;
            bool sprint = false;

#if ENABLE_INPUT_SYSTEM
            if (Mouse.current != null && Mouse.current.rightButton.isPressed)
            {
                Vector2 delta = Mouse.current.delta.ReadValue();
                _yaw += delta.x * lookSensitivity;
                _pitch = Mathf.Clamp(_pitch - delta.y * lookSensitivity, -85f, 85f);
                transform.rotation = Quaternion.Euler(_pitch, _yaw, 0f);
            }

            if (Keyboard.current != null)
            {
                if (Keyboard.current.wKey.isPressed) dir += transform.forward;
                if (Keyboard.current.sKey.isPressed) dir -= transform.forward;
                if (Keyboard.current.dKey.isPressed) dir += transform.right;
                if (Keyboard.current.aKey.isPressed) dir -= transform.right;
                if (Keyboard.current.eKey.isPressed || Keyboard.current.spaceKey.isPressed) dir += Vector3.up;
                if (Keyboard.current.qKey.isPressed || Keyboard.current.leftCtrlKey.isPressed) dir -= Vector3.up;
                sprint = Keyboard.current.leftShiftKey.isPressed;
            }
#elif ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetMouseButton(1))
            {
                _yaw += Input.GetAxis("Mouse X") * lookSensitivity * 10f;
                _pitch = Mathf.Clamp(_pitch - Input.GetAxis("Mouse Y") * lookSensitivity * 10f, -85f, 85f);
                transform.rotation = Quaternion.Euler(_pitch, _yaw, 0f);
            }

            if (Input.GetKey(KeyCode.W)) dir += transform.forward;
            if (Input.GetKey(KeyCode.S)) dir -= transform.forward;
            if (Input.GetKey(KeyCode.D)) dir += transform.right;
            if (Input.GetKey(KeyCode.A)) dir -= transform.right;
            if (Input.GetKey(KeyCode.E) || Input.GetKey(KeyCode.Space)) dir += Vector3.up;
            if (Input.GetKey(KeyCode.Q) || Input.GetKey(KeyCode.LeftControl)) dir -= Vector3.up;
            sprint = Input.GetKey(KeyCode.LeftShift);
#endif

            if (dir.sqrMagnitude > 0.001f)
            {
                float speed = moveSpeed * (sprint ? sprintMultiplier : 1f);
                transform.position += dir.normalized * (speed * Time.deltaTime);
            }
        }
    }
}
