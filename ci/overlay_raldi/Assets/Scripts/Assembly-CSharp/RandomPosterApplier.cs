using System.Collections.Generic;
using System.IO;
using UnityEngine;

public class RandomPosterApplier : MonoBehaviour
{
	private string postersFolderPath;

	private Texture2D[] allTextures;

	private void Start()
	{
		postersFolderPath = Path.Combine(Application.streamingAssetsPath, "Posters");
		GameObject[] array = FindObjectsOfType<GameObject>();
		List<GameObject> list = new List<GameObject>();
		for (int i = 0; i < array.Length; i++)
		{
			if (array[i] != null && array[i].GetComponent<Renderer>() != null)
			{
				list.Add(array[i]);
			}
		}
		string[] array2 = new string[0];
		if (PlayerPrefs.GetInt("ExtraRandomPosters", 0) == 1 && Directory.Exists(postersFolderPath))
		{
			array2 = Directory.GetFiles(postersFolderPath, "*.png");
		}
		if (array2.Length == 0)
		{
			allTextures = Resources.FindObjectsOfTypeAll<Texture2D>();
		}
		for (int j = 0; j < list.Count; j++)
		{
			if (list[j].GetComponent<Renderer>().materials.Length == 1)
			{
				AddPosterMaterialToWall(list[j], array2);
			}
		}
	}

	private void AddPosterMaterialToWall(GameObject wall, string[] posterFiles)
	{
		Renderer component = wall.GetComponent<Renderer>();
		if (component == null)
		{
			return;
		}
		Material material = new Material(Shader.Find("Legacy Shaders/Transparent/Cutout/Diffuse"));
		Texture2D texture2D = null;
		if (texture2D == null && allTextures != null && allTextures.Length > 0)
		{
			texture2D = allTextures[Random.Range(0, allTextures.Length)];
		}
		if (texture2D != null)
		{
			material.mainTexture = texture2D;
		}
		Material[] sharedMaterials = component.materials;
		List<Material> list = new List<Material>();
		if (sharedMaterials != null)
		{
			list.AddRange(sharedMaterials);
		}
		list.Add(material);
		component.materials = list.ToArray();
	}
}
