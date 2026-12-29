using UnityEngine;

public class EntranceScript : MonoBehaviour
{
	public GameControllerScript gc;
	public GameObject gate;
	public GameObject trigger;
	public int Id;
	public bool IsPlus;
	public Material map;
	public MeshRenderer wall;
	private Vector3 basePos;
	private bool baseSet;

	private void Capture()
	{
		if (!baseSet)
		{
			basePos = transform.position;
			baseSet = true;
		}
	}

	private void Start()
	{
		if (gc == null) gc = GameControllerScript.Instance;
		if (gc != null) Capture();
	}

	public void Lower()
	{
		if (gc == null) gc = GameControllerScript.Instance;
		Capture();
		Transform t = gate != null ? gate.transform : transform;
		t.position = basePos + Vector3.down * 10f;
		if (wall != null && map != null) wall.material = map;
	}

	public void Raise()
	{
		if (gc == null) gc = GameControllerScript.Instance;
		Capture();
		Transform t = gate != null ? gate.transform : transform;
		t.position = basePos;
	}
}
