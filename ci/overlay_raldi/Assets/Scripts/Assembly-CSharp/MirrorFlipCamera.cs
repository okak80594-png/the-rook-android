using UnityEngine;

public class MirrorFlipCamera : MonoBehaviour
{
	private Camera cam;

	private bool flipHorizontal;

	private void Awake()
	{
		cam = GetComponent<Camera>();
	}

	private void OnPreCull()
	{
		flipHorizontal = !flipHorizontal;
	}

	private void OnPreRender()
	{
		if (flipHorizontal && cam != null)
		{
			cam.ResetProjectionMatrix();
		}
	}

	private void OnPostRender()
	{
		if (cam != null)
		{
			cam.ResetProjectionMatrix();
		}
	}

	private void Update()
	{
	}
}
