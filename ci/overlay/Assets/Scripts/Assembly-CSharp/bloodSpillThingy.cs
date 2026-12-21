using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using UnityEngine;

public class bloodSpillThingy : MonoBehaviour
{
	[CompilerGenerated]
	private sealed class _003CSpill_003Ed__4 : IEnumerator<object>, IEnumerator, IDisposable
	{
		private int _003C_003E1__state;
		private object _003C_003E2__current;
		public bloodSpillThingy _003C_003E4__this;
		private int _003Ci_003E5__2;
		object IEnumerator<object>.Current { [DebuggerHidden] get { return _003C_003E2__current; } }
		object IEnumerator.Current { [DebuggerHidden] get { return _003C_003E2__current; } }
		[DebuggerHidden]
		public _003CSpill_003Ed__4(int _003C_003E1__state) { this._003C_003E1__state = _003C_003E1__state; }
		[DebuggerHidden]
		void IDisposable.Dispose() { }
		private bool MoveNext() { return false; }
		bool IEnumerator.MoveNext() { return this.MoveNext(); }
		[DebuggerHidden]
		void IEnumerator.Reset() { throw new NotSupportedException(); }
	}

	public int bloodAmmount;

	public GameObject bloodDecal;

	private Camera helpMeGod;

	private void Start()
	{
		helpMeGod = Camera.main;
		StartCoroutine(Spill());
	}

	private IEnumerator Spill()
	{
		for (int i = 0; i < bloodAmmount; i++)
		{
			float rx = UnityEngine.Random.Range(-180, 180);
			float ry = UnityEngine.Random.Range(-180, 180);
			float rz = UnityEngine.Random.Range(-180, 180);
			if (Physics.Raycast(transform.position, new Vector3(rx, ry, rz), out RaycastHit hit) && hit.transform != null)
			{
				float dist = Vector3.Distance(hit.transform.position, hit.point);
				if (dist <= 50f)
				{
					GameObject decals = GameObject.Find("Decals");
					if (decals != null && decals.transform != null)
					{
						UnityEngine.Object.Instantiate(bloodDecal, hit.point, Quaternion.Euler(rx, ry, rz), decals.transform);
					}
				}
			}
			yield return new WaitForSeconds(0.3f / (float)bloodAmmount);
		}
	}
}
