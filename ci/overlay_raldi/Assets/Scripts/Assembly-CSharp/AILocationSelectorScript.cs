using UnityEngine;

public class AILocationSelectorScript : MonoBehaviour
{
	private enum WanderType
	{
		Hallway = 0,
		Room = 1
	}

	private int id;

	public Transform[] floorTeleport;

	public Transform[] floorRoom;

	public Transform[] floorPrincipal;

	public Transform[] floorHallway;

	public Transform[] floorQuarter;

	public Transform[] floorPhonty;

	public Transform[] floorDetention;

	public Transform[] floorAll;

	public AmbienceScript ambience;

	public int entranceNumber;

	public EntranceScript[] entrances;

	public GameControllerScript gc;

	public GameObject dotPack;

	public QuarterSpawnScript quarter;

	private WanderType wander;

	private void Awake()
	{
		wander = WanderType.Hallway;
		if (ambience == null) ambience = FindObjectOfType<AmbienceScript>();
		if (gc == null) gc = FindObjectOfType<GameControllerScript>();
	}

	public void ActivatePacmanMode()
	{
		wander = WanderType.Room;
		if (gc != null && dotPack != null && !dotPack.activeSelf)
		{
			dotPack.SetActive(true);
		}
	}

	public void GetNewTarget()
	{
		Wander(wander);
	}

	public void GetNewTargetHallway()
	{
		Wander(WanderType.Hallway);
	}

	public void GetNewTargetAll()
	{
		ChooseFrom(floorAll);
	}

	public void GetNewTargetPrincipal()
	{
		ChooseFrom(floorPrincipal);
	}

	public void QuarterExclusive()
	{
		ChooseFrom(floorQuarter);
	}

	public void Phonty()
	{
		ChooseFrom(floorPhonty);
	}

	public void GetNewTargetDetention()
	{
		ChooseFrom(floorDetention);
	}

	public void Playtime(Transform playtime)
	{
		if (playtime != null)
		{
			base.transform.position = playtime.position;
		}
	}

	public void CraftersTarget()
	{
		Wander(WanderType.Room);
	}

	public void CraftersTargetBaldi()
	{
		Wander(WanderType.Hallway);
	}

	public void Teleport()
	{
		ChooseFrom(floorTeleport);
	}

	private Transform[] FindObjectsWithMaterial(string materialName)
	{
		Renderer[] array = FindObjectsOfType<Renderer>();
		System.Collections.Generic.List<Transform> list = new System.Collections.Generic.List<Transform>();
		for (int i = 0; i < array.Length; i++)
		{
			if (array[i] != null && array[i].material != null && array[i].material.name == materialName)
			{
				list.Add(array[i].transform);
			}
		}
		return list.ToArray();
	}

	private Transform[] FindObjectsWithMaterials(string[] materialNames)
	{
		if (materialNames == null) return new Transform[0];
		Renderer[] array = FindObjectsOfType<Renderer>();
		System.Collections.Generic.List<Transform> list = new System.Collections.Generic.List<Transform>();
		for (int i = 0; i < array.Length; i++)
		{
			if (array[i] == null || array[i].material == null) continue;
			for (int j = 0; j < materialNames.Length; j++)
			{
				if (array[i].material.name == materialNames[j])
				{
					list.Add(array[i].transform);
					break;
				}
			}
		}
		return list.ToArray();
	}

	private void Wander(WanderType w)
	{
		Transform[] array = null;
		switch (w)
		{
			case WanderType.Room: array = (floorRoom != null && floorRoom.Length > 0) ? floorRoom : floorAll; break;
			default: array = (floorHallway != null && floorHallway.Length > 0) ? floorHallway : floorAll; break;
		}
		ChooseFrom(array);
	}

	private void ChooseFrom(Transform[] array)
	{
		if (array == null || array.Length == 0) return;
		id = Random.Range(0, array.Length);
		Transform transform = array[id];
		if (transform != null)
		{
			base.transform.position = transform.position;
		}
		if (ambience != null) ambience.PlayAudio();
	}
}
