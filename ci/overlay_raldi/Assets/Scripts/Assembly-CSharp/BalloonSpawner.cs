using UnityEngine;

public class BalloonSpawner : MonoBehaviour
{
	public Collider[] bounds;

	public Collider[] boundsFaculty;

	public Collider[] boundsOther;

	public AILocationSelectorScript wanderer;

	public Transform wanderTarget;

	public GameObject balloon;

	private void Start()
	{
		if (balloon == null)
		{
			return;
		}
		bool flag = PlayerPrefs.GetInt("MathMachines", 0) == 1;
		SpawnInBounds(flag ? boundsFaculty : bounds, flag ? 4 : 5);
		SpawnInBounds(boundsOther, 5);
	}

	private void SpawnInBounds(Collider[] targets, int maxCount)
	{
		if (targets == null)
		{
			return;
		}
		for (int i = 0; i < targets.Length; i++)
		{
			if (targets[i] == null)
			{
				continue;
			}
			int num = Random.Range(1, 8);
			if (num > maxCount)
			{
				num = maxCount;
			}
			for (int j = 0; j < num; j++)
			{
				Bounds b = targets[i].bounds;
				Vector3 position = new Vector3(Random.Range(b.min.x, b.max.x), Random.Range(b.min.y, b.max.y), Random.Range(b.min.z, b.max.z));
				GameObject obj = Instantiate(balloon, position, Quaternion.identity);
				if (obj != null)
				{
					obj.transform.position = position;
				}
			}
		}
	}
}
