using Pixelplacement;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace SpatialGestureText.TwoZoneCube
{
	public class TwoZoneTriggerScaler : MonoBehaviour
	{
        #region vars
        #region public vars
        public float initScale;
        #endregion public vars
        #region private vars
        private float _bumpScale = 0.8f;
        #endregion private vars
        #endregion vars

        #region init
        private void Awake()
		{
            InitAtScale(initScale);
		}

        public void InitAtScale(float scale)
        {
            transform.localScale = new Vector3(scale, scale, scale);
        }
        #endregion init

        #region loops

        #endregion loops

        #region event handlers

        #endregion event handlers

        #region helper methods


        public void Bump(UnityAction callback)
        {
            // Shrink relative to the live scale. An absolute 0.8 then 1 collapsed the Skip clone,
            // whose rest scale matches the center key rather than 1.
            Vector3 rest = transform.localScale;
            Vector3 shrunk = rest * _bumpScale;
            Tween.LocalScale(transform, shrunk, 0.05f, 0, Tween.EaseIn, Tween.LoopType.None, null, () => {
                Tween.LocalScale(transform, rest, 0.05f, 0, Tween.EaseOut, Tween.LoopType.None, null, () => callback?.I());
            });
        }
        #endregion helper methods

        #region Unit Tests

        #endregion Unit Tests
    }
}
