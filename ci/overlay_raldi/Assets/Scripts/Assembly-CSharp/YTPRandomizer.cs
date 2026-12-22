using System.Collections.Generic;
using UnityEngine;

public class YTPRandomizer : MonoBehaviour
{
	public GameObject ytp;

	public Transform ytpSpots;

	private Transform[] spots;

	public GameObject ytpHolder;

	public GameControllerScript gc;

	private void Start()
	{
		gc = FindObjectOfType<GameControllerScript>();
		if (ytpSpots != null)
		{
			spots = ytpSpots.GetComponentsInChildren<Transform>();
		}
		SpawnYTPs();
	}

	private void SpawnYTPs()
	{
		if (ytp == null || spots == null)
		{
			return;
		}
		List<Transform> list = new List<Transform>();
		for (int i = 0; i < spots.Length; i++)
		{
			if (spots[i] != ytpSpots && spots[i].childCount == 0)
			{
				list.Add(spots[i]);
			}
		}
		int num = Mathf.Min(3, list.Count);
		for (int j = 0; j < num; j++)
		{
			int index = Random.Range(0, list.Count);
			Transform transform = list[index];
			list.RemoveAt(index);
			GameObject obj = Instantiate(ytp, transform.position, transform.rotation);
			if (ytpHolder != null)
			{
				obj.transform.SetParent(ytpHolder.transform, true);
			}

		}
	}
}
