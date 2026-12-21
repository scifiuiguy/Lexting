using SpatialGestureText.TwoZoneCube;
using SpatialGestureText.Utilities;
using UnityEngine;

namespace SpatialGestureText.Tutorial
{
    /// <summary>
    /// While tutorial Skip is visible, widen hand-cursor outer radius so cursors can reach the skip cell.
    /// </summary>
    public class TutorialSkipCursorRange : MonoBehaviour
    {
        [SerializeField] private float outerHoverDistanceWhileVisible = 0.34f;

        private HandCursor[] _cursors;
        private float[] _savedOuter;
        private bool _extended;
        private bool _waitingForCursors;

        private void OnEnable()
        {
            ApplyExtendedRange(true);
            if (!_extended)
                WaitForCursorsThenExtend();
        }

        private void OnDisable()
        {
            _waitingForCursors = false;
            ApplyExtendedRange(false);
        }

        private void WaitForCursorsThenExtend()
        {
            if (_waitingForCursors)
                return;
            _waitingForCursors = true;
            this.Wait(CursorsReady, () =>
            {
                _waitingForCursors = false;
                if (isActiveAndEnabled)
                    ApplyExtendedRange(true);
            });
        }

        private bool CursorsReady()
        {
            CacheCursors();
            return _cursors != null && _cursors.Length > 0;
        }

        private void ApplyExtendedRange(bool extend)
        {
            if (_cursors == null || _cursors.Length == 0)
                CacheCursors();

            if (_cursors == null || _cursors.Length == 0)
                return;

            if (extend)
            {
                if (_extended)
                    return;
                _extended = true;
                if (_savedOuter == null || _savedOuter.Length != _cursors.Length)
                    _savedOuter = new float[_cursors.Length];

                for (var i = 0; i < _cursors.Length; i++)
                {
                    if (_cursors[i] == null)
                        continue;
                    _savedOuter[i] = _cursors[i].outerHoverDistanceThreshold;
                    _cursors[i].outerHoverDistanceThreshold = Mathf.Max(
                        _savedOuter[i],
                        outerHoverDistanceWhileVisible);
                }
            }
            else
            {
                if (!_extended)
                    return;
                _extended = false;
                for (var i = 0; i < _cursors.Length; i++)
                {
                    if (_cursors[i] == null)
                        continue;
                    if (_savedOuter != null && i < _savedOuter.Length)
                        _cursors[i].outerHoverDistanceThreshold = _savedOuter[i];
                }
            }
        }

        private void CacheCursors()
        {
            // Hand cursors live under [CONTROLLER], not under the TwoZoneCube prefab.
            // Searching only the cube Instance left this range at the scene default 0.13.
            if (TwoZoneCubeControllers.Instance != null)
                _cursors = TwoZoneCubeControllers.Instance.GetComponentsInChildren<HandCursor>(true);

            if (_cursors == null || _cursors.Length == 0)
                _cursors = Object.FindObjectsByType<HandCursor>(FindObjectsInactive.Include);
        }
    }
}
