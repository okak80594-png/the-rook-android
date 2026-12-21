using UnityEngine;

public class CorrectPlaneQuad : MonoBehaviour
{
	private static readonly string[] exclusions = new string[] { "Game Object Exclusion" };

	private static readonly Vector3 rotationCorrection = new Vector3(90f, 180f, 0f);

	private void Start()
	{
		MeshFilter quad = null;
		Mesh quadMesh = null;
		MeshFilter[] all = Object.FindObjectsOfType<MeshFilter>();
		foreach (MeshFilter mf in all)
		{
			if (mf != null && mf.name == "Quad")
			{
				quad = mf;
				quadMesh = mf.mesh;
				break;
			}
		}
		if (quad == null || quadMesh == null)
		{
			Debug.LogWarning("There is no Quad mesh in this project!");
			return;
		}
		foreach (MeshFilter mf in all)
		{
			if (mf == null)
			{
				continue;
			}
			string goName = mf.gameObject.name;
			if (System.Array.IndexOf(exclusions, goName) >= 0)
			{
				continue;
			}
			Mesh mesh = mf.mesh;
			if (mesh == null)
			{
				Debug.LogWarning("Mesh Filter with NULL Mesh found, please make sure your Mesh Filters all have Meshes! Mesh Filter was attached to Game Object " + goName);
				continue;
			}
			string meshName = mesh.name;
			if (meshName != null && meshName.Contains("Plane"))
			{
				mf.mesh = quadMesh;
				MeshCollider mc = mf.gameObject.GetComponent<MeshCollider>();
				if (mc != null)
				{
					mc.sharedMesh = quadMesh;
				}
				Vector3 s = mf.transform.localScale * 10f;
				mf.transform.localScale = s;
				mf.transform.Rotate(rotationCorrection);
			}
		}
	}
}
