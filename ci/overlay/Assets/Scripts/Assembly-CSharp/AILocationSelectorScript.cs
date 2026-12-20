using UnityEngine;

public class AILocationSelectorScript : MonoBehaviour
{
	public Transform[] newLocation;

	public int maxHall = 34;

	private int id;

	public void GetNewTarget()
	{
		if (newLocation == null || newLocation.Length == 0)
		{
			return;
		}
		id = Mathf.RoundToInt(Random.Range(0f, newLocation.Length - 1f));
		if (newLocation[id] != null)
		{
			transform.position = newLocation[id].position;
		}
	}

	public void GetNewTargetHallway()
	{
		if (newLocation == null || newLocation.Length == 0)
		{
			return;
		}
		id = Mathf.RoundToInt(Random.Range(0f, (float)maxHall));
		if (id >= 0 && id < newLocation.Length && newLocation[id] != null)
		{
			transform.position = newLocation[id].position;
		}
	}

	public void QuarterExclusive()
	{
		if (newLocation == null || newLocation.Length == 0)
		{
			return;
		}
		id = Mathf.RoundToInt(Random.Range(1f, (float)maxHall));
		if (id >= 0 && id < newLocation.Length && newLocation[id] != null)
		{
			transform.position = newLocation[id].position;
		}
	}
}
