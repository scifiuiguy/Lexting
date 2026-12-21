using SpatialGestureText.TwoZoneCube;
using SpatialGestureText.Utilities;
using UnityEngine;

namespace SpatialGestureText.Tutorial
{
    /// <summary>
    /// Keeps skip controls midway between left and right center keys, with a fixed downward offset.
    /// Syncs on <see cref="TwoZoneCubeControllers.ControllerActivated"/> and
    /// <see cref="TwoZoneCubePositionController.OnWidgetRepositioned"/>.
    /// </summary>
    public class TutorialSkipControlsLayout : MonoBehaviour
    {
        [Tooltip("World-space meters below the TwoZoneCube origin (Unity world −Y).")]
        [SerializeField] private float marginBelowWidget = 0.12f;

        private Transform _cubeRoot;
        private bool _hooksRegistered;
        private bool _waitingForMidpoint;

        public float MarginBelowWidget
        {
            get => marginBelowWidget;
            set => marginBelowWidget = value;
        }

        private void Awake()
        {
            this.Wait(() => TwoZoneCubeControllers.Instance != null, RegisterWidgetHooks);
        }

        private void OnEnable()
        {
            ResolveCubeRoot();
            SyncToWidgetIfActive();
        }

        private void LateUpdate()
        {
            // Calibrate can move the widget after the first sync, and the reposition
            // event can fire before this layout has subscribed. Keep the row under the cube.
            if (!isActiveAndEnabled)
                return;
            if (!TutorialSkipZoneFactory.TryGetWidgetCenterMidpoint(out var anchor))
                return;
            if (_cubeRoot == null)
                ResolveCubeRoot();
            if (_cubeRoot == null)
                return;

            var target = anchor + _cubeRoot.TransformDirection(Vector3.down) * marginBelowWidget;
            if ((transform.position - target).sqrMagnitude > 1e-6f)
                SyncToWidget();
        }

        private void RegisterWidgetHooks()
        {
            if (_hooksRegistered)
                return;
            _hooksRegistered = true;

            var controllers = TwoZoneCubeControllers.Instance;
            this.Subscribe(controllers.ControllerActivated, OnControllerActivated);

            if (controllers.positionController != null)
                this.Subscribe(controllers.positionController.OnWidgetRepositioned, SyncToWidgetIfActive);
            else
                this.Wait(() => controllers.positionController != null, () =>
                {
                    this.Subscribe(controllers.positionController.OnWidgetRepositioned, SyncToWidgetIfActive);
                    SyncToWidgetIfActive();
                });

            SyncToWidgetIfActive();
        }

        private void OnControllerActivated(bool on)
        {
            if (on)
                SyncToWidgetIfActive();
        }

        private void SyncToWidgetIfActive()
        {
            if (isActiveAndEnabled)
                SyncToWidget();
        }

        private void ResolveCubeRoot()
        {
            var cubes = TwoZoneCubeControllers.Instance;
            if (cubes != null)
                _cubeRoot = cubes.transform;
        }

        public void SyncToWidget()
        {
            if (_cubeRoot == null)
                ResolveCubeRoot();
            if (_cubeRoot == null)
                return;

            Vector3 anchor;
            if (!TutorialSkipZoneFactory.TryGetWidgetCenterMidpoint(out anchor))
            {
                // Cube may still be at the origin, or the hand array may not be filled yet.
                // Placing from the cube root here left SKIP on the floor until a later sync.
                WaitForMidpointThenSync();
                return;
            }

            var down = _cubeRoot.TransformDirection(Vector3.down) * marginBelowWidget;
            transform.SetPositionAndRotation(anchor + down, _cubeRoot.rotation);
            transform.localScale = Vector3.one;

            LayoutDirectChildrenSideBySide();
        }

        private void WaitForMidpointThenSync()
        {
            if (_waitingForMidpoint)
                return;
            _waitingForMidpoint = true;
            this.Wait(
                () => TutorialSkipZoneFactory.TryGetWidgetCenterMidpoint(out _),
                () =>
                {
                    _waitingForMidpoint = false;
                    SyncToWidgetIfActive();
                });
        }

        private void LayoutDirectChildrenSideBySide()
        {
            // A fixed 0.25 local step on the scaled controller parent spread this row
            // about ten key-widths apart. Pitch is each key's own width so neighbors touch.
            // Inactive keys stay out of the row. One active key (SKIP) stays at x = 0.
            var count = 0;
            var totalWidth = 0f;
            for (var i = 0; i < transform.childCount; i++)
            {
                var child = transform.GetChild(i);
                if (!child.gameObject.activeSelf)
                    continue;
                count++;
                totalWidth += LocalKeyWidth(child);
            }

            if (count == 0)
                return;

            var cursor = -totalWidth * 0.5f;
            for (var i = 0; i < transform.childCount; i++)
            {
                var child = transform.GetChild(i);
                if (!child.gameObject.activeSelf)
                    continue;

                var width = LocalKeyWidth(child);
                cursor += width * 0.5f;
                var keepRotation = child.localRotation;
                child.localPosition = new Vector3(cursor, 0f, 0f);
                child.localRotation = keepRotation;
                cursor += width * 0.5f;
            }
        }

        private float LocalKeyWidth(Transform child)
        {
            var renderer = child.GetComponentInChildren<Renderer>();
            if (renderer != null)
            {
                var bounds = renderer.bounds;
                var min = float.MaxValue;
                var max = float.MinValue;
                var center = bounds.center;
                var ext = bounds.extents;
                for (var ix = -1; ix <= 1; ix += 2)
                {
                    for (var iy = -1; iy <= 1; iy += 2)
                    {
                        for (var iz = -1; iz <= 1; iz += 2)
                        {
                            var localX = transform.InverseTransformPoint(center + Vector3.Scale(ext, new Vector3(ix, iy, iz))).x;
                            if (localX < min)
                                min = localX;
                            if (localX > max)
                                max = localX;
                        }
                    }
                }

                var width = max - min;
                if (width > 0.001f)
                    return width;
            }

            var parentScale = Mathf.Abs(transform.lossyScale.x);
            return parentScale < 1e-4f ? 0.055f : 0.055f / parentScale;
        }
    }
}
