using UnityEngine;

public class PnmDarScript : MonoBehaviour
{
	public GameObject livingRoomSprite;

	public GameObject WaitSprite;

	public float waitTilOffice;

	public float waitToKill;

	public bool inOffice;

	public HarHarDarScript har;

	private void Start()
	{
		waitTilOffice = Random.Range(75f, 100f);
		waitToKill = 15f;
	}

	private void Update()
	{
		if (inOffice)
		{
			if (waitToKill > 0f)
			{
				waitToKill -= Time.deltaTime;
			}
			else if (har != null)
			{
				har.GameOver();
			}
		}
		else if (waitTilOffice > 0f)
		{
			waitTilOffice -= Time.deltaTime;
			if (waitTilOffice < 15f && livingRoomSprite != null)
			{
				livingRoomSprite.SetActive(true);
			}
		}
		else
		{
			inOffice = true;
			if (livingRoomSprite != null)
			{
				livingRoomSprite.SetActive(false);
			}
			if (WaitSprite != null)
			{
				WaitSprite.SetActive(true);
			}
		}
	}

	public void ReturnToNormal()
	{
		waitTilOffice = Random.Range(75f, 100f);
		waitToKill = 25f;
		inOffice = false;
		if (livingRoomSprite != null)
		{
			livingRoomSprite.SetActive(false);
		}
		if (WaitSprite != null)
		{
			WaitSprite.SetActive(false);
		}
	}
}
