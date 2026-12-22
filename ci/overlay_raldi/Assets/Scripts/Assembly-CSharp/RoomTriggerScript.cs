using UnityEngine;

public class RoomTriggerScript : MonoBehaviour
{
	public PlayerScript ps;

	private void OnTriggerStay(Collider other)
	{
		if (other != null && other.CompareTag("Player") && PlayerPrefs.GetInt("FacultyMishap", 0) == 1 && ps != null && ps.guilt <= 1f && !ps.nametagActive && !ps.inOffice)
		{
			ps.guiltType = "faculty";
			ps.guilt = 1f;
			if (ps.principal != null)
			{
				ps.principal.sensitivity = 0.25f;
			}
		}
	}
}
