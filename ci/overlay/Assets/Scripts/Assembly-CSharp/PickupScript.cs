using UnityEngine;

public class PickupScript : MonoBehaviour
{
	private int oldID;

	public int itemID;

	private ItemType ogItem;

	public ItemType thisItem;

	public bool gameboy;

	public GameControllerScript gc;

	public Transform player;

	public AudioSource audioDevice;

	public AudioClip pickupSound;

	private SpriteRenderer sprite;

	private Camera cam;

	[ContextMenu("Set")]
	public void SetItem()
	{
		if (gc != null && gc.itemTypes != null && itemID >= 0 && itemID < gc.itemTypes.Length)
		{
			thisItem = gc.itemTypes[itemID];
		}
	}

	private void Start()
	{
		ogItem = thisItem;
		sprite = GetComponent<SpriteRenderer>();
		cam = Camera.main;
	}

	private void Update()
	{
		if (!(Input.GetMouseButtonDown(0) || DaldiMobileInput.PrimaryClickFrame()) || Time.timeScale == 0f || cam == null)
		{
			return;
		}
		Ray ray = cam.ScreenPointToRay(new Vector3(Screen.width / 2, Screen.height / 2, 0f));
		RaycastHit hit;
		if (!Physics.Raycast(ray, out hit))
		{
			return;
		}
		if (hit.transform == null || hit.transform.name != transform.name || player == null)
		{
			return;
		}
		if (gc == null || Vector3.Distance(player.position, transform.position) > gc.pickupDistance)
		{
			return;
		}
		if (!gameboy)
		{
			if (thisItem == null)
			{
				return;
			}
			if (thisItem.ID == 5)
			{
				if (gc.mm != null)
				{
					gc.mm.giveMon(1f);
					DestroyItem();
				}
				return;
			}
			if (audioDevice != null)
			{
				audioDevice.PlayOneShot(pickupSound);
			}
			if (gc == null || gc.item == null)
			{
				return;
			}
			bool anyEmpty = gc.item.Length == 0;
			for (int i = 0; i < gc.item.Length && i < 5; i++)
			{
				if (gc.item[i] == null || gc.item[i].ID == 0)
				{
					anyEmpty = true;
					break;
				}
			}
			if (anyEmpty)
			{
				DestroyItem();
				gc.CollectItem(ogItem);
				ogItem = thisItem;
				return;
			}
			if (gc.itemSelected >= 0 && gc.itemSelected < gc.item.Length && gc.item[gc.itemSelected] != null)
			{
				thisItem = gc.item[gc.itemSelected];
				gc.LoseItem(gc.itemSelected);
				if (sprite != null && gc.itemTypes != null && thisItem != null && thisItem.ID >= 0 && thisItem.ID < gc.itemTypes.Length && gc.itemTypes[thisItem.ID] != null)
				{
					sprite.sprite = gc.itemTypes[thisItem.ID].sprite;
					if (gc.itemTypes.Length > 0 && gc.itemTypes[0] != null && sprite.sprite == gc.itemTypes[0].sprite)
					{
						DestroyItem();
					}
				}
				gc.CollectItem(ogItem);
				ogItem = thisItem;
			}
		}
		else
		{
			SaveLoadSystem sls = FindObjectOfType<SaveLoadSystem>();
			if (sls != null && sls.Data != null)
			{
				sls.Data.GotGameboy = true;
				if (gc != null)
				{
					gc.toggleGameboy();
				}
				sls.Save("Save", true);
			}
		}
	}

	private void FixedUpdate()
	{
		if (cam == null || sprite == null)
		{
			return;
		}
		Ray ray = cam.ScreenPointToRay(new Vector3(Screen.width / 2, Screen.height / 2, 0f));
		RaycastHit hit;
		if (!Physics.Raycast(ray, out hit) || hit.transform == null || player == null)
		{
			return;
		}
		float distance = Vector3.Distance(player.position, transform.position);
		bool closest = distance <= 15f && hit.collider != null && hit.collider.gameObject == gameObject;
		Material mat = sprite.material;
		if (mat != null)
		{
			mat.SetFloat("_OutlineThickness", closest ? 0.02f : 0f);
		}
	}

	public void DestroyItem()
	{
		Destroy(gameObject);
	}
}
