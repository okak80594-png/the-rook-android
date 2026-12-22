using UnityEngine;

public class ClassroomTriggerScript : MonoBehaviour
{
	public MathMachineScript mm;

	public float failSave;

	public PlayerScript ps;

	private void Update()
	{
	}

	private void OnTriggerStay(Collider other)
	{
		if (other == null || !other.CompareTag("Player") || ps == null)
		{
			return;
		}
		if (mm != null && !mm.won)
		{
			failSave = 1f;
		}
	}

	private void OnTriggerExit(Collider other)
	{
		if (other != null && other.CompareTag("Player"))
		{
			failSave = 0f;
		}
	}
}
