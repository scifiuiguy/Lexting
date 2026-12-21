using SpatialGestureText.LetterCube;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UniRx;
using Pixelplacement;
using SpatialGestureText.Utilities;

namespace SpatialGestureText.TwoZoneCube
{
	public class TwoZoneCubeWordDisplayHandler : MonoBehaviour
	{
		#region vars
		#region public vars
		private Text currentWordDisplay;
		#endregion public vars
		#region private vars
		Vector3 startingPosition;
		Vector3 startingOffset;
		private static readonly List<TwoZoneCubeWordDisplayHandler> LiveDisplays = new List<TwoZoneCubeWordDisplayHandler>();
		private bool _errorPreviewActive;
		private string _textBeforeError = "";
		private Color _colorBeforeError = Color.white;
		private bool _bestFitBeforeError;
		private int _fontSizeBeforeError;
		private HorizontalWrapMode _horizontalBeforeError;
		private VerticalWrapMode _verticalBeforeError;
		#endregion private vars
		#endregion vars
		
		#region init
		private void Awake()
		{
			startingPosition = transform.position;
			this.Ch(ref currentWordDisplay);

			this.Subscribe(TwoZoneGrabState.OnGrabStateChanged, () => {
				if (_errorPreviewActive)
					return;
				if (!Lexting.finalizer.isSpatialListActive)
				{
					var literal = TwoZoneGrabState.compLiteral;
					var honor = TwoZoneGrabState.comp;
					currentWordDisplay.text =
						!string.IsNullOrEmpty(literal) && literal.Length > (honor?.Length ?? 0)
							? literal : honor;
				}
			});
			this.Subscribe(Lexting.printer.OnBackWord, (numberOfCharsRemoved) =>
			{
				if (!_errorPreviewActive)
					currentWordDisplay.text = "";
			});

			//CubeWordAssemblyController.Instance.ObserveEveryValueChanged(x => x.currentWord)
			//	.Where(currentWord=>!TwoZoneWordListController.Instance.isSpatialListActive)
			//	.Subscribe(currentWord => currentWordDisplay.text = currentWord);
			Lexting.assembler.ObserveEveryValueChanged(x => x.isWordAssemblyActive)
				.Where(wordAssemblyActive=>!wordAssemblyActive)
				.Subscribe(wordAssemblyActive => AnimateDisplayOnWordSubmission());
			
			this.Subscribe(Lexting.finalizer.OnRefreshWord, word =>
			{
				if (!_errorPreviewActive)
					currentWordDisplay.text = word;
			});

			Lexting.finalizer.transform.ObserveEveryValueChanged(x => x.position).Subscribe(newPos=>startingPosition = newPos + 0.1f*Vector3.up);
		}
		#endregion init

		private void OnEnable()
		{
			if (!LiveDisplays.Contains(this))
				LiveDisplays.Add(this);
		}

		private void OnDisable()
		{
			LiveDisplays.Remove(this);
		}

		/// <summary>
		/// Gaze and other cube-side errors. The user is looking at the cube, not the output canvas.
		/// </summary>
		public static void ShowErrorPreview(string message, Color color)
		{
			for (int i = 0; i < LiveDisplays.Count; i++)
				LiveDisplays[i].PlayErrorPreview(message, color);
		}

		public static void ClearErrorPreview()
		{
			for (int i = 0; i < LiveDisplays.Count; i++)
				LiveDisplays[i].RestorePreviewAfterError();
		}

		/// <summary>
		/// Shows <paramref name="label"/> in the word-mode preview and floats it up, same as a submitted word.
		/// </summary>
		public static void ShowSubmittedLabel(string label)
		{
			if (string.IsNullOrEmpty(label))
				return;
			for (int i = 0; i < LiveDisplays.Count; i++)
				LiveDisplays[i].PlaySubmittedLabel(label);
		}

		private void PlayErrorPreview(string message, Color color)
		{
			if (currentWordDisplay == null)
				return;
			if (!_errorPreviewActive)
			{
				_textBeforeError = currentWordDisplay.text;
				_colorBeforeError = currentWordDisplay.color;
				_bestFitBeforeError = currentWordDisplay.resizeTextForBestFit;
				_fontSizeBeforeError = currentWordDisplay.fontSize;
				_horizontalBeforeError = currentWordDisplay.horizontalOverflow;
				_verticalBeforeError = currentWordDisplay.verticalOverflow;
			}

			_errorPreviewActive = true;
			currentWordDisplay.text = message ?? "";
			currentWordDisplay.color = color;
			// The preview rect is sized for a word. The gaze sentence wraps and shrinks to stay on the cube.
			currentWordDisplay.horizontalOverflow = HorizontalWrapMode.Wrap;
			currentWordDisplay.verticalOverflow = VerticalWrapMode.Overflow;
			currentWordDisplay.resizeTextForBestFit = true;
			currentWordDisplay.resizeTextMaxSize = _fontSizeBeforeError;
			currentWordDisplay.resizeTextMinSize = Mathf.Max(40, _fontSizeBeforeError / 4);
		}

		private void RestorePreviewAfterError()
		{
			if (!_errorPreviewActive || currentWordDisplay == null)
				return;

			currentWordDisplay.text = _textBeforeError ?? "";
			currentWordDisplay.color = _colorBeforeError;
			currentWordDisplay.resizeTextForBestFit = _bestFitBeforeError;
			currentWordDisplay.fontSize = _fontSizeBeforeError;
			currentWordDisplay.horizontalOverflow = _horizontalBeforeError;
			currentWordDisplay.verticalOverflow = _verticalBeforeError;
			_errorPreviewActive = false;
		}

		private void PlaySubmittedLabel(string label)
		{
			if (currentWordDisplay == null)
				return;
			if (_errorPreviewActive)
				RestorePreviewAfterError();
			currentWordDisplay.text = label;
			transform.position = startingPosition;
			AnimateDisplayOnWordSubmission();
		}

		private void AnimateDisplayOnWordSubmission()
        {
			this.LerpToPos(startingPosition + new Vector3(0, 0.1f, 0), ()=> {
				currentWordDisplay.text = "";
				transform.position = startingPosition;
			});
        }
	}
}
