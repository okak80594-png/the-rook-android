using UnityEngine;

public class NanaScript : MonoBehaviour
{
	private AudioSource audioDevice;

	public AudioClip[] nanaSounds;

	public bool reverse;

	private Vector3 previous;

	private Collider nanaCollider;

	public float timer;

	public bool moved;

	private void Start()
	{
		audioDevice = GetComponent<AudioSource>();
		nanaCollider = GetComponent<Collider>();
		previous = base.transform.position;
	}

	private void FixedUpdate()
	{
		if (base.transform.position != previous)
		{
			moved = true;
			timer = 0f;
			previous = base.transform.position;
		}
		else
		{
			moved = false;
			timer += Time.fixedDeltaTime;
		}
	}

	public void PlaySound(int id)
	{
		if (audioDevice != null && nanaSounds != null && id >= 0 && id < nanaSounds.Length && nanaSounds[id] != null)
		{
			audioDevice.PlayOneShot(nanaSounds[id]);
		}
	}
}
