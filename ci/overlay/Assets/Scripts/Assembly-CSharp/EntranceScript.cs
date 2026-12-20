using UnityEngine;

public class EntranceScript : MonoBehaviour
{
	public GameControllerScript gc;

	public Material map;

	public MeshRenderer wall;

	public GameObject block;

	public GameObject ExitOnlyThings;

	public void Lower()
	{
		if (block != null)
		{
			block.SetActive(true);
		}
		if (ExitOnlyThings != null)
		{
			ExitOnlyThings.SetActive(false);
		}
		if (gc != null && gc.finaleMode && wall != null)
		{
			wall.material = map;
		}
	}

	public void Raise()
	{
		if (block != null)
		{
			block.SetActive(false);
		}
		if (ExitOnlyThings != null)
		{
			ExitOnlyThings.SetActive(true);
		}
	}
}
