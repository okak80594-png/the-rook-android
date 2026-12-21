using UnityEngine;

public class explosionScript : MonoBehaviour
{
	private GameControllerScript gc;
	private float timer;
	public GameObject grave;
	public GameObject blood;
	public GameObject OllieDeath;
	private bool boomed;

	private void Start()
	{
		GameObject obj = GameObject.Find("GameController");
		if (obj != null)
		{
			gc = obj.GetComponent<GameControllerScript>();
		}
	}

	private void Update()
	{
		if (timer > 0f)
		{
			timer -= Time.deltaTime;
			return;
		}
		if (boomed)
		{
			Destroy(gameObject);
			return;
		}
		boomed = true;
		timer = 0.95f;
	}

	private void OnTriggerEnter(Collider col)
	{
		if (boomed || col == null)
		{
			return;
		}
		if (col.CompareTag("NPC"))
		{
			GameObject prefab = null;
			if (col.name == "OllieCutout")
			{
				prefab = OllieDeath;
			}
			else
			{
				SaveLoadSystem sl = FindObjectOfType<SaveLoadSystem>();
				if (sl != null && sl.Data != null && sl.Data.bloodEffects)
				{
					prefab = blood;
				}
			}
			if (prefab != null && col.gameObject != null)
			{
				Instantiate(prefab, col.gameObject.transform.position + Vector3.up * 2f, Quaternion.identity);
			}
			if (gc != null)
			{
				gc.killedNpcs.Add(gc.StartCoroutine(gc.killNPC(col.gameObject, grave)));
			}
		}
		else if (col.CompareTag("Player"))
		{
			PlayerScript ps = col.GetComponent<PlayerScript>();
			if (ps != null)
			{
				ps.hurt(1);
			}
		}
	}
}
