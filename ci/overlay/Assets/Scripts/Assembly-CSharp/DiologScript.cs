using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class DiologScript : MonoBehaviour
{
	[CompilerGenerated]
	private sealed class _003CmultipleText_003Ed__10 : IEnumerator<object>, IEnumerator, IDisposable
	{
		private int _003C_003E1__state;

		private object _003C_003E2__current;

		public string[] text;

		public DiologScript _003C_003E4__this;

		public AudioClip txtSnd;

		private string[] _003C_003E7__wrap1;

		private int _003C_003E7__wrap2;

		private char[] _003C_003E7__wrap3;

		private int _003C_003E7__wrap4;

		object IEnumerator<object>.Current
		{
			[DebuggerHidden]
			get
			{
				return _003C_003E2__current;
			}
		}

		object IEnumerator.Current
		{
			[DebuggerHidden]
			get
			{
				return _003C_003E2__current;
			}
		}

		[DebuggerHidden]
		public _003CmultipleText_003Ed__10(int _003C_003E1__state)
		{
			this._003C_003E1__state = _003C_003E1__state;
		}

		[DebuggerHidden]
		void IDisposable.Dispose()
		{
		}

		private bool MoveNext()
		{
			int state = _003C_003E1__state;
			if (state != 0)
			{
				if (state != 1)
				{
					if (state != 2)
					{
						return false;
					}
					_003C_003E7__wrap2++;
					goto IL_0045;
				}
				_003C_003E7__wrap4++;
				_003C_003E1__state = -1;
				goto IL_0083;
			}
			_003C_003E7__wrap1 = text;
			_003C_003E7__wrap2 = 0;
			goto IL_0045;
			IL_0045:
			_003C_003E1__state = -1;
			if (_003C_003E7__wrap2 < _003C_003E7__wrap1.Length)
			{
				string curText = _003C_003E7__wrap1[_003C_003E7__wrap2];
				_003C_003E4__this.txt.text = "";
				_003C_003E4__this.TextBox.SetActive(true);
				_003C_003E4__this.curText = curText;
				_003C_003E7__wrap3 = curText.ToCharArray();
				_003C_003E7__wrap4 = 0;
				goto IL_0083;
			}
			_003C_003E7__wrap1 = null;
			_003C_003E4__this.TextBox.SetActive(false);
			return false;
			IL_0083:
			if (_003C_003E7__wrap4 < _003C_003E7__wrap3.Length)
			{
				char c = _003C_003E7__wrap3[_003C_003E7__wrap4];
				_003C_003E4__this.txt.text = _003C_003E4__this.txt.text + c;
				if (char.IsLetter(c) || (char.IsDigit(c) && txtSnd != null))
				{
					_003C_003E4__this.audio.PlayOneShot(txtSnd);
				}
				_003C_003E2__current = new WaitForSecondsRealtime(0.05f);
				_003C_003E1__state = 1;
				return true;
			}
			_003C_003E7__wrap3 = null;
			_003C_003E2__current = new WaitUntil(() => Input.GetKeyDown("return") || Input.GetKeyDown("enter") || DaldiMobileInput.PrimaryClickFrame());
			_003C_003E1__state = 2;
			return true;
		}

		bool IEnumerator.MoveNext()
		{
			//ILSpy generated this explicit interface implementation from .override directive in MoveNext
			return this.MoveNext();
		}

		[DebuggerHidden]
		void IEnumerator.Reset()
		{
			throw new NotSupportedException();
		}
	}

	[CompilerGenerated]
	private sealed class _003CtxtStuff_003Ed__11 : IEnumerator<object>, IEnumerator, IDisposable
	{
		private int _003C_003E1__state;

		private object _003C_003E2__current;

		public DiologScript _003C_003E4__this;

		public string text;

		public AudioClip txtSnd;

		private char[] _003C_003E7__wrap1;

		private int _003C_003E7__wrap2;

		object IEnumerator<object>.Current
		{
			[DebuggerHidden]
			get
			{
				return _003C_003E2__current;
			}
		}

		object IEnumerator.Current
		{
			[DebuggerHidden]
			get
			{
				return _003C_003E2__current;
			}
		}

		[DebuggerHidden]
		public _003CtxtStuff_003Ed__11(int _003C_003E1__state)
		{
			this._003C_003E1__state = _003C_003E1__state;
		}

		[DebuggerHidden]
		void IDisposable.Dispose()
		{
		}

		private bool MoveNext()
		{
			int state = _003C_003E1__state;
			if (state != 0)
			{
				if (state != 1)
				{
					if (state != 2)
					{
						return false;
					}
					_003C_003E1__state = -1;
					_003C_003E4__this.TextBox.SetActive(false);
					return false;
				}
				_003C_003E7__wrap2++;
				_003C_003E1__state = -1;
				goto IL_0065;
			}
			_003C_003E1__state = -1;
			_003C_003E4__this.curText = text;
			_003C_003E7__wrap1 = text.ToCharArray();
			_003C_003E7__wrap2 = 0;
			goto IL_0065;
			IL_0065:
			if (_003C_003E7__wrap2 < _003C_003E7__wrap1.Length)
			{
				char c = _003C_003E7__wrap1[_003C_003E7__wrap2];
				_003C_003E4__this.txt.text = _003C_003E4__this.txt.text + c;
				if (char.IsLetter(c) || (char.IsDigit(c) && txtSnd != null))
				{
					_003C_003E4__this.audio.PlayOneShot(txtSnd);
				}
				_003C_003E2__current = new WaitForSecondsRealtime(0.05f);
				_003C_003E1__state = 1;
				return true;
			}
			_003C_003E7__wrap1 = null;
			_003C_003E2__current = new WaitUntil(() => Input.GetKeyDown("return") || Input.GetKeyDown("enter") || DaldiMobileInput.PrimaryClickFrame());
			_003C_003E1__state = 2;
			return true;
		}

		bool IEnumerator.MoveNext()
		{
			//ILSpy generated this explicit interface implementation from .override directive in MoveNext
			return this.MoveNext();
		}

		[DebuggerHidden]
		void IEnumerator.Reset()
		{
			throw new NotSupportedException();
		}
	}

	public TextMeshProUGUI txt;

	public Image portait;

	public AudioSource audio;

	public GameObject TextBox;

	public bool allowEnter = true;

	private string curText = "shits fucked man";

	public void Start()
	{
		txt.text = "";
		TextBox.SetActive(false);
	}

	public void DoText(string text, Sprite portrait = null, AudioClip txtSnd = null)
	{
		txt.text = text;
		TextBox.SetActive(true);
		if (portait != null)
		{
			portait.sprite = portrait;
		}
		StopAllCoroutines();
		StartCoroutine(txtStuff(text, txtSnd));
	}

	public void DoText(string text, AudioClip txtSnd = null)
	{
		txt.text = text;
		TextBox.SetActive(true);
		StopAllCoroutines();
		StartCoroutine(txtStuff(text, txtSnd));
	}

	public void DoText(string text)
	{
		txt.text = text;
		TextBox.SetActive(true);
		StopAllCoroutines();
		StartCoroutine(txtStuff(text, null));
	}

	[IteratorStateMachine(typeof(_003CmultipleText_003Ed__10))]
	public IEnumerator multipleText(string[] text, AudioClip txtSnd = null)
	{
		return new _003CmultipleText_003Ed__10(0)
		{
			text = text,
			_003C_003E4__this = this,
			txtSnd = txtSnd
		};
	}

	[IteratorStateMachine(typeof(_003CtxtStuff_003Ed__11))]
	private IEnumerator txtStuff(string text, AudioClip txtSnd)
	{
		return new _003CtxtStuff_003Ed__11(0)
		{
			_003C_003E4__this = this,
			text = text,
			txtSnd = txtSnd
		};
	}

	private void Nextpart()
	{
		TextBox.SetActive(false);
	}
}
