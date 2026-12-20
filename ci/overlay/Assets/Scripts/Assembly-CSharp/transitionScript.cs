using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.Events;

public class transitionScript : MonoBehaviour
{
	[CompilerGenerated]
	private sealed class _003CscreenFade_003Ed__2 : IEnumerator<object>, IEnumerator, IDisposable
	{
		private int _003C_003E1__state;

		private object _003C_003E2__current;

		public transitionScript _003C_003E4__this;

		public UnityEvent middle;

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
		public _003CscreenFade_003Ed__2(int _003C_003E1__state)
		{
			this._003C_003E1__state = _003C_003E1__state;
		}

		[DebuggerHidden]
		void IDisposable.Dispose()
		{
		}

		private bool MoveNext()
		{
			int num = _003C_003E1__state;
			if (num != 0)
			{
				if (num != 1)
				{
					return false;
				}
				_003C_003E1__state = -1;
				middle.Invoke();
				_003C_003E4__this.transitionAnimator.Play("FadeOut", 0, 0f);
				return false;
			}
			_003C_003E1__state = -1;
			_003C_003E4__this.StopAllCoroutines();
			_003C_003E4__this.transitionAnimator.Play("FadeIn", 0, 0f);
			_003C_003E2__current = new WaitForSecondsRealtime(1f);
			_003C_003E1__state = 1;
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
	private sealed class _003CscreenWipe_003Ed__1 : IEnumerator<object>, IEnumerator, IDisposable
	{
		private int _003C_003E1__state;

		private object _003C_003E2__current;

		public transitionScript _003C_003E4__this;

		public UnityEvent middle;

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
		public _003CscreenWipe_003Ed__1(int _003C_003E1__state)
		{
			this._003C_003E1__state = _003C_003E1__state;
		}

		[DebuggerHidden]
		void IDisposable.Dispose()
		{
		}

		private bool MoveNext()
		{
			int num = _003C_003E1__state;
			if (num != 0)
			{
				if (num != 1)
				{
					return false;
				}
				_003C_003E1__state = -1;
				middle.Invoke();
				_003C_003E4__this.transitionAnimator.Play("WipeOut", 0, 0f);
				return false;
			}
			_003C_003E1__state = -1;
			_003C_003E4__this.StopAllCoroutines();
			_003C_003E4__this.transitionAnimator.Play("WipeIn", 0, 0f);
			_003C_003E2__current = new WaitForSecondsRealtime(1f);
			_003C_003E1__state = 1;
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

	public Animator transitionAnimator;

	[IteratorStateMachine(typeof(_003CscreenWipe_003Ed__1))]
	public IEnumerator screenWipe(UnityEvent middle)
	{
		return new _003CscreenWipe_003Ed__1(0)
		{
			_003C_003E4__this = this,
			middle = middle
		};
	}

	[IteratorStateMachine(typeof(_003CscreenFade_003Ed__2))]
	public IEnumerator screenFade(UnityEvent middle)
	{
		return new _003CscreenFade_003Ed__2(0)
		{
			_003C_003E4__this = this,
			middle = middle
		};
	}
}
