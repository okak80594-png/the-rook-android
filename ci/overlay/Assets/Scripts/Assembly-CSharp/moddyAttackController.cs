using System.Collections;
using UnityEngine;

public class moddyAttackController : MonoBehaviour
{
	public ModdyFightController mod;
	private int attackID;
	public GameObject gasterBlast;
	private float attackSpeed;
	private GameObject funniBlastIHaveToPutHereBcImStupid;
	private Vector3 helpMeThisIsNotFunny;
	private float howManyVarsDoIHaveToMakeForThisOneAttack;

	private void OnEnable()
	{
		attackSpeed = 0f;
		attackID = Random.Range(0, 3);
		if (attackID == 0)
		{
			StartCoroutine(doAtk2BcImLazyToFindABetterOptionOKLetsGo());
		}
		else if (attackID == 1)
		{
			StartCoroutine(AttackSweep());
		}
		else
		{
			StartCoroutine(AttackSpin());
		}
	}

	private Vector3 BoxCenter()
	{
		if (mod != null && mod.box != null) return mod.box.position;
		return transform.position;
	}

	private Vector3 HeartPos()
	{
		if (mod != null && mod.heart != null) return mod.heart.transform.position;
		return transform.position;
	}

	private IEnumerator AttackSweep()
	{
		float t = 0f;
		for (int i = 0; i < 6; i++)
		{
			Vector3 c = BoxCenter();
			float x = c.x + Mathf.Lerp(-180f, 180f, (i % 3) / 2f);
			float y = c.y + ((i % 2 == 0) ? 60f : -60f);
			SpawnWasterBlaster(new Vector3(x, y, c.z), 0.55f, 1.2f);
			t = 0f;
			while (t < 0.45f && mod != null)
			{
				t += Time.deltaTime;
				yield return null;
			}
		}
		yield return new WaitForSeconds(2f);
	}

	private IEnumerator AttackSpin()
	{
		helpMeThisIsNotFunny = BoxCenter();
		if (gasterBlast != null)
		{
			funniBlastIHaveToPutHereBcImStupid = Instantiate(gasterBlast, helpMeThisIsNotFunny + new Vector3(90f, 0f, 0f), Quaternion.identity, transform);
			funniBlastIHaveToPutHereBcImStupid.SetActive(true);
		}
		float t = 0f;
		while (t < 5f && mod != null)
		{
			t += Time.deltaTime;
			yield return null;
		}
		if (funniBlastIHaveToPutHereBcImStupid != null) Destroy(funniBlastIHaveToPutHereBcImStupid);
	}

	private IEnumerator doAtk2BcImLazyToFindABetterOptionOKLetsGo()
	{
		Vector3 c = BoxCenter();
		for (int i = 0; i < 4; i++)
		{
			float angle = i * 90f * 0.017453292f;
			Vector3 p = c + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * 130f;
			SpawnWasterBlaster(p, 0.6f, 1.1f);
			Vector3 h = HeartPos();
			Vector3 edge = new Vector3(Mathf.Clamp(h.x - 80f, c.x - 200f, c.x + 200f), h.y, c.z);
			SpawnWasterBlaster(edge, 0.9f, 0.7f);
			yield return new WaitForSeconds(0.35f);
		}
		yield return new WaitForSeconds(2.2f);
	}

	private void Update()
	{
		if (attackSpeed > 0f)
		{
			attackSpeed -= Time.deltaTime;
		}
		if (attackID == 2 && funniBlastIHaveToPutHereBcImStupid != null)
		{
			Vector3 diff = funniBlastIHaveToPutHereBcImStupid.transform.position - helpMeThisIsNotFunny;
			diff.z = 0f;
			if (diff.sqrMagnitude > 0.01f)
			{
				Quaternion q = Quaternion.AngleAxis(140f * Time.deltaTime, Vector3.forward);
				funniBlastIHaveToPutHereBcImStupid.transform.position = helpMeThisIsNotFunny + q * diff;
				float a = Mathf.Atan2(diff.y, diff.x) * 57.29578f;
				funniBlastIHaveToPutHereBcImStupid.transform.rotation = Quaternion.Euler(0f, 0f, a);
			}
		}
	}

	public GameObject SpawnWasterBlaster(Vector3 Pos, float delay = 0.5f, float stay = 1.5f)
	{
		if (gasterBlast == null) return null;
		GameObject go = Instantiate(gasterBlast, Pos, Quaternion.identity, transform);
		go.SetActive(true);
		wasterBlaster wb = go.GetComponent<wasterBlaster>();
		if (wb != null)
		{
			wb.delay = delay;
			wb.stay = stay;
		}
		return go;
	}

	public void sansFlash(float time = 0.25f)
	{
		if (mod != null)
		{
			mod.StartCoroutine(mod.snasFlash(time));
		}
	}
}
