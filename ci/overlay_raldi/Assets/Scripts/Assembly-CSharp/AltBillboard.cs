using UnityEngine;

[ExecuteInEditMode]
public class AltBillboard : MonoBehaviour
{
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
		return PlayerPrefs.GetInt("RemoveBillboard", 0) == 1;
	}

	private void FaceCam()
	{
		if (ShouldSkip())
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
}
