using UnityEngine;

public class LandmineScript : MonoBehaviour
{
	public GameObject explosion;
	public GameObject grave;
	public Transform wanderTarget;
	public AILocationSelectorScript wanderer;
	private CameraScript mainCam;
	public bool clone;

	private void Start()
	{
		mainCam = FindObjectOfType<CameraScript>();
		if (wanderer != null)
		{
			wanderer.QuarterExclusive();
			if (wanderTarget != null)
			{
				transform.position = wanderTarget.position + Vector3.up * 5f;
			}
			if (mainCam != null && mainCam.ps != null && mainCam.ps.gc != null && mainCam.ps.gc.mode == "Custom" && PlayerPrefs.GetInt("landmine") > 10 && !clone)
			{
				clone = true;
				Instantiate(gameObject);
			}
		}
	}

	private void OnTriggerEnter(Collider other)
	{
		if (other == null)
		{
			return;
		}
		if (!other.CompareTag("NPC") && !other.CompareTag("Player"))
		{
			return;
		}
		GameObject graveClone = null;
		if (grave != null)
		{
			graveClone = Instantiate(grave, transform.position + Vector3.down * 3.25f, Quaternion.identity);
		}
		if (explosion != null)
		{
			GameObject exp = Instantiate(explosion, transform.position, Quaternion.identity);
			if (exp != null)
			{
				LandmineScript lm = exp.GetComponent<LandmineScript>();
				if (lm != null && graveClone != null)
				{
					lm.wanderTarget = graveClone.transform;
				}
			}
		}
		if (mainCam != null)
		{
			mainCam.TempShakeAmount = 1f;
		}
		if (wanderer != null && wanderTarget != null)
		{
			wanderer.GetNewTargetHallway();
			transform.position = wanderTarget.position + Vector3.up * 5f;
		}
	}
}
