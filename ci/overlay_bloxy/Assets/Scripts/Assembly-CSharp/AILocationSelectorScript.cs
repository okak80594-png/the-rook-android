using UnityEngine;

public class AILocationSelectorScript : MonoBehaviour
{
	public Transform[] newLocation;
	public int hallMax;
	public int allMax;
	public AmbienceScript ambience;
	private int id;

	public Vector3 GetNewTarget()
	{
		if (newLocation == null || newLocation.Length == 0) return transform.position;
		int count = newLocation.Length;
		if (allMax > 0) count = Mathf.Min(count, allMax);
		if (count <= 0) count = newLocation.Length;
		for (int tries = 0; tries < 8; tries++)
		{
			int idx = Random.Range(0, count);
			if (newLocation[idx] != null)
			{
				id = idx;
				return newLocation[idx].position;
			}
		}
		return transform.position;
	}

	public void GetNewTargetHallway()
	{
		if (newLocation == null || newLocation.Length == 0) return;
		int count = hallMax > 0 ? Mathf.Min(hallMax, newLocation.Length) : newLocation.Length;
		for (int tries = 0; tries < 6; tries++)
		{
			int idx = Random.Range(0, count);
			if (newLocation[idx] != null)
			{
				id = idx;
				return;
			}
		}
	}

	public void QuarterExclusive()
	{
	}
}
