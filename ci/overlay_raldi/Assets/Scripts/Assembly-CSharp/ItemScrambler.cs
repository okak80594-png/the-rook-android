using System.Collections.Generic;
using UnityEngine;

public class ItemScrambler : MonoBehaviour
{
	public PickupScript[] itoms;

	private void Start()
	{
		List<Vector3> list = new List<Vector3>();
		for (int i = 0; i < itoms.Length; i++)
		{
			if (itoms[i] != null)
			{
				list.Add(itoms[i].transform.position);
			}
		}
		for (int j = 0; j < itoms.Length; j++)
		{
			if (itoms[j] != null && list.Count > 0)
			{
				int index = Random.Range(0, list.Count);
				itoms[j].transform.position = list[index];
				list.RemoveAt(index);
			}
		}
	}
}
