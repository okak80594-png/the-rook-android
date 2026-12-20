using System;
using UnityEngine;
using UnityEngine.Events;

public class FUN : MonoBehaviour
{
	[Serializable]
	public class Event
	{
		[SerializeField]
		public UnityEvent FunEvent;

		[SerializeField]
		public int ChanceLow;

		[SerializeField]
		public int ChanceHigh;
	}

	public Event[] events;

	private void Start()
	{
		int roll = UnityEngine.Random.Range(1, 100);
		if (events == null)
		{
			return;
		}
		for (int i = 0; i < events.Length; i++)
		{
			Event ev = events[i];
			if (ev != null && roll <= ev.ChanceHigh && roll >= ev.ChanceLow && ev.FunEvent != null)
			{
				ev.FunEvent.Invoke();
			}
		}
	}
}
