using System.Collections.Generic;
using UnityEngine;

public class NoSqueeAreaScript : MonoBehaviour
{
	public List<float> failSaves;

	public List<Transform> affectedTransforms;

	public List<AudioLowPassFilter> filters;

	private void Update()
	{
		if (failSaves == null || affectedTransforms == null || filters == null)
		{
			return;
		}
		for (int i = failSaves.Count - 1; i >= 0; i--)
		{
			float num = failSaves[i] - Time.deltaTime;
			failSaves[i] = num;
			if (num <= 0f)
			{
				if (i < filters.Count && filters[i] != null)
				{
					filters[i].cutoffFrequency = 22000f;
				}
				affectedTransforms.RemoveAt(i);
				filters.RemoveAt(i);
				failSaves.RemoveAt(i);
			}
		}
	}

	private void OnTriggerStay(Collider other)
	{
		if (other == null)
		{
			return;
		}
		Transform component = other.transform;
		AudioLowPassFilter val = other.GetComponent<AudioLowPassFilter>();
		if (val == null)
		{
			val = other.gameObject.AddComponent<AudioLowPassFilter>();
		}
		if (val == null)
		{
			return;
		}
		val.cutoffFrequency = 10f;
		int num = affectedTransforms.IndexOf(component);
		if (num >= 0)
		{
			failSaves[num] = 1f;
		}
		else
		{
			affectedTransforms.Add(component);
			failSaves.Add(1f);
			filters.Add(val);
		}
	}

	private void OnTriggerExit(Collider other)
	{
		if (other == null)
		{
			return;
		}
		Transform transform = other.transform;
		int num = affectedTransforms.IndexOf(transform);
		if (num >= 0)
		{
			if (num < filters.Count && filters[num] != null)
			{
				filters[num].cutoffFrequency = 22000f;
			}
			affectedTransforms.RemoveAt(num);
			filters.RemoveAt(num);
			failSaves.RemoveAt(num);
		}
	}
}
