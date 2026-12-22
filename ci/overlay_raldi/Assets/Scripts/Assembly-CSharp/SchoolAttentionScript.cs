using System.Collections.Generic;
using UnityEngine;

public class SchoolAttentionScript : MonoBehaviour
{
	private MeshRenderer meshRenderer;

	private void Start()
	{
		meshRenderer = GetComponent<MeshRenderer>();
		if (meshRenderer == null)
		{
			Debug.LogError("MeshRenderer component not found on this GameObject.");
			return;
		}
		if (PlayerPrefs.GetInt("WindowSeeThrough", 0) == 1)
		{
			RemovePoster();
		}
	}

	private void RemovePoster()
	{
		if (!(meshRenderer == null))
		{
			Material[] materials = meshRenderer.materials;
			if (materials != null && materials.Length > 1)
			{
				List<Material> list = new List<Material>();
				for (int i = 1; i < materials.Length; i++)
				{
					list.Add(materials[i]);
				}
				meshRenderer.materials = list.ToArray();
			}
		}
	}
}
