using System;
using UnityEngine;

public class PlaceableBlockageScript : MonoBehaviour
{
	[Serializable]
	public class wallType
	{
		[SerializeField]
		public Material mat;

		[SerializeField]
		public AudioClip audio;
	}

	public Transform blockagePreview;

	public GameObject blockagePrefab;

	public Transform camera;

	public wallType[] wallTypes;

	private void OnEnable()
	{
		if (blockagePreview != null && blockagePreview.gameObject != null)
		{
			blockagePreview.gameObject.SetActive(true);
		}
	}

	public void PlaceWall()
	{
		GameObject obj = UnityEngine.Object.Instantiate(blockagePrefab, blockagePreview.position, blockagePreview.rotation);
		Renderer[] renderers = obj.GetComponentsInChildren<Renderer>(true);
		int n = UnityEngine.Random.Range(0, wallTypes.Length);
		for (int i = 0; i < renderers.Length; i++)
		{
			renderers[i].material = wallTypes[n].mat;
		}
		AudioSource aud = obj.GetComponent<AudioSource>();
		if (aud != null)
		{
			aud.PlayOneShot(wallTypes[n].audio);
		}
		blockagePreview.gameObject.SetActive(false);
		base.enabled = false;
	}

	private void LateUpdate()
	{
		if (camera == null || blockagePreview == null)
		{
			return;
		}
		Vector3 pos = camera.position;
		Vector3 fwd = camera.forward;
		Vector3 target = new Vector3(Mathf.Round((pos.x + fwd.x * 10f) / 5f) * 5f, Mathf.Round((pos.y + fwd.y * 10f) / 5f) * 5f, pos.z);
		blockagePreview.position = target;
		blockagePreview.LookAt(camera.position);
		float y = Mathf.Round(blockagePreview.eulerAngles.y / 90f) * 90f + 180f;
		blockagePreview.rotation = Quaternion.Euler(0f, y, 0f);
	}

	private void OnDisable()
	{
		if (blockagePreview != null && blockagePreview.gameObject != null)
		{
			blockagePreview.gameObject.SetActive(false);
		}
	}
}
