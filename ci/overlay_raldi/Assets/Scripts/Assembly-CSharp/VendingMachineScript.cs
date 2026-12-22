using UnityEngine;

public class VendingMachineScript : MonoBehaviour
{
	public enum MachineType
	{
		BSODA = 0,
		ZestyBar = 1,
		DietBSODA = 2
	}

	public GameControllerScript gc;

	public Transform player;

	public MeshRenderer front;

	private Material normalMaterial;

	public Material outMaterial;

	public Material crazy;

	public bool outlol;

	public bool isCrazy;

	public float reFillTime;

	public Material[] dietMaterials;

	private AudioSource audioDevice;

	public MachineType machineType;

	private SubtitleManager sm;

	public AudioClip aud_ReFill;

	private bool currencyChaos;

	private bool oppo;

	public GameObject item;

	private void Start()
	{
		audioDevice = GetComponent<AudioSource>();
		sm = FindObjectOfType<SubtitleManager>();
		if (gc == null) gc = FindObjectOfType<GameControllerScript>();
		if (front != null) normalMaterial = front.material;
		if (front != null && isCrazy && crazy != null) front.material = crazy;
		if (gc != null)
		{
			currencyChaos = gc.mode == "currencychaos";
			oppo = gc.mode == "oppo";
		}
		if (machineType == MachineType.DietBSODA && front != null && dietMaterials != null && dietMaterials.Length > 0)
		{
			outMaterial = dietMaterials[0];
			normalMaterial = dietMaterials[0];
		}
	}

	private void Update()
	{
		if (reFillTime > 0f)
		{
			reFillTime -= Time.deltaTime;
		}
	}

	public void GiveItem()
	{
		if (outlol) return;
		outlol = true;
		if (front != null && outMaterial != null) front.material = outMaterial;
		if (audioDevice != null) audioDevice.Play();
		if (gc != null)
		{
			int itemID = (int)machineType;
			if (item != null)
			{
				GameObject gameObject = Instantiate(item, base.transform.position + base.transform.forward * 1.5f, base.transform.rotation);
				PickupScript component = gameObject.GetComponent<PickupScript>();
				if (component != null)
				{
					component.ChangeID(itemID);
				}
			}
			else
			{
				gc.CollectItem(itemID);
			}
		}
		reFillTime = 10f;
	}

	public void ReFill()
	{
		outlol = false;
		if (front != null && normalMaterial != null) front.material = normalMaterial;
		if (audioDevice != null && aud_ReFill != null) audioDevice.PlayOneShot(aud_ReFill);
		if (sm != null && aud_ReFill != null) sm.Add3DSubtitle("*Refilled!*", aud_ReFill.length, Color.white, base.transform, audioDevice);
		reFillTime = 0f;
	}
}
