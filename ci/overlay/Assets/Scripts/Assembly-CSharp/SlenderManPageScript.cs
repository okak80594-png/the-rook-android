using UnityEngine;

public class SlenderManPageScript : MonoBehaviour
{
	public float openingDistance;
	public SlendermanController Slen;
	public AILocationSelectorScript wanderer;
	public Transform player;
	private SpriteRenderer sprite;
	public Sprite[] SecretPages;
	private Camera cam;
	public AudioSource aud;
	public AudioClip pagePickup;

	private void Start()
	{
		if (Slen != null)
		{
			aud = Slen.GetComponent<AudioSource>();
		}
		sprite = GetComponent<SpriteRenderer>();
		cam = Camera.main;
		if (wanderer != null)
		{
			wanderer.GetNewTargetHallway();
			transform.position = wanderer.transform.position + Vector3.up * 4f;
		}
		if (Random.Range(0, 250) == 2 && SecretPages != null && SecretPages.Length > 0 && sprite != null)
		{
			sprite.sprite = SecretPages[Random.Range(0, SecretPages.Length)];
		}
	}

	private void Update()
	{
		if (!DaldiMobileInput.PrimaryClickDown() || Time.timeScale == 0f || cam == null)
		{
			return;
		}
		Ray ray = cam.ScreenPointToRay(new Vector3(Screen.width / 2f, Screen.height / 2f, 0f));
		RaycastHit hit;
		bool hitNotebook = Physics.Raycast(ray, out hit) && hit.transform != null && hit.transform.CompareTag("Notebook");
		if (player != null && openingDistance > Vector3.Distance(player.position, transform.position) && hitNotebook)
		{
			if (Slen != null)
			{
				if (Slen.collectionStarted)
				{
					Slen.pagesCollected++;
					Slen.UpdateCounterText();
					if (Slen.pagesCollected >= Slen.pagesToCollect)
					{
						if (Slen.slend != null && Slen.slend.isFuckinMad && Slen.StaticSource != null && Slen.StaticSource.volume > 0f && Slen.gc != null)
						{
							Slen.gc.unlockTask(0);
						}
						Slen.EndCollect();
					}
				}
			}
			if (aud != null) aud.PlayOneShot(pagePickup);
			Destroy(gameObject);
		}
	}

	private void FixedUpdate()
	{
		if (cam == null || sprite == null)
		{
			return;
		}
		bool highlight = false;
		if (player != null && openingDistance >= Vector3.Distance(player.position, transform.position))
		{
			Ray ray = cam.ScreenPointToRay(new Vector3(Screen.width / 2f, Screen.height / 2f, 0f));
			RaycastHit hit;
			if (Physics.Raycast(ray, out hit) && hit.collider != null && hit.collider.gameObject == gameObject)
			{
				highlight = true;
			}
		}
		Material mat = sprite.material;
		if (mat != null)
		{
			mat.SetFloat("_OutlineThickness", highlight ? 0.1f : 0f);
		}
	}
}
