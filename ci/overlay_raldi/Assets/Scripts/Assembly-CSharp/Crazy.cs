using UnityEngine;

public class Crazy : MonoBehaviour
{
	private AudioSource audioDevice;

	private AILocationSelectorScript wanderer;

	private Transform wanderTarget;

	private Vector3 target;

	[SerializeField]
	private float speed = 5f;

	private void Start()
	{
		audioDevice = GetComponent<AudioSource>();
		wanderer = FindObjectOfType<AILocationSelectorScript>();
		if (wanderTarget == null)
		{
			GameObject gameObject = new GameObject("CrazyWanderTarget");
			wanderTarget = gameObject.transform;
		}
		target = Wander();
	}

	private void FixedUpdate()
	{
		if (wanderTarget == null)
		{
			return;
		}
		Vector3 vector = target - base.transform.position;
		if (vector.magnitude < 1f)
		{
			target = Wander();
		}
		base.transform.position = Vector3.MoveTowards(base.transform.position, target, speed * Time.fixedDeltaTime);
	}

	private Vector3 Wander()
	{
		if (wanderer != null && wanderTarget != null)
		{
			wanderer.GetNewTarget();
			return wanderTarget.position;
		}
		return base.transform.position + new Vector3(Random.Range(-10f, 10f), 0f, Random.Range(-10f, 10f));
	}
}
