using UnityEngine;

public class SlotMachineScript : MonoBehaviour
{
	public GameObject white1;

	public GameObject white2;

	public GameObject white3;

	public SpriteRenderer item1;

	public SpriteRenderer item2;

	public SpriteRenderer item3;

	public GameControllerScript gc;

	private AudioSource audioDevice;

	public AudioClip aud_Won;

	public AudioClip aud_Lost;

	public AudioClip aud_WOW;

	public GameObject item;

	public PickupScript item1Ass;

	public PickupScript item2Ass;

	public PickupScript item3Ass;

	private void Start()
	{
		audioDevice = GetComponent<AudioSource>();
		if (gc == null) gc = FindObjectOfType<GameControllerScript>();
		ResetSlotMachine();
	}

	private void ResetSlotMachine()
	{
		if (white1 != null) white1.SetActive(false);
		if (white2 != null) white2.SetActive(false);
		if (white3 != null) white3.SetActive(false);
		if (item1Ass != null) item1Ass.gameObject.SetActive(false);
		if (item2Ass != null) item2Ass.gameObject.SetActive(false);
		if (item3Ass != null) item3Ass.gameObject.SetActive(false);
	}

	public void Use()
	{
		if (gc == null) return;
		int num = Random.Range(0, 8);
		if (Random.value < 0.1f)
		{
			SpawnItems(num);
			if (audioDevice != null && aud_WOW != null) audioDevice.PlayOneShot(aud_WOW);
		}
		else
		{
			SpawnItem(num);
			if (audioDevice != null && aud_Won != null) audioDevice.PlayOneShot(aud_Won);
		}
	}

	private void SpawnItem(int itemID)
	{
		PickupScript pickupScript = item1Ass;
		if (pickupScript == null && item != null)
		{
			GameObject gameObject = Instantiate(item, base.transform.position, base.transform.rotation);
			pickupScript = gameObject.GetComponent<PickupScript>();
		}
		if (pickupScript != null)
		{
			pickupScript.ChangeID(itemID);
			pickupScript.gameObject.SetActive(true);
		}
	}

	private void SpawnItems(int itemID)
	{
		SpawnItem(itemID);
		if (item2Ass != null) { item2Ass.ChangeID(itemID); item2Ass.gameObject.SetActive(true); }
		if (item3Ass != null) { item3Ass.ChangeID(itemID); item3Ass.gameObject.SetActive(true); }
	}
}
