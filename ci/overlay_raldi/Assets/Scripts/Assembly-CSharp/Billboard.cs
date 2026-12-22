using UnityEngine;

[ExecuteInEditMode]
public class Billboard : MonoBehaviour
{
	private Renderer myRenderer;

	private void Awake()
	{
		myRenderer = GetComponent<Renderer>();
	}

	private void OnBecameVisible()
	{
		FaceCam();
	}

	private void OnWillRenderObject()
	{
		FaceCam();
	}

	private bool ShouldSkip()
	{
		return false;
	}

	private void FaceCam()
	{
		if (PlayerPrefs.GetInt("RemoveBillboard", 0) == 1)
		{
			base.transform.localRotation = Quaternion.identity;
			return;
		}
		if (Camera.current != null)
		{
			Vector3 vector = Camera.current.transform.rotation * Vector3.forward;
			base.transform.LookAt(base.transform.position + vector);
			Vector3 localEulerAngles = base.transform.localEulerAngles;
			localEulerAngles.x = 0f;
			base.transform.localEulerAngles = localEulerAngles;
		}
	}

	private void Update()
	{
	}
}
