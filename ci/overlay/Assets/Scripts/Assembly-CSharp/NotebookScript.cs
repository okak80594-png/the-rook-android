using UnityEngine;

public class NotebookScript : MonoBehaviour
{
	public float openingDistance;

	public GameControllerScript gc;

	public BaldiScript bsc;

	public float respawnTime;

	public bool up;

	public Transform player;

	public GameObject learningGame;

	public AudioSource audioDevice;

	private SpriteRenderer sprite;

	private Camera cam;

	private void Start()
	{
		up = true;
		sprite = GetComponent<SpriteRenderer>();
		cam = Camera.main;
		if (PlayerPrefs.GetInt("Freerun", 0) == 1)
		{
			Object.Destroy(base.gameObject);
		}
	}

	private void Update()
	{
		if (gc.mode == "endless" || gc.mode == "Jazz")
		{
			if (respawnTime > 0f)
			{
				if ((base.transform.position - player.position).magnitude > 60f)
				{
					respawnTime -= Time.deltaTime;
				}
			}
			else if (!up)
			{
				base.transform.position = new Vector3(base.transform.position.x, 4f, base.transform.position.z);
				up = true;
				if (audioDevice != null)
				{
					audioDevice.Play();
				}
			}
		}
		if ((Input.GetMouseButtonDown(0) || DaldiMobileInput.PrimaryClickFrame()) && Time.timeScale != 0f)
		{
			Ray ray = Camera.main.ScreenPointToRay(new Vector3((float)(Screen.width / 2), (float)(Screen.height / 2), 0f));
			RaycastHit raycastHit;
			if (Physics.Raycast(ray, out raycastHit) && raycastHit.transform.tag == "Notebook" && openingDistance > Vector3.Distance(player.position, base.transform.position))
			{
				base.transform.position = new Vector3(base.transform.position.x, -20f, base.transform.position.z);
				up = false;
				respawnTime = 120f;
				gc.CollectNotebook();
			}
		}
	}

	private void FixedUpdate()
	{
		Ray ray = cam.ScreenPointToRay(new Vector3((float)(Screen.width / 2), (float)(Screen.height / 2), 0f));
		RaycastHit raycastHit;
		Physics.Raycast(ray, out raycastHit);
		if (raycastHit.transform != null && openingDistance >= Vector3.Distance(player.position, base.transform.position))
		{
			if (raycastHit.collider.gameObject == base.gameObject)
			{
				sprite.material.SetFloat("_OutlineThickness", 2f);
			}
			else
			{
				sprite.material.SetFloat("_OutlineThickness", 0f);
			}
		}
		else
		{
			sprite.material.SetFloat("_OutlineThickness", 0f);
		}
	}

	public void Respawn()
	{
		base.transform.position = new Vector3(base.transform.position.x, 4f, base.transform.position.z);
		up = true;
		if (audioDevice != null)
		{
			audioDevice.Play();
		}
	}

	public void Despawn()
	{
		base.transform.position = new Vector3(base.transform.position.x, -20f, base.transform.position.z);
		up = false;
	}
}
