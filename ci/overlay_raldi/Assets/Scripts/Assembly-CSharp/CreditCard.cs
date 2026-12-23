using UnityEngine;

public class CreditCard : MonoBehaviour
{
	public Transform player;

	public bool beenStolen;

	public bool stolen;

	private SpriteRenderer sprite;

	private AudioSource audioDevice;

	public CurrencyScript cs;

	public GameObject cardUI;

	public GameObject returnCard;

	public MrBeastScript mrBeast;

	private void Start()
	{
		sprite = GetComponentInChildren<SpriteRenderer>();
		audioDevice = GetComponent<AudioSource>();
	}

	private void Update()
	{
		if (!(RaldiMobileInput.PrimaryClickDown() || Input.GetKeyDown(KeyCode.E)) || Time.timeScale == 0f)
		{
			return;
		}
		Camera main = Camera.main;
		if (main == null || player == null)
		{
			return;
		}
		Ray ray = main.ScreenPointToRay(new Vector3(Screen.width / 2, Screen.height / 2, 0f));
		RaycastHit hit;
		if (!Physics.Raycast(ray, out hit) || hit.transform.gameObject != base.transform.gameObject)
		{
			return;
		}
		if (Vector3.Distance(player.position, base.transform.position) > 10f)
		{
			return;
		}
		stolen = !stolen;
		if (stolen)
		{
			beenStolen = true;
		}
		if (sprite != null)
		{
			sprite.enabled = !stolen;
		}
		if (cardUI != null)
		{
			cardUI.SetActive(stolen);
		}
		if (returnCard != null)
		{
			returnCard.SetActive(!stolen);
		}
		if (mrBeast != null && stolen)
		{
			mrBeast.readyForChallenge = true;
		}
	}

	private void StopClip()
	{
		if (audioDevice != null)
		{
			audioDevice.Stop();
		}
	}
}
