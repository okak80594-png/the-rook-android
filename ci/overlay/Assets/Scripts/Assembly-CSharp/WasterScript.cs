using UnityEngine;

public class WasterScript : MonoBehaviour
{
	public Animator Wast;

	public AudioSource aud;

	public AudioClip LeaveSound;

	public bool Left;

	public void OnTriggerEnter(Collider col)
	{
		if (col == null || !col.CompareTag("Player") || Left)
		{
			return;
		}
		if (aud != null)
		{
			aud.PlayOneShot(LeaveSound);
		}
		if (Wast != null)
		{
			Wast.SetTrigger("Leave");
		}
		Left = true;
		SaveLoadSystem sls = SaveLoadSystem.Get();
		if (sls != null)
		{
			if (sls.Data != null)
			{
				sls.Data.foundWaster = true;
			}
			sls.Save("Save", true);
		}
	}
}
