using UnityEngine;

public class Billboard_real : MonoBehaviour
{
	private Camera mainCam;

	private Transform mainCamTransform;

	private bool isVisible;

	private Transform sprite;

	public bool flip;

	private void Awake()
	{
		mainCam = Camera.main;
		if (mainCam != null)
		{
			mainCamTransform = mainCam.transform;
		}
		sprite = transform;
	}

	private void OnBecameVisible()
	{
		isVisible = true;
	}

	private void OnBecameInvisible()
	{
		isVisible = false;
	}

	private void Update()
	{
		if (!isVisible || Time.timeScale == 0f || sprite == null || mainCamTransform == null)
		{
			return;
		}
		Quaternion rot = mainCamTransform.rotation;
		Vector3 dir = rot * (flip ? Vector3.back : Vector3.forward);
		Vector3 target = sprite.position + dir;
		Vector3 up = rot * Vector3.up;
		sprite.LookAt(target, up);
	}
}
