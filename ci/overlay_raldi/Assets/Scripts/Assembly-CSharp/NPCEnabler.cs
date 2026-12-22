using UnityEngine;

public class NPCEnabler : MonoBehaviour
{
	public GameObject[] npcs;

	public string[] npcNames;

	public bool[] npcDefaults;

	private void Awake()
	{
		ApplyNPCStates();
	}

	private void OnDisable()
	{
		ApplyNPCStates();
	}

	private void ApplyNPCStates()
	{
		if (npcs == null)
		{
			return;
		}
		for (int i = 0; i < npcs.Length; i++)
		{
			if (npcs[i] == null)
			{
				continue;
			}
			bool flag = (i < npcDefaults.Length) ? npcDefaults[i] : true;
			if (npcNames != null && i < npcNames.Length && !string.IsNullOrEmpty(npcNames[i]))
			{
				flag = PlayerPrefs.GetInt("NPC_" + npcNames[i], flag ? 1 : 0) == 1;
			}
			npcs[i].SetActive(flag);
		}
	}
}
