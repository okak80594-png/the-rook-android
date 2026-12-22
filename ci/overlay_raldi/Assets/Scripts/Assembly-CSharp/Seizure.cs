using UnityEngine;

[ExecuteInEditMode]
public class Seizure : MonoBehaviour
{
	private Renderer myRenderer;

	private void Awake()
	{
		myRenderer = GetComponent<Renderer>();
	}

	private void OnWillRenderObject()
	{
		base.transform.LookAt(new Vector3(Random.Range(0, 360), Random.Range(0, 360), Random.Range(0, 360)));
	}

	private void Update()
	{
		if (!myRenderer)
		{
			base.transform.LookAt(new Vector3(Random.Range(0, 360), Random.Range(0, 360), Random.Range(0, 360)));
		}
	}
}
