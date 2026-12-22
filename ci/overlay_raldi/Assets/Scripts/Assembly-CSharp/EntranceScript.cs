using UnityEngine;

public class EntranceScript : MonoBehaviour
{
	public GameControllerScript gc;

	public Material map;

	public MeshRenderer wall;

	public bool up;

	private AudioSource audioDevice;

	public AudioClip aud_Switch;

	private SubtitleManager sm;

	private void Start()
	{
		audioDevice = GetComponent<AudioSource>();
		sm = FindObjectOfType<SubtitleManager>();
	}

	public void Lower()
	{
		Vector3 position = base.transform.position;
		position.y = -10f;
		base.transform.position = position;
		if (gc != null && gc.finaleMode && map != null && wall != null)
		{
			wall.material = map;
		}
		if (up)
		{
			if (audioDevice != null && aud_Switch != null)
			{
				audioDevice.PlayOneShot(aud_Switch);
			}
			if (sm != null && aud_Switch != null)
			{
				sm.Add3DSubtitle("*THUNK*", 0.75f, Color.white, base.transform, audioDevice);
			}
			up = false;
		}
	}

	public void Raise()
	{
		Vector3 position = base.transform.position;
		position.y = 0f;
		base.transform.position = position;
		up = true;
	}
}
