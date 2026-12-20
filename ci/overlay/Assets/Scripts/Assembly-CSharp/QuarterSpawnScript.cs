using UnityEngine;

public class QuarterSpawnScript : MonoBehaviour
{
	public AILocationSelectorScript wanderer;

	public Transform location;

	private void Start()
	{
		if (wanderer != null)
		{
			wanderer.QuarterExclusive();
		}
		if (location != null)
		{
			base.transform.position = location.position + Vector3.up * 4f;
		}
	}
}
