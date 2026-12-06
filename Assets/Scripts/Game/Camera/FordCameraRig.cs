using HoldTheFord.Data;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HoldTheFord.Game.CameraRig
{
    /// <summary>
    /// The angled top-down camera (design/game-brief.md: about 50 degrees, with pan
    /// and zoom). This object is the ground point the camera looks at; WASD or the
    /// arrow keys and right- or middle-drag move it, the mouse wheel zooms.
    /// Port of src/game/camera/ford_camera.gd.
    /// </summary>
    public sealed class FordCameraRig : MonoBehaviour
    {
        /// <summary>Distance change per mouse-wheel notch, in metres.</summary>
        public const float ZoomStep = 1.5f;
        /// <summary>Metres of pan per pixel of drag, per metre of camera distance.</summary>
        public const float DragPanScale = 0.0016f;
        /// <summary>Starting zoom, as a share of the way from closest to farthest.</summary>
        public const float StartZoom = 0.85f;

        /// <summary>The camera itself, for picking the ground under the mouse.</summary>
        public Camera Camera { get; private set; }

        /// <summary>Current distance from the look point, in metres.</summary>
        public float Distance { get; private set; }

        /// <summary>
        /// Asked with the frame number when a drag button is pressed: true means that
        /// press was used by something else (the tower placer's cancel), so it does
        /// not pan. Checked in LateUpdate, after every Update has run.
        /// </summary>
        public System.Func<int, bool> PressClaimed { get; set; }

        private readonly DragGate _drag = new DragGate();

        private FordTuning _tuning;
        private Rect _bounds;

        /// <summary>
        /// Creates the camera, injects the settings and the ground rectangle (x, z)
        /// the look point stays inside.
        /// </summary>
        public void Setup(FordTuning tuning, Rect bounds)
        {
            _tuning = tuning;
            _bounds = bounds;
            Distance = Mathf.Lerp(tuning.ZoomMin, tuning.ZoomMax, StartZoom);
            var cameraObject = new GameObject("Camera");
            cameraObject.transform.SetParent(transform, false);
            Camera = cameraObject.AddComponent<Camera>();
            Camera.fieldOfView = 40f;
            Camera.tag = "MainCamera";
            Apply();
        }

        private void Update()
        {
            if (_tuning == null)
                return;
            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                var move = Vector2.zero;
                if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) move.x -= 1;
                if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) move.x += 1;
                if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) move.y += 1;
                if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) move.y -= 1;
                if (move != Vector2.zero)
                    Pan(move.normalized * (_tuning.PanSpeed * Time.deltaTime));
            }

            var mouse = Mouse.current;
            if (mouse == null)
                return;
            var scroll = mouse.scroll.ReadValue().y;
            if (scroll > 0f)
                Zoom(-ZoomStep);
            else if (scroll < 0f)
                Zoom(ZoomStep);
        }

        private void LateUpdate()
        {
            var mouse = Mouse.current;
            if (_tuning == null || mouse == null)
                return;
            var held = mouse.rightButton.isPressed || mouse.middleButton.isPressed;
            var pressed = mouse.rightButton.wasPressedThisFrame || mouse.middleButton.wasPressedThisFrame;
            var claimed = pressed && PressClaimed != null && PressClaimed(Time.frameCount);
            if (_drag.Step(pressed, held, claimed))
                Pan(-mouse.delta.ReadValue() * (Distance * DragPanScale));
        }

        /// <summary>Moves the look point by <paramref name="by"/> (x, z), kept inside the bounds.</summary>
        public void Pan(Vector2 by)
        {
            var p = transform.position;
            p.x = Mathf.Clamp(p.x + by.x, _bounds.xMin, _bounds.xMax);
            p.z = Mathf.Clamp(p.z + by.y, _bounds.yMin, _bounds.yMax);
            transform.position = p;
        }

        /// <summary>Changes the camera distance by <paramref name="by"/> metres, within the tuning's range.</summary>
        public void Zoom(float by)
        {
            Distance = Mathf.Clamp(Distance + by, _tuning.ZoomMin, _tuning.ZoomMax);
            Apply();
        }

        private void Apply()
        {
            var pitch = _tuning.CameraPitch * Mathf.Deg2Rad;
            Camera.transform.localPosition = new Vector3(0, Mathf.Sin(pitch) * Distance, -Mathf.Cos(pitch) * Distance);
            Camera.transform.localRotation = Quaternion.Euler(_tuning.CameraPitch, 0, 0);
        }
    }
}
