using UnityEngine;

public class NPCEnabler : MonoBehaviour
{
	public GameObject[] npcs;

	public string[] npcNames;

	public bool[] npcDefaults;

	private void Awake()
	{
		if (npcs == null)
		{
			Debug.LogWarning("NPCEnabler: array size mismatch nyaaa :3");
			return;
		}
		if (npcNames == null)
		{
			Debug.LogWarning("NPCEnabler: array size mismatch nyaaa :3");
			return;
		}
		if (npcDefaults == null)
		{
			Debug.LogWarning("NPCEnabler: array size mismatch nyaaa :3");
			return;
		}
		if (npcs.Length != npcNames.Length || npcs.Length != npcDefaults.Length)
		{
			Debug.LogWarning("NPCEnabler: array size mismatch nyaaa :3");
		}
		for (int i = 0; i < npcs.Length; i++)
		{
			if (i >= npcNames.Length || i >= npcDefaults.Length)
			{
				break;
			}
			int value = PlayerPrefs.GetInt(npcNames[i], npcDefaults[i] ? 1 : 0);
			if (npcs[i] != null)
			{
				npcs[i].SetActive(value == 1);
			}
		}
	}

	private void OnDisable()
	{
		if (npcs == null)
		{
			return;
		}
		for (int i = 0; i < npcs.Length; i++)
		{
			if (npcs[i] != null)
			{
				npcs[i].SetActive(false);
			}
		}
	}
}
