using SpatialGestureText.Hotkeys;
using SpatialGestureText.Input;
using SpatialGestureText.LetterCube;
using SpatialGestureText.Utilities;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using static SpatialGestureText.Hotkeys.LextingHotkeyManager;

namespace SpatialGestureText.TwoZoneCube
{
	public class LetterSwitcher : MonoBehaviour
	{
        #region vars
        #region public vars
        [SerializeField] public List<string> letters;
        [HideInInspector] public TwoZoneCubeController controller;

        /// <summary>
        /// An offset to be added to the current letters index to modulate from alpha to numbers to special characters
        /// </summary>
        private int _indexOffset;
        public bool IsCenter
        {
            get
            {
                if (letters.Count > 0)
                    return letters[0] == "SPACE";
                else return false;
            }
        }
        #endregion public vars
        #region private vars
        //private const int _defaultFont = 300;
        //private const int _spaceFont = 150;
        private Text _letterDisplay;
        // Keep serialized field order stable for prefabs (materials first); hover uses Text.color only.
        [SerializeField] private Material neutralMat;
        [SerializeField] private Material highlightedMat;

        public Material NeutralLabelMaterial => neutralMat;
        public Material HighlightedLabelMaterial => highlightedMat;
        private Color _neutralColor = Color.white;
        private Color _highlightedColor = Color.black;
        private bool _isHighlighted;
        private Material _highlightTextMaterial;
        private const int HoverTextRenderQueue = 4000;

        /// <summary>
        /// rotation state for this letter's hand
        /// </summary>
        private CubeRotationState _currentRotationState => (controller.IsRight) ? Lexting.rhRotState : Lexting.lhRotState;
        #endregion private vars
        #endregion vars

        #region init
        private void Awake()
		{
            _letterDisplay = GetComponent<Text>();
            _letterDisplay.text = letters[0];
            _neutralColor = _letterDisplay.color;
            if (neutralMat != null)
                ApplyLetterMaterial(neutralMat);
            if (highlightedMat != null)
            {
                _highlightTextMaterial = Instantiate(highlightedMat);
                _highlightTextMaterial.renderQueue = HoverTextRenderQueue;
            }
            this.Wait(()=>controller.Ready(), ()=>RegisterAllEventsAndActions());
		}
        #endregion init

        #region loops

        #endregion loops

        #region event handlers
        private void RegisterAllEventsAndActions()
        {
            this.Subscribe(Lexting.hotkeys.OnMatrixDisplayStateChanged, (newMatrixState) => {
                _indexOffset = newMatrixState switch
                {
                    MatrixDisplayState.alpha => 0,
                    MatrixDisplayState.numbers => 3,
                    MatrixDisplayState.special => 6,
                    _=>throw new NotImplementedException()
                };
                RefreshDisplayedLetter(_currentRotationState);
            });

            this.GetGestures(
                (right,current,previous) => 
                {
                    // gesture state
                    //if (right != controller.IsRight) return;
                },
                (right,current,previous) => 
                {
                    // rotation state
                    if (right != controller.IsRight || (int)current > 3) return;

                    if (current == CubeRotationState.forward && letters.Count <= 9) return;
                    RefreshDisplayedLetter(current);
                    //_letterDisplay.fontSize = _letterDisplay.text.Equals("SPACE") ? _spaceFont : _defaultFont;                    
                }
            );
        }
        #endregion event handlers

        #region helper methods
        public void ToggleMaterial(bool on)
        {
            if (_isHighlighted == on) return;
            _isHighlighted = on;
            _letterDisplay.color = on ? _highlightedColor : _neutralColor;
            if (on && _highlightTextMaterial != null)
                ApplyLetterMaterial(_highlightTextMaterial);
            else if (neutralMat != null)
                ApplyLetterMaterial(neutralMat);
        }

        private void ApplyLetterMaterial(Material mat)
        {
            if (_letterDisplay == null || mat == null)
                return;
            _letterDisplay.material = mat;
        }

        /// <summary>
        /// Alpha overflow is X/Z at index 9. Numbers overflow is 8/9 at index 10.
        /// </summary>
        public string LetterForRotation(CubeRotationState rotation)
        {
            return LetterForRotation(rotation, _indexOffset);
        }

        public string LetterForRotation(CubeRotationState rotation, int matrixOffset)
        {
            if (rotation == CubeRotationState.forward && letters.Count > 9)
            {
                // Index 9 is alpha X/Z. Index 10 is numbers 8/9.
                int overflowIndex = matrixOffset == 0 || letters.Count <= 10 ? 9 : 10;
                return letters[overflowIndex];
            }
            int index = (int)rotation + matrixOffset;
            if (index < 0 || index >= letters.Count)
                return _letterDisplay != null ? _letterDisplay.text : "";
            return letters[index];
        }

        void RefreshDisplayedLetter(CubeRotationState rotation)
        {
            if (_letterDisplay == null)
                return;
            _letterDisplay.text = LetterForRotation(rotation);
        }
		#endregion helper methods
		
		#region Unit Tests
		
		#endregion Unit Tests
	}
}
