using System;
using System.Reflection;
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

	private BoxCollider barrierBox;

	private BoxCollider invisibleBox;

	public bool DoorLocked => bDoorLocked;

	public float openTime { get; private set; }

	private void Start()
	{
		myAudio = GetComponent<AudioSource>();
		barrierBox = EnsureSolidBox(barrier);
		invisibleBox = EnsureSolidBox(invisibleBarrier);
		SetBarrierEnabled(!bDoorOpen);
	}

	private static BoxCollider EnsureSolidBox(MeshCollider meshCollider)
	{
		if (meshCollider == null)
		{
			return null;
		}
		BoxCollider box = meshCollider.GetComponent<BoxCollider>();
		if (box == null)
		{
			box = meshCollider.gameObject.AddComponent<BoxCollider>();
		}
		Vector3 size = new Vector3(1f, 1f, 0.25f);
		Vector3 center = Vector3.zero;
		try
		{
			PropertyInfo sharedMeshProp = typeof(MeshCollider).GetProperty("sharedMesh", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			Mesh mesh = sharedMeshProp != null && sharedMeshProp.CanRead ? sharedMeshProp.GetValue(meshCollider, null) as Mesh : null;
			if (mesh != null)
			{
				Bounds b = mesh.bounds;
				size = new Vector3(Mathf.Max(0.05f, b.size.x), Mathf.Max(0.05f, b.size.y), Mathf.Max(0.25f, b.size.z));
				center = b.center;
			}
			PropertyInfo sizeProp = typeof(BoxCollider).GetProperty("size", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			if (sizeProp != null && sizeProp.CanWrite)
			{
				sizeProp.SetValue(box, size, null);
			}
			PropertyInfo centerProp = typeof(BoxCollider).GetProperty("center", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			if (centerProp != null && centerProp.CanWrite)
			{
				centerProp.SetValue(box, center, null);
			}
		}
		catch (Exception)
		{
		}
		box.isTrigger = false;
		return box;
	}

	private void SetBarrierEnabled(bool solid)
	{
		if (barrier != null)
		{
			barrier.enabled = solid;
		}
		if (invisibleBarrier != null)
		{
			invisibleBarrier.enabled = solid;
		}
		if (barrierBox != null)
		{
			barrierBox.enabled = solid;
		}
		if (invisibleBox != null)
		{
			invisibleBox.enabled = solid;
		}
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
			if (silentOpens <= 0)
			{
				myAudio.PlayOneShot(doorClose);
			}
			SetBarrierEnabled(true);
			bDoorOpen = false;
			inside.material = closedInside;
			outside.material = closedOutside;
		}
		if ((Input.GetMouseButtonDown(0) || DaldiMobileInput.PrimaryClickFrame()) && Time.timeScale != 0f)
		{
			Camera main = Camera.main;
			Ray ray = main.ScreenPointToRay(new Vector3(Screen.width / 2, Screen.height / 2, 0f));
			RaycastHit hit;
			if (Physics.Raycast(ray, out hit) && hit.collider == trigger && !bDoorLocked && openingDistance > Vector3.Distance(player.position, transform.position))
			{
				if (!bDoorOpen && baldi.isActiveAndEnabled && silentOpens <= 0)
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
	}

	public void OpenDoor()
	{
		if (silentOpens <= 0 && !bDoorOpen)
		{
			myAudio.PlayOneShot(doorOpen);
		}
		SetBarrierEnabled(false);
		bDoorOpen = true;
		inside.material = openInside;
		outside.material = openOutside;
		openTime = 3f;
	}

	public void CloseDoor()
	{
		if (silentOpens <= 0)
		{
			myAudio.PlayOneShot(doorClose);
		}
		SetBarrierEnabled(true);
		bDoorOpen = false;
		inside.material = closedInside;
		outside.material = closedOutside;
	}

	private void OnTriggerStay(Collider other)
	{
		if (!bDoorLocked && other.CompareTag("NPC"))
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
