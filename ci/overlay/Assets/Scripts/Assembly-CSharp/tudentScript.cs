using System.Collections.Generic;
using UnityEngine;

public class tudentScript : MonoBehaviour
{
	public List<Vector3> PlayerPositions = new List<Vector3>();

	public Transform player;

	private float delay = 1.5f;

	public void Update()
	{
		if (Time.timeScale == 0f)
		{
			return;
		}
		if (player != null && PlayerPositions != null)
		{
			PlayerPositions.Add(player.position);
			if (delay <= 0f)
			{
				if (PlayerPositions != null && PlayerPositions.Count > 0)
				{
					transform.position = PlayerPositions[0];
					PlayerPositions.RemoveAt(0);
				}
			}
			else
			{
				delay -= Time.deltaTime;
			}
		}
	}
}
