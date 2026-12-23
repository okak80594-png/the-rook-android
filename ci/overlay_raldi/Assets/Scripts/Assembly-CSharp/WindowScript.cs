using UnityEngine;

public class WindowScript : MonoBehaviour
{
	public bool enableOffMeshScript;

	public bool broken;

	public MeshRenderer window_In;

	public MeshRenderer window_Out;

	public MeshCollider meshCollider_In;

	public MeshCollider meshCollider_Out;

	public Material window_Broken;

	private SubtitleManager sm;

	public GameControllerScript gc;

	private void Start()
	{
		sm = FindObjectOfType<SubtitleManager>();
	}

	public void BreakWindow(bool hear)
	{
		if (broken)
		{
			return;
		}
		broken = true;
		if (window_In != null && window_Broken != null)
		{
			window_In.material = window_Broken;
		}
		if (window_Out != null && window_Broken != null)
		{
			window_Out.material = window_Broken;
		}
		if (meshCollider_In != null)
		{
			meshCollider_In.enabled = false;
		}
		if (meshCollider_Out != null)
		{
			meshCollider_Out.enabled = false;
		}
		if (sm != null)
		{
			sm.Add3DSubtitle("*Glass breaks!*", 1f, Color.white, base.transform);
		}
		AudioSource src = GetComponent<AudioSource>();
		if (src != null)
		{
			src.Play();
		}
		if (hear && gc != null)
		{
			gc.Hear(base.transform.position, 1f);
		}
	}

	public void OnTriggerEnter(Collider other)
	{
		if (other != null && other.CompareTag("Player"))
		{
			BreakWindow(true);
		}
	}

	public void Update()
	{
	}
}
