using UnityEngine;

[ExecuteInEditMode]
public class BillboardBsoda : MonoBehaviour
{
	private float randomZRotation;

	private bool initialized;

	private void Start()
	{
		if (PlayerPrefs.GetInt("OldBsodaSprite", 0) != 1)
		{
			randomZRotation = Random.Range(-180f, 180f);
			initialized = true;
		}
	}

	private void OnBecameVisible()
	{
		FaceCam();
	}

	private void OnWillRenderObject()
	{
		FaceCam();
	}

	private void FaceCam()
	{
		if (!initialized)
		{
			return;
		}
		if (PlayerPrefs.GetInt("RemoveBillboard", 0) == 1)
		{
			base.transform.localRotation = Quaternion.identity;
			return;
		}
		if (Camera.current != null)
		{
			Vector3 vector = Camera.current.transform.rotation * Vector3.forward;
			base.transform.LookAt(base.transform.position + vector);
			Vector3 eulerAngles = base.transform.rotation.eulerAngles;
			base.transform.rotation = Quaternion.Euler(eulerAngles.x, eulerAngles.y, randomZRotation);
		}
	}

	private bool ShouldSkip()
	{
		return !initialized;
	}
}
