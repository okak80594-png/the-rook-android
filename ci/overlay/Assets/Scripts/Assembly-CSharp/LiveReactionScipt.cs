using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class LiveReactionScipt : MonoBehaviour
{
	public GameControllerScript gc;
	public PlayerScript ps;
	public CameraScript cs;
	public Image reaction;
	public GameObject StaticObject;
	public Transform Daldihead;
	public Animator Animator;
	public DoorScript door;
	public moneyManager cs1;
	private double lastmon;
	private bool enabeld = true;
	private string change;
	private float staticTimer;
	public bool lockedIn;

	private bool RunHeld()
	{
		try
		{
			return Input.GetButton("Run");
		}
		catch
		{
			return Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
		}
	}

	private void FixedUpdate()
	{
		if (staticTimer > 0f)
		{
			staticTimer -= Time.deltaTime;
			if (StaticObject != null)
			{
				StaticObject.SetActive(true);
			}
		}
		else if (StaticObject != null)
		{
			StaticObject.SetActive(false);
		}
		if (!lockedIn && gc != null)
		{
			if (gc.time <= 38f)
			{
				if (gc.notebooks >= 6)
				{
					lockedIn = true;
				}
			}
			if (!lockedIn && gc.mode == "Endless" && gc.notebooks >= 50)
			{
				lockedIn = true;
			}
		}
		if (!enabeld || ps == null)
		{
			return;
		}
		string channel;
		if (ps.ChargeTime > 0f)
		{
			channel = "demo";
		}
		else if (ps.hugging)
		{
			channel = "ralsei";
		}
		else if (door != null && door.openTime > 0f)
		{
			channel = "charlie";
		}
		else if (Daldihead != null && Daldihead.gameObject.activeInHierarchy && gc != null && gc.player != null && Vector3.Distance(gc.player.transform.position, Daldihead.position) <= 35f)
		{
			channel = "DaldiHead";
		}
		else if (RunHeld() && ps.cc != null && ps.cc.velocity.magnitude > 0.1f && ps.stamina > 0f)
		{
			channel = ps.stamina > 100f ? "drive" : "run";
		}
		else
		{
			channel = lockedIn ? "lockedIn" : "idle";
		}
		StartCoroutine(ChangeChannel(channel));
	}

	public IEnumerator ChangeChannel(string idk)
	{
		if (change != idk)
		{
			if (Animator != null)
			{
				Animator.Play(idk);
			}
			staticTimer = 0.15f;
			change = idk;
		}
		yield return new WaitForSeconds(0f);
	}

	public IEnumerator ChangeChannelForTime(string idktoo)
	{
		if (PlayerPrefs.GetInt("Trans") == 1)
		{
			yield return true;
			enabeld = true;
			yield break;
		}
		enabeld = false;
		if (change != idktoo)
		{
			if (Animator != null)
			{
				Animator.Play(idktoo);
			}
			staticTimer = 0.15f;
			change = idktoo;
		}
		yield return new WaitForSeconds(5f);
		enabeld = true;
	}
}
