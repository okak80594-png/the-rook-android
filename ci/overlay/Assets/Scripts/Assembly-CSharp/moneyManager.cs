using TMPro;
using UnityEngine;

public class moneyManager : MonoBehaviour
{
	public GameControllerScript gc;

	public float money;

	public TMP_Text monText;

	public AudioSource aud;

	public AudioClip coinSfx;

	public AudioClip depositSfx;

	public LiveReactionScipt reaction;

	public float multiplier = 1f;

	private void Start()
	{
		updateCounter();
	}

	public void giveMon(float ammount = 1f)
	{
		money += ammount * multiplier;
		aud.PlayOneShot(coinSfx);
		if (reaction)
		{
			reaction.StartCoroutine(reaction.ChangeChannelForTime("kromer"));
		}
		updateCounter();
	}

	public void updateCounter()
	{
		monText.text = "x" + money.ToString();
	}

	private void Update()
	{
		if (!(Input.GetMouseButtonDown(0) || DaldiMobileInput.PrimaryClickFrame()))
		{
			return;
		}
		if (Time.timeScale == 0f)
		{
			return;
		}
		Ray ray = Camera.main.ScreenPointToRay(new Vector3(Screen.width / 2, Screen.height / 2, 0f));
		RaycastHit hit;
		if (!Physics.Raycast(ray, out hit))
		{
			return;
		}
		if (money >= 1f)
		{
			if (hit.collider.name == "BSODAMachine" && Vector3.Distance(gc.playerTransform.position, hit.transform.position) <= 10f)
			{
				money -= 1f;
				updateCounter();
				gc.CollectItem(4);
				if (aud != null)
				{
					aud.PlayOneShot(depositSfx);
				}
			}
			else if (hit.collider.name == "ZestyMachine" && Vector3.Distance(gc.playerTransform.position, hit.transform.position) <= 10f)
			{
				money -= 1f;
				updateCounter();
				gc.CollectItem(1);
				if (aud != null)
				{
					aud.PlayOneShot(depositSfx);
				}
			}
			else if (hit.collider.name == "RandomMachine" && Vector3.Distance(gc.playerTransform.position, hit.transform.position) <= 10f)
			{
				money -= 1f;
				updateCounter();
				gc.CollectItem(Random.Range(0, gc.itemTypes.Length));
				if (aud != null)
				{
					aud.PlayOneShot(depositSfx);
				}
			}
			else if (hit.collider.name == "PayPhone" && Vector3.Distance(gc.playerTransform.position, hit.transform.position) <= 10f)
			{
				hit.collider.gameObject.GetComponent<TapePlayerScript>().Play();
				money -= 1f;
				updateCounter();
				if (aud != null)
				{
					aud.PlayOneShot(depositSfx);
				}
			}
		}
		if (money >= 2f && hit.collider.name == "BeerMachine" && Vector3.Distance(gc.playerTransform.position, hit.transform.position) <= 10f)
		{
			money -= 2f;
			updateCounter();
			gc.CollectItem(13);
			if (aud != null)
			{
				aud.PlayOneShot(depositSfx);
			}
		}
	}
}
