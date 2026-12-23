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
		allTextures = null;
		string[] posterFiles = new string[0];
		bool extra = PlayerPrefs.GetInt("ExtraRandomPosters", 0) == 1;
		if (extra)
		{
			allTextures = Resources.FindObjectsOfTypeAll<Texture2D>();
		}
		else if (Directory.Exists(postersFolderPath))
		{
			try
			{
				posterFiles = Directory.GetFiles(postersFolderPath, "*.png");
			}
			catch (System.Exception)
			{
				posterFiles = new string[0];
			}
		}
		if ((allTextures == null || allTextures.Length == 0) && posterFiles.Length == 0)
		{
			return;
		}
		GameObject[] array = FindObjectsOfType<GameObject>();
		List<GameObject> list = new List<GameObject>();
		for (int i = 0; i < array.Length; i++)
		{
			GameObject obj = array[i];
			if (obj == null || string.IsNullOrEmpty(obj.name) || !obj.name.Contains("Wall"))
			{
				continue;
			}
			Renderer renderer = obj.GetComponent<Renderer>();
			if (renderer != null)
			{
				Material[] mats = renderer.materials;
				if (mats != null && mats.Length == 1)
				{
					list.Add(obj);
				}
			}
		}
		for (int i = 0; i < list.Count; i++)
		{
			int j = Random.Range(i, list.Count);
			GameObject tmp = list[i];
			list[i] = list[j];
			list[j] = tmp;
		}
		int max = Mathf.Min(list.Count, 8);
		int count = Random.Range(0, max + 1);
		for (int i = 0; i < count; i++)
		{
			AddPosterMaterialToWall(list[i], posterFiles);
		}
	}

	private void AddPosterMaterialToWall(GameObject wall, string[] posterFiles)
	{
		if (wall == null)
		{
			return;
		}
		Renderer component = wall.GetComponent<Renderer>();
		if (component == null)
		{
			return;
		}
		Material material = new Material(Shader.Find("Legacy Shaders/Transparent/Cutout/Diffuse"));
		Texture2D texture2D = null;
		if (allTextures != null && allTextures.Length > 0)
		{
			texture2D = allTextures[Random.Range(0, allTextures.Length)];
		}
		if (texture2D == null)
		{
			return;
		}
		material.mainTexture = texture2D;
		Material[] sharedMaterials = component.materials;
		if (sharedMaterials == null)
		{
			return;
		}
		Material[] array = new Material[sharedMaterials.Length + 1];
		for (int i = 0; i < sharedMaterials.Length; i++)
		{
			array[i] = sharedMaterials[i];
		}
		array[sharedMaterials.Length] = material;
		component.materials = array;
	}
}
