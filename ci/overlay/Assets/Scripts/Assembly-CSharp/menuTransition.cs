using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.UI;

public class menuTransition : MonoBehaviour
{
	[CompilerGenerated]
	private sealed class _003CFade_003Ed__15 : IEnumerator<object>, IEnumerator, IDisposable
	{
		private int _003C_003E1__state;

		private object _003C_003E2__current;

		public menuTransition _003C_003E4__this;

		object IEnumerator<object>.Current
		{
			[DebuggerHidden]
			get
			{
				return null;
			}
		}

		object IEnumerator.Current
		{
			[DebuggerHidden]
			get
			{
				return null;
			}
		}

		[DebuggerHidden]
		public _003CFade_003Ed__15(int _003C_003E1__state)
		{
		}

		[DebuggerHidden]
		void IDisposable.Dispose()
		{
		}

		private bool MoveNext()
		{
			return false;
		}

		bool IEnumerator.MoveNext()
		{
			//ILSpy generated this explicit interface implementation from .override directive in MoveNext
			return this.MoveNext();
		}

		[DebuggerHidden]
		void IEnumerator.Reset()
		{
		}
	}

	[CompilerGenerated]
	private sealed class _003CFadeOutImageWait_003Ed__17 : IEnumerator<object>, IEnumerator, IDisposable
	{
		private int _003C_003E1__state;

		private object _003C_003E2__current;

		public menuTransition _003C_003E4__this;

		object IEnumerator<object>.Current
		{
			[DebuggerHidden]
			get
			{
				return null;
			}
		}

		object IEnumerator.Current
		{
			[DebuggerHidden]
			get
			{
				return null;
			}
		}

		[DebuggerHidden]
		public _003CFadeOutImageWait_003Ed__17(int _003C_003E1__state)
		{
		}

		[DebuggerHidden]
		void IDisposable.Dispose()
		{
		}

		private bool MoveNext()
		{
			return false;
		}

		bool IEnumerator.MoveNext()
		{
			//ILSpy generated this explicit interface implementation from .override directive in MoveNext
			return this.MoveNext();
		}

		[DebuggerHidden]
		void IEnumerator.Reset()
		{
		}
	}

	public CanvasGroup ThisMenu;

	public CanvasGroup NextMenu;

	public GameObject raycastBlocker;

	[SerializeField]
	private Transform titleLogo;

	[SerializeField]
	private RawImage titleLogoImage;

	[SerializeField]
	private FloatingMenuText titleLogoFloat;

	[SerializeField]
	private Animator titleLogoAnimator;

	[SerializeField]
	private GameObject[] titleTransitionObjects;

	[SerializeField]
	private Animator camAnimator;

	[SerializeField]
	private RawImage fadeOutImage;

	private AudioSource source;

	private void Start()
	{
		source = GetComponent<AudioSource>();
	}

	public void Fad()
	{
		StartCoroutine(Fade());
	}

	public void SetThisMenu(CanvasGroup men)
	{
		ThisMenu = men;
	}

	public void SetNextMenu(CanvasGroup men)
	{
		NextMenu = men;
	}

	public IEnumerator Fade()
	{
		if (raycastBlocker != null)
		{
			raycastBlocker.SetActive(true);
		}
		if (ThisMenu != null)
		{
			if (ThisMenu.gameObject != null)
			{
				ThisMenu.gameObject.SetActive(true);
			}
			ThisMenu.alpha = 1f;
		}
		if (NextMenu != null)
		{
			if (NextMenu.gameObject != null)
			{
				NextMenu.gameObject.SetActive(true);
			}
			NextMenu.alpha = 0f;
		}
		while (ThisMenu != null && ThisMenu.alpha > 0f)
		{
			float a = ThisMenu.alpha - 0.05f;
			if (a < 0f)
			{
				a = 0f;
			}
			ThisMenu.alpha = a;
			if (NextMenu != null)
			{
				NextMenu.alpha = Mathf.Min(1f, NextMenu.alpha + 0.05f);
			}
			yield return new WaitForSecondsRealtime(0.01f);
		}
		if (ThisMenu != null && ThisMenu.gameObject != null)
		{
			ThisMenu.gameObject.SetActive(false);
		}
		if (raycastBlocker != null)
		{
			raycastBlocker.SetActive(false);
		}
		yield return true;
	}

	public void StartButtonTransition()
	{
		if (raycastBlocker != null)
		{
			raycastBlocker.SetActive(true);
		}
		if (titleLogoAnimator != null)
		{
			titleLogoAnimator.enabled = false;
		}
		if (titleLogoFloat != null)
		{
			titleLogoFloat.enabled = false;
		}
		if (camAnimator != null)
		{
			camAnimator.Play("menu_wallsStop");
		}
		StartCoroutine(StartButtonTransitionAnim());
	}

	private IEnumerator FadeOutImageWait()
	{
		yield return new WaitForSecondsRealtime(3f);
		if (fadeOutImage == null)
		{
			yield break;
		}
		float elapsed = 0f;
		Color start = fadeOutImage.color;
		while (elapsed < 2f)
		{
			elapsed += Time.unscaledDeltaTime;
			float k = Mathf.Clamp01(elapsed / 2f);
			fadeOutImage.color = new Color(start.r, start.g, start.b, Mathf.Lerp(start.a, 1f, k));
			yield return null;
		}
		fadeOutImage.color = new Color(start.r, start.g, start.b, 1f);
	}

	private IEnumerator StartButtonTransitionAnim()
	{
		if (titleTransitionObjects != null)
		{
			for (int i = 0; i < titleTransitionObjects.Length; i++)
			{
				GameObject go = titleTransitionObjects[i];
				if (go != null)
				{
					CanvasGroup cg = go.GetComponent<CanvasGroup>();
					if (cg != null)
					{
						StartCoroutine(FadeCanvasGroup(cg, 0f, 0.5f));
					}
				}
			}
		}
		if (titleLogo != null)
		{
			StartCoroutine(MoveTitleLogoY(120f, 2f));
			StartCoroutine(ScaleTitleLogo(new Vector3(1.5f, 1.5f, 1.5f), 30f));
		}
		if (source != null)
		{
			StartCoroutine(FadeAudioVolume(source, 0f, 3f));
		}
		StartCoroutine(FadeOutImageWait());
		yield break;
	}

	private IEnumerator FadeCanvasGroup(CanvasGroup cg, float target, float duration)
	{
		float start = cg.alpha;
		float elapsed = 0f;
		while (elapsed < duration)
		{
			elapsed += Time.unscaledDeltaTime;
			cg.alpha = Mathf.Lerp(start, target, Mathf.Clamp01(elapsed / duration));
			yield return null;
		}
		cg.alpha = target;
	}

	private IEnumerator MoveTitleLogoY(float targetY, float duration)
	{
		Vector3 start = titleLogo.localPosition;
		float elapsed = 0f;
		while (elapsed < duration)
		{
			elapsed += Time.unscaledDeltaTime;
			float k = Mathf.Clamp01(elapsed / duration);
			titleLogo.localPosition = new Vector3(start.x, Mathf.Lerp(start.y, targetY, k), start.z);
			yield return null;
		}
		titleLogo.localPosition = new Vector3(start.x, targetY, start.z);
	}

	private IEnumerator ScaleTitleLogo(Vector3 target, float duration)
	{
		Vector3 start = titleLogo.localScale;
		float elapsed = 0f;
		while (elapsed < duration)
		{
			elapsed += Time.unscaledDeltaTime;
			titleLogo.localScale = Vector3.Lerp(start, target, Mathf.Clamp01(elapsed / duration));
			yield return null;
		}
		titleLogo.localScale = target;
	}

	private IEnumerator FadeAudioVolume(AudioSource src, float target, float duration)
	{
		float start = src.volume;
		float elapsed = 0f;
		while (elapsed < duration)
		{
			elapsed += Time.unscaledDeltaTime;
			src.volume = Mathf.Lerp(start, target, Mathf.Clamp01(elapsed / duration));
			yield return null;
		}
		src.volume = target;
	}
}
