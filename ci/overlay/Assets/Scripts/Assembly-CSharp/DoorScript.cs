using UnityEngine;

public class DoorScript : MonoBehaviour
{
	public float openingDistance;

	public Transform player;

	public BaldiScript baldi;

	public MeshCollider barrier;

	public MeshCollider trigger;

	public MeshCollider invisibleBarrier;

	public MeshRenderer inside;

	public MeshRenderer outside;

	public AudioClip doorOpen;

	public AudioClip doorClose;

	public Material closedInside;

	public Material openInside;

	public Material closedOutside;

	public Material openOutside;

	public bool bDoorOpen;

	private bool bDoorLocked;

	public int silentOpens;

	public float lockTime;

	private AudioSource myAudio;

	public bool DoorLocked => bDoorLocked;

	public float openTime { get; private set; }

	private void Start()
	{
		myAudio = GetComponent<AudioSource>();
	}

	private void Update()
	{
		if (lockTime > 0f)
		{
			lockTime -= Time.deltaTime;
		}
		else if (bDoorLocked)
		{
			bDoorLocked = false;
		}
		if (openTime > 0f)
		{
			openTime -= Time.deltaTime;
		}
		if (openTime <= 0f && bDoorOpen)
		{
			if (silentOpens <= 0 && myAudio != null)
			{
				myAudio.PlayOneShot(doorClose);
			}
			if (barrier != null)
			{
				barrier.enabled = true;
			}
			if (invisibleBarrier != null)
			{
				invisibleBarrier.enabled = true;
			}
			bDoorOpen = false;
			if (inside != null)
			{
				inside.material = closedInside;
			}
			if (outside != null)
			{
				outside.material = closedOutside;
			}
		}
		if (DaldiMobileInput.PrimaryClickDown() && Time.timeScale != 0f)
		{
			Camera main = Camera.main;
			if (main == null)
			{
				return;
			}
			Ray ray = main.ScreenPointToRay(new Vector3(Screen.width / 2, Screen.height / 2, 0f));
			bool clicked = Physics.Raycast(ray, out RaycastHit hit) && hit.collider == trigger;
			if (!clicked && trigger != null && RayHitsBounds(ray, trigger.bounds))
			{
				clicked = true;
			}
			if (!clicked || player == null || bDoorLocked)
			{
				return;
			}
			if (openingDistance <= Vector3.Distance(player.position, transform.position))
			{
				return;
			}
			if (!bDoorOpen && baldi != null && baldi.isActiveAndEnabled && silentOpens <= 0)
			{
				baldi.Hear(transform.position, 1f);
			}
			OpenDoor();
			if (silentOpens > 0)
			{
				silentOpens--;
			}
		}
	}

	private static bool RayHitsBounds(Ray ray, Bounds b)
	{
		Vector3 min = b.min;
		Vector3 max = b.max;
		float tmin = 0f;
		float tmax = float.PositiveInfinity;
		float[] oa = { ray.origin.x, ray.origin.y, ray.origin.z };
		float[] da = { ray.direction.x, ray.direction.y, ray.direction.z };
		float[] lo = { min.x, min.y, min.z };
		float[] hi = { max.x, max.y, max.z };
		for (int axis = 0; axis < 3; axis++)
		{
			float o = oa[axis];
			float d = da[axis];
			float bmin = lo[axis];
			float bmax = hi[axis];
			if (Mathf.Abs(d) < 1e-6f)
			{
				if (o < bmin || o > bmax)
				{
					return false;
				}
			}
			else
			{
				float t1 = (bmin - o) / d;
				float t2 = (bmax - o) / d;
				if (t1 > t2)
				{
					float tmp = t1;
					t1 = t2;
					t2 = tmp;
				}
				if (t1 > tmin)
				{
					tmin = t1;
				}
				if (t2 < tmax)
				{
					tmax = t2;
				}
				if (tmin > tmax)
				{
					return false;
				}
			}
		}
		return true;
	}

	public void OpenDoor()
	{
		if (silentOpens <= 0 && !bDoorOpen && myAudio != null)
		{
			myAudio.PlayOneShot(doorOpen);
		}
		if (barrier != null)
		{
			barrier.enabled = false;
		}
		if (invisibleBarrier != null)
		{
			invisibleBarrier.enabled = false;
		}
		bDoorOpen = true;
		if (inside != null)
		{
			inside.material = openInside;
		}
		if (outside != null)
		{
			outside.material = openOutside;
		}
		openTime = 3f;
	}

	public void CloseDoor()
	{
		if (silentOpens <= 0 && myAudio != null)
		{
			myAudio.PlayOneShot(doorClose);
		}
		if (barrier != null)
		{
			barrier.enabled = true;
		}
		if (invisibleBarrier != null)
		{
			invisibleBarrier.enabled = true;
		}
		bDoorOpen = false;
		if (inside != null)
		{
			inside.material = closedInside;
		}
		if (outside != null)
		{
			outside.material = closedOutside;
		}
	}

	private void OnTriggerStay(Collider other)
	{
		if (other != null && other.CompareTag("NPC") && !bDoorLocked)
		{
			OpenDoor();
		}
	}

	public void LockDoor(float time)
	{
		lockTime = time;
		bDoorLocked = true;
	}

	public void UnlockDoor()
	{
		bDoorLocked = false;
	}

	public void SilenceDoor()
	{
		silentOpens = 4;
	}
}
