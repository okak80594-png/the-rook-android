using UnityEngine;

public class FacultyTriggerScript : MonoBehaviour
{
	public PlayerScript ps;

	private BoxCollider hitBox;

	private void Start()
	{
		hitBox = GetComponent<BoxCollider>();
	}

	private void Update()
	{
	}

	private void OnTriggerStay(Collider other)
	{
		if (other != null && other.gameObject != null && other.gameObject.CompareTag("Player") && ps != null)
		{
			ps.ResetGuilt("faculty", 1f);
		}
	}
}
