using System.Collections.Generic;
using UnityEngine;

public class HealthBarFloat : MonoBehaviour
{
	public List<Transform> healthBars = new List<Transform>();

	private List<Vector3> healthBarOriginalPositions = new List<Vector3>();

	[SerializeField]
	private float speed;

	[SerializeField]
	private float intensity;

	[SerializeField]
	private float difference;

	private void Start()
	{
		for (int i = 0; i < healthBars.Count; i++)
		{
			healthBarOriginalPositions.Add(healthBars[i].position);
		}
	}

	private void Update()
	{
		for (int i = 0; i < healthBars.Count; i++)
		{
			float num = Mathf.Sin((Time.time - i * difference) * speed) * intensity;
			Vector3 position = healthBarOriginalPositions[i];
			healthBars[i].position = new Vector3(position.x, position.y + num, position.z);
		}
	}
}
