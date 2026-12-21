using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class HarHarDarScript : MonoBehaviour
{
	public CursorControllerScript ccs;
	public PlayerScript ps;
	public AudioSource aud;
	public AudioClip coinSnd;
	public int power;
	public int usage;
	public int clock;
	public int coins;
	public int ActiveCoins;
	public float powerDecrement;
	public float clockDecrement;
	public float SlenderTimer;
	public bool SlendingIt;
	public GameObject[] CamObj;
	public GameObject Map;
	public GameObject camTrans;
	public GameObject coin;
	public GameObject SlenderUI;
	public SwingingDoorScript LeftDoor;
	public SwingingDoorScript MiddleDoor;
	public SwingingDoorScript RightDoor;
	public PnmDarScript pnmDar;
	public Image camIcon;
	public Image usageBar;
	public Sprite[] camIconSpr;
	public Sprite[] usageSpr;
	public TMP_Text camName;
	public TMP_Text pLeftTxt;
	public TMP_Text timeTxt;
	public TMP_Text coinCount;
	public Animator CamThing;
	private bool CamOpened;
	private bool fuckassFix;
	private int CurrentCam;

	private void Start()
	{
		if (power <= 0) power = 100;
		if (powerDecrement <= 0f) powerDecrement = 0.05f;
		if (clockDecrement <= 0f) clockDecrement = 1f;
		power = 100;
		clock = 12;
		usage = 0;
		SlenderTimer = 0f;
		SlendingIt = false;
		if (Map != null) Map.SetActive(true);
		if (SlenderUI != null) SlenderUI.SetActive(false);
		if (coin != null) coin.SetActive(false);
		if (CamObj != null)
		{
			for (int i = 0; i < CamObj.Length; i++)
			{
				if (CamObj[i] != null) CamObj[i].SetActive(false);
			}
		}
		StartCoroutine(CoinSpawn());
		UpdateBar();
	}

	private void Update()
	{
		if (power > 0)
		{
			power = Mathf.Max(0, (int)(power - Mathf.Max(1, usage) * Time.deltaTime * powerDecrement));
			if (power < 0) power = 0;
		}
		if (clock > 0)
		{
			clockDecrement -= Time.deltaTime;
			if (clockDecrement <= 0f)
			{
				clockDecrement = 1f;
				clock--;
				if (clock <= 0)
				{
					if (pnmDar != null) pnmDar.ReturnToNormal();
					if (SlenderUI != null) SlenderUI.SetActive(true);
					SlendingIt = true;
				}
			}
		}
		if (SlendingIt)
		{
			SlenderTimer -= Time.deltaTime;
			if (SlenderTimer <= 0f)
			{
				GameOver();
			}
		}
		if (power <= 0 && !SlendingIt)
		{
			SlendingIt = true;
			SlenderTimer = 5f;
			if (LeftDoor != null) LeftDoor.UnlockDoor();
			if (MiddleDoor != null) MiddleDoor.UnlockDoor();
			if (RightDoor != null) RightDoor.UnlockDoor();
		}
		if (Input.GetKeyDown(KeyCode.Space) && CamOpened)
		{
			CamButton(-1);
		}
		UpdateBar();
		if (SlenderUI != null && SlendingIt)
		{
			SlenderTimer -= 0f;
		}
	}

	private IEnumerator CamAnim()
	{
		if (CamThing != null) CamThing.SetTrigger("Open");
		yield return new WaitForSeconds(0.25f);
	}

	private IEnumerator camTransAnim(int num)
	{
		if (camTrans != null)
		{
			camTrans.SetActive(true);
			yield return new WaitForSeconds(0.15f);
			camTrans.SetActive(false);
		}
		yield return null;
	}

	private IEnumerator CoinSpawn()
	{
		while (true)
		{
			yield return new WaitForSeconds(Random.Range(5f, 12f));
			if (coin != null && !coin.activeSelf && ActiveCoins < 5)
			{
				coin.SetActive(true);
				ActiveCoins++;
				UpdateBar();
				if (aud != null && coinSnd != null) aud.PlayOneShot(coinSnd);
			}
		}
	}

	public void CamButton(int num)
	{
		if (num < 0)
		{
			CamOpened = false;
			if (CamObj != null)
			{
				for (int i = 0; i < CamObj.Length; i++)
				{
					if (CamObj[i] != null) CamObj[i].SetActive(false);
				}
			}
			if (Map != null) Map.SetActive(true);
			usage = Mathf.Max(0, usage - 1);
			if (ccs != null) ccs.UnlockCursor();
			UpdateBar();
			return;
		}
		CamOpened = true;
		if (Map != null) Map.SetActive(false);
		if (CamObj != null)
		{
			for (int i = 0; i < CamObj.Length; i++)
			{
				if (CamObj[i] != null) CamObj[i].SetActive(i == num);
			}
		}
		CurrentCam = Mathf.Clamp(num, 0, Mathf.Max(0, (CamObj != null ? CamObj.Length : 1) - 1));
		if (camName != null) camName.text = "Cam " + (num + 1);
		usage = Mathf.Max(1, usage);
		StartCoroutine(camTransAnim(num));
		StartCoroutine(CamAnim());
		if (ccs != null) ccs.UnlockCursor();
		UpdateBar();
	}

	private void UpdateBar()
	{
		if (camIcon != null && camIconSpr != null && camIconSpr.Length > 0)
		{
			int idx = Mathf.Clamp(CurrentCam, 0, camIconSpr.Length - 1);
			camIcon.sprite = camIconSpr[idx];
		}
		if (usageBar != null && usageSpr != null && usageSpr.Length > 0)
		{
			int u = Mathf.Clamp(usage * (usageSpr.Length - 1) / 4, 0, usageSpr.Length - 1);
			usageBar.sprite = usageSpr[u];
		}
		if (pLeftTxt != null) pLeftTxt.text = "Power left: " + Mathf.CeilToInt(power) + "%";
		if (timeTxt != null)
		{
			int hour = Mathf.Clamp(clock, 0, 12);
			timeTxt.text = "12:" + (hour < 10 ? "0" : "") + hour + " AM";
		}
		if (coinCount != null) coinCount.text = coins.ToString();
	}

	public void GameOver()
	{
		Debug.Log("you got murdered");
		SceneManager.LoadScene("MainMenu");
	}
}
