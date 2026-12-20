using System.Collections.Generic;
using UnityEngine;

public class ProjectileScript : MonoBehaviour
{
	private PlayerScript player;

	private DaldiPrimeBossFightController dpbfc;

	private GameObject cm;

	public bool pickedUp;

	public bool Thrown;

	public int forceType;

	private Rigidbody rb;

	private AudioSource aud;

	private BsodaSparyScript bsoder;

	public SpriteRenderer sprite;

	public ProjectileType[] projTypes;

	public ProjectileType CurType;

	private int[] damages;

	public int currentDamage;

	private void Start()
	{
		damages = new int[4] { 1, -1, 0, Random.Range(-2, 3) };
		CurType = projTypes[Random.Range(0, projTypes.Length)];
		if (forceType != -9)
		{
			List<ProjectileType> list = new List<ProjectileType>(projTypes);
			ProjectileType[] array = projTypes;
			foreach (ProjectileType pt in array)
			{
				if (pt.ID != forceType)
				{
					list.Remove(pt);
				}
			}
			CurType = list[Random.Range(0, list.Count)];
		}
		sprite.sprite = CurType.sprite;
		currentDamage = damages[Mathf.Clamp(CurType.ID, 0, 4)];
		aud = GetComponent<AudioSource>();
		rb = GetComponent<Rigidbody>();
		player = GameObject.Find("Player").GetComponent<PlayerScript>();
		dpbfc = player.gc.bc;
		cm = GameObject.Find("MainCamera");
		bsoder = GetComponent<BsodaSparyScript>();
		bsoder.enabled = false;
	}

	private void Update()
	{
		if (pickedUp && !Thrown)
		{
			sprite.color = new Color(1f, 1f, 1f, 0.35f);
			Transform vt = player.playerVCam.transform;
			transform.position = vt.position + vt.forward * 5f + Vector3.up * -1.5f;
			transform.rotation = vt.rotation;
		}
		else
		{
			sprite.color = new Color(1f, 1f, 1f, 1f);
		}
		if (pickedUp && (Input.GetMouseButtonDown(0) || DaldiMobileInput.PrimaryClickFrame()) && Time.timeScale != 0f)
		{
			pickedUp = false;
			if (CurType != null && aud != null)
			{
				aud.PlayOneShot(CurType.throwSound);
			}
			if (player != null)
			{
				player.holdingObject = false;
				if (bsoder != null)
				{
					bsoder.speed += player.runSpeed;
					if (player.gc != null && player.gc.bc != null)
					{
						player.gc.bc.amoutOfProj--;
					}
				}
			}
		}
		if (Thrown && bsoder != null)
		{
			bsoder.enabled = true;
		}
	}

	private void OnTriggerStay(Collider other)
	{
		if (other == null || !other.CompareTag("Player"))
		{
			return;
		}
		if (Thrown == pickedUp)
		{
			return;
		}
		if (player == null || player.holdingObject)
		{
			return;
		}
		player.holdingObject = true;
		pickedUp = true;
		if (CurType != null && aud != null)
		{
			aud.PlayOneShot(CurType.pickupSound);
		}
		sprite.color = new Color(255f, 255f, 255f, 100f);
		if (dpbfc != null)
		{
			dpbfc.StopCoroutine("ShowInfo");
			if (CurType != null)
			{
				dpbfc.StartCoroutine(dpbfc.ShowInfo(CurType.name, CurType.desc));
			}
		}
	}
}
