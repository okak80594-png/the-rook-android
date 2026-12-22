using System.Collections.Generic;
using UnityEngine;

public class ItemRandomizer : MonoBehaviour
{
	private GameControllerScript gc;

	public GameObject itemPrefab;

	public Transform itemSpots;

	private Transform[] spots;

	public GameObject objects;

	public Transform itemHolder;

	private void Start()
	{
		gc = FindObjectOfType<GameControllerScript>();
		if (itemSpots != null)
		{
			spots = itemSpots.GetComponentsInChildren<Transform>();
		}
		SpawnItems();
	}

	private void SpawnItems()
	{
		if (itemPrefab == null || spots == null || spots.Length == 0)
		{
			return;
		}
		List<Transform> list = new List<Transform>();
		for (int i = 0; i < spots.Length; i++)
		{
			if (spots[i] != itemSpots && spots[i].childCount == 0)
			{
				list.Add(spots[i]);
			}
		}
		int num = Mathf.Min(2, list.Count);
		for (int j = 0; j < num; j++)
		{
			int index = Random.Range(0, list.Count);
			Transform transform = list[index];
			list.RemoveAt(index);
			GameObject obj = Instantiate(itemPrefab, transform.position, transform.rotation);
			if (itemHolder != null)
			{
				obj.transform.SetParent(itemHolder, true);
			}
			if (objects != null)
			{
				obj.transform.SetParent(objects.transform, true);
			}
		}
	}
}
