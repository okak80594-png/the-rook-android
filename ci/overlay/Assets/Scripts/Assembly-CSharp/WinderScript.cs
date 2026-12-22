using UnityEngine;
using UnityEngine.AI;

public class WinderScript : MonoBehaviour
{
	public BaldiScript baldiScrpt;

	public GameControllerScript gc;

	public MeshCollider innerWindowTrigger;

	public MeshCollider outterWindowTrigger;

	public MeshRenderer inner;

	public MeshRenderer outer;

	public Material inBokeMat;

	public Material outBokeMat;

	public AudioSource aud;

	public AudioClip breakSound;

	private NavMeshObstacle inNav;

	private NavMeshObstacle outNav;

	public bool boken;

	public bool objectaskWinder;

	private void Awake()
	{
		if (aud == null)
		{
			aud = GetComponent<AudioSource>();
		}
		if (inner != null)
		{
			inNav = inner.GetComponent<NavMeshObstacle>();
		}
		if (outer != null)
		{
			outNav = outer.GetComponent<NavMeshObstacle>();
		}
		if (PlayerPrefs.GetString("CurrentMode") == "Prime")
		{
			if (inNav != null)
			{
				inNav.enabled = false;
			}
			if (outNav != null)
			{
				outNav.enabled = false;
			}
		}
		else if (objectaskWinder)
		{
			boke(false);
		}
	}

	public void boke(bool alert = true)
	{
		if (boken)
		{
			return;
		}
		boken = true;
		if (aud != null)
		{
			aud.PlayOneShot(breakSound);
		}
		if (inner != null)
		{
			inner.material = inBokeMat;
		}
		if (outer != null)
		{
			outer.material = outBokeMat;
		}
		if (innerWindowTrigger != null)
		{
			innerWindowTrigger.enabled = false;
		}
		if (outterWindowTrigger != null)
		{
			outterWindowTrigger.enabled = false;
		}
		if (inNav != null)
		{
			inNav.enabled = false;
		}
		if (outNav != null)
		{
			outNav.enabled = false;
		}
		if (inner != null)
		{
			WinderScript w = inner.GetComponent<WinderScript>();
			if (w != null)
			{
				w.boken = true;
			}
		}
		if (outer != null)
		{
			WinderScript w2 = outer.GetComponent<WinderScript>();
			if (w2 != null)
			{
				w2.boken = true;
			}
		}
		if (alert && baldiScrpt != null && baldiScrpt.isActiveAndEnabled)
		{
			baldiScrpt.Hear(transform.position, 4f);
		}
	}

	public void OnTriggerEnter(Collider col)
	{
		if (col == null)
		{
			return;
		}
		if (col.CompareTag("NPC"))
		{
			if (gc != null && gc.mode == "Prime")
			{
				boke(false);
			}
		}
		if (col.CompareTag("Player") && gc != null && gc.player != null && gc.player.stamina > 0f)
		{
			Renderer glass = inner != null ? (Renderer)inner : outer;
			if (glass != null)
			{
				Bounds b = glass.bounds;
				Vector3 p = col.bounds.center;
				float dy = 0f;
				if (p.y < b.min.y) dy = b.min.y - p.y;
				else if (p.y > b.max.y) dy = p.y - b.max.y;
				float dx = 0f;
				if (p.x < b.min.x) dx = b.min.x - p.x;
				else if (p.x > b.max.x) dx = p.x - b.max.x;
				float dz = 0f;
				if (p.z < b.min.z) dz = b.min.z - p.z;
				else if (p.z > b.max.z) dz = p.z - b.max.z;
				if (dx * dx + dy * dy + dz * dz > 0.36f)
				{
					return;
				}
			}
			boke(true);
		}
	}
}
