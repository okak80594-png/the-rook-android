using UnityEngine;

public class GibScript : MonoBehaviour
{
	public Transform torso;

	public float forceStrength = 10f;

	public float randomForceStrength = 5f;

	public float torqueStrength = 10f;

	public float randomTorqueStrength = 5f;

	private Rigidbody rb;

	private void Start()
	{
		rb = GetComponent<Rigidbody>();
		if (rb == null && torso != null)
		{
			rb = torso.GetComponent<Rigidbody>();
		}
		if (rb != null)
		{
			rb.AddForce(base.transform.forward * forceStrength + RandomVector() * randomForceStrength, ForceMode.Impulse);
			rb.AddTorque(RandomVector() * torqueStrength + RandomVector() * randomTorqueStrength, ForceMode.Impulse);
		}
	}

	private static Vector3 RandomVector()
	{
		return new Vector3(Random.Range(-1f, 1f), Random.Range(-1f, 1f), Random.Range(-1f, 1f));
	}
}
