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
		#endregion private vars
		#endregion vars
		
		#region init
		private void Awake()
		{
			startingPosition = transform.position;
			this.Ch(ref currentWordDisplay);

			this.Subscribe(TwoZoneGrabState.OnGrabStateChanged, () => {
				if (!Lexting.finalizer.isSpatialListActive)
				{
					var literal = TwoZoneGrabState.compLiteral;
					var honor = TwoZoneGrabState.comp;
					currentWordDisplay.text =
						!string.IsNullOrEmpty(literal) && literal.Length > (honor?.Length ?? 0)
							? literal : honor;
				}
			});
			this.Subscribe(Lexting.printer.OnBackWord, (numberOfCharsRemoved) =>currentWordDisplay.text = "");

			//CubeWordAssemblyController.Instance.ObserveEveryValueChanged(x => x.currentWord)
			//	.Where(currentWord=>!TwoZoneWordListController.Instance.isSpatialListActive)
			//	.Subscribe(currentWord => currentWordDisplay.text = currentWord);
			Lexting.assembler.ObserveEveryValueChanged(x => x.isWordAssemblyActive)
				.Where(wordAssemblyActive=>!wordAssemblyActive)
				.Subscribe(wordAssemblyActive => AnimateDisplayOnWordSubmission());
			
			this.Subscribe(Lexting.finalizer.OnRefreshWord, word=>currentWordDisplay.text=word);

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
		/// Shows <paramref name="label"/> in the word-mode preview and floats it up, same as a submitted word.
		/// </summary>
		public static void ShowSubmittedLabel(string label)
		{
			if (string.IsNullOrEmpty(label))
				return;
			for (int i = 0; i < LiveDisplays.Count; i++)
				LiveDisplays[i].PlaySubmittedLabel(label);
		}

		private void PlaySubmittedLabel(string label)
		{
			if (currentWordDisplay == null)
				return;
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
