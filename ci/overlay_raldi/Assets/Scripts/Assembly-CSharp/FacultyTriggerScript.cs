using UnityEngine;

public class FacultyTriggerScript : MonoBehaviour
{
	public PlayerScript ps;

	private void OnTriggerStay(Collider other)
	{
		if (other != null && other.CompareTag("Player") && ps != null)
		{
			ps.ResetGuilt("faculty", 1f, 0.25f);
		}
	}
}
