using SpatialGestureText.Input;
using SpatialGestureText.Utilities;
using UnityEngine;

namespace SpatialGestureText.LetterCube
{
    /// <summary>
    /// Caret secondary-pinch vs letter grab — delegates to <see cref="OpenXRHandInput"/> (OVR middle pinch + four-finger grab).
    /// </summary>
    public static class LextingHandGrabMetrics
    {
        /// <summary>Keep in sync with <see cref="LextingCaretGestureController"/> secondaryPinchMaxDistance (fallback joints only).</summary>
        public const float DefaultSecondaryPinchMaxDistance = 0.095f;

        public static bool IsLetterGrabActive(bool right)
        {
            var input = OpenXRHandInput.Instance;
            return input != null && input.IsLetterGrabFourFingerCurl(right);
        }

        /// <param name="allowDuringLineTrace">
        /// When true, classify pinch even while a drag line is active (legacy guard; grab no longer starts on middle pinch alone).
        /// </param>
        public static bool IsCaretSecondaryPinchPose(bool right, float middleThumbMax, bool allowDuringLineTrace = false)
        {
            if (!allowDuringLineTrace && Lexting.line(right).isLineTracingActive)
                return false;
            var input = OpenXRHandInput.Instance;
            if (input == null)
                return false;
            return input.IsSecondaryMiddlePinchForCaret(right);
        }
    }
}