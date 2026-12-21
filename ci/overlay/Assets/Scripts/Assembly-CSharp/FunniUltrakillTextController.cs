using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using TMPro;
using UnityEngine;

public class FunniUltrakillTextController : MonoBehaviour
{
	[CompilerGenerated]
	private sealed class _003CStartin_003Ed__4 : IEnumerator<object>, IEnumerator, IDisposable
	{
		private int _003C_003E1__state;
		private object _003C_003E2__current;
		public FunniUltrakillTextController _003C_003E4__this;
		private string _003Cstate_003E5__2;
		private string _003Cmode_003E5__3;
		private char[] _003C_003E7__wrap3;
		private int _003C_003E7__wrap4;
		object IEnumerator<object>.Current { [DebuggerHidden] get { return _003C_003E2__current; } }
		object IEnumerator.Current { [DebuggerHidden] get { return _003C_003E2__current; } }
		[DebuggerHidden]
		public _003CStartin_003Ed__4(int _003C_003E1__state) { this._003C_003E1__state = _003C_003E1__state; }
		[DebuggerHidden]
		void IDisposable.Dispose() { }
		private bool MoveNext() { return false; }
		bool IEnumerator.MoveNext() { return this.MoveNext(); }
		[DebuggerHidden]
		void IEnumerator.Reset() { throw new NotSupportedException(); }
	}

	public TMP_Text modeText;

	public TMP_Text stateText;

	public GameControllerScript gc;

	private void Start()
	{
		StartCoroutine(Startin());
	}

	private IEnumerator Startin()
	{
		string state = "THE HOUSE // NORMAL";
		string mode = ((gc != null) ? gc.mode : "") + " Mode";
		if (gc != null && gc.mode == "Custom")
		{
			mode = "Custom Night!";
		}
		else if (gc != null && gc.mode == "Prime")
		{
			mode = "After Hours..."; // ISIL uncertain: guarded by a global boss state flag in the original
		}
		if (modeText != null)
		{
			modeText.text = "";
		}
		if (stateText != null)
		{
			stateText.text = "";
		}
		yield return new WaitForSeconds(0.5f);
		foreach (char c in state.ToCharArray())
		{
			if (stateText != null)
			{
				stateText.text += c.ToString();
			}
			yield return new WaitForSeconds(0.05f);
		}
		foreach (char c in mode.ToCharArray())
		{
			if (modeText != null)
			{
				modeText.text += c.ToString();
			}
			yield return new WaitForSeconds(0.05f);
		}
	}
}
