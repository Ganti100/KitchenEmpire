using UnityEngine;

namespace KitchenEmpire.CameraSystem
{
    /// <summary>
    /// Orthographic isometric camera controller:
    /// - Pan: Middle mouse drag (editor/PC)
    /// - Zoom: Mouse wheel (orthographic size)
    /// - Touch: 1-finger pan, 2-finger pinch zoom (mobile later)
    ///
    /// Put this on a CameraRig (parent). Main Camera is a child.
    /// Pan moves the rig in XZ plane.
    /// Zoom changes Camera.orthographicSize.
    /// </summary>
    public sealed class IsoCameraController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Camera targetCamera;

        [Header("Pan (Mouse)")]
        [SerializeField] private bool enableMousePan = true;
        [SerializeField] private float mousePanSpeed = 0.02f; // tuned for screen-space drag

        [Header("Pan (Touch)")]
        [SerializeField] private bool enableTouchPan = true;
        [SerializeField] private float touchPanSpeed = 0.02f;

        [Header("Zoom")]
        [SerializeField] private bool enableZoom = true;
        [SerializeField] private float zoomSpeed = 2.5f;
        [SerializeField] private float minOrthoSize = 4f;
        [SerializeField] private float maxOrthoSize = 18f;

        [Header("Bounds (Optional)")]
        [SerializeField] private bool clampToBounds = false;
        [SerializeField] private Vector2 minXZ = new Vector2(-20f, -20f);
        [SerializeField] private Vector2 maxXZ = new Vector2(20f, 20f);

        private bool _isDragging;
        private Vector3 _lastMousePos;

        // Touch pinch tracking
        private float _lastPinchDistance;

        private void Awake()
        {
            if (!targetCamera) targetCamera = Camera.main;
        }

        private void Update()
        {
            if (!targetCamera) return;

            // Touch has priority on device
            if (enableTouchPan && Input.touchCount > 0)
            {
                HandleTouch();
            }
            else
            {
                if (enableMousePan) HandleMousePan();
                if (enableZoom) HandleMouseZoom();
            }

            if (clampToBounds) ClampRigPosition();
        }

        private void HandleMousePan()
        {
            // Middle mouse button
            if (Input.GetMouseButtonDown(2))
            {
                _isDragging = true;
                _lastMousePos = Input.mousePosition;
            }
            else if (Input.GetMouseButtonUp(2))
            {
                _isDragging = false;
            }

            if (!_isDragging) return;

            var mousePos = Input.mousePosition;
            var delta = mousePos - _lastMousePos;
            _lastMousePos = mousePos;

            // Convert screen drag to world-ish pan in XZ plane.
            // Scale by orthographic size so pan feels consistent at different zoom levels.
            float scale = targetCamera.orthographicSize * mousePanSpeed;

            // Dragging right should move camera right (feel free to invert if you prefer).
            var move = new Vector3(-delta.x * scale, 0f, -delta.y * scale);
            transform.position += move;
        }

        private void HandleMouseZoom()
        {
            float wheel = Input.mouseScrollDelta.y;
            if (Mathf.Abs(wheel) < 0.001f) return;

            float size = targetCamera.orthographicSize;
            size -= wheel * zoomSpeed;
            targetCamera.orthographicSize = Mathf.Clamp(size, minOrthoSize, maxOrthoSize);
        }

        private void HandleTouch()
        {
            // 1 finger = pan
            if (Input.touchCount == 1)
            {
                var t0 = Input.GetTouch(0);

                if (t0.phase == TouchPhase.Moved)
                {
                    var delta = t0.deltaPosition;

                    float scale = targetCamera.orthographicSize * touchPanSpeed;
                    var move = new Vector3(-delta.x * scale, 0f, -delta.y * scale);
                    transform.position += move;
                }

                _lastPinchDistance = 0f;
                return;
            }

            // 2 fingers = pinch zoom + optional two-finger pan
            if (Input.touchCount >= 2 && enableZoom)
            {
                var t0 = Input.GetTouch(0);
                var t1 = Input.GetTouch(1);

                // Pinch distance
                float dist = Vector2.Distance(t0.position, t1.position);

                if (_lastPinchDistance > 0f)
                {
                    float delta = dist - _lastPinchDistance;

                    // Pinch out => zoom in (smaller ortho size), pinch in => zoom out
                    float size = targetCamera.orthographicSize;
                    size -= delta * (zoomSpeed * 0.01f);
                    targetCamera.orthographicSize = Mathf.Clamp(size, minOrthoSize, maxOrthoSize);
                }

                _lastPinchDistance = dist;

                // Optional: two-finger pan (average movement)
                if (t0.phase == TouchPhase.Moved || t1.phase == TouchPhase.Moved)
                {
                    var avgDelta = (t0.deltaPosition + t1.deltaPosition) * 0.5f;
                    float scale = targetCamera.orthographicSize * touchPanSpeed;
                    var move = new Vector3(-avgDelta.x * scale, 0f, -avgDelta.y * scale);
                    transform.position += move;
                }
            }
        }

        private void ClampRigPosition()
        {
            var p = transform.position;
            p.x = Mathf.Clamp(p.x, minXZ.x, maxXZ.x);
            p.z = Mathf.Clamp(p.z, minXZ.y, maxXZ.y);
            transform.position = p;
        }
    }
}