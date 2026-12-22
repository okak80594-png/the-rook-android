using UnityEngine;

public class RandomZRotationScript : MonoBehaviour
{
	private void Start()
	{
		base.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
	}

	private void Update()
	{
	}
}
