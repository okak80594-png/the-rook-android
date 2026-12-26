using System;
using TMPro;
using UnityEngine;

public class JumpRopeScript : MonoBehaviour
{
	public bool ropeinvis;
	public GameObject Smoothcamera;
	private int targetJumps = 5;
	public TMP_Text jumpCount;
	public Animator rope;
	public CameraScript cs;
	public CameraScript cs2;
	public PlayerScript ps;
	public PlaytimeScript playtime;
	public int jumps;
	public float jumpDelay;
	public float ropePosition;
	public bool ropeHit;
	public bool jumpStarted;

	private void OnEnable()
	{
		GameControllerScript gc = GameControllerScript.current;
		if (gc == null) return;
		if (transform.localScale.sqrMagnitude < 0.01f) transform.localScale = Vector3.one;
		bool hard = gc.mode == "hard";
		if (rope != null) rope.SetBool("Hard Mode", hard);
		targetJumps = hard ? 10 : UnityEngine.Random.Range(5, 10);
		jumpDelay = 1f;
		ropeHit = true;
		jumpStarted = false;
		jumps = 0;
		if (cs != null) cs.jumpHeight = 0f;
		if (cs2 != null) cs2.jumpHeight = 0f;
		if (playtime != null)
		{
			if (playtime.audioDevice != null) playtime.audioDevice.PlayOneShot(playtime.aud_ReadyGo);
			playtime.jumpRopeStarted = false;
		}
		if (jumpCount != null)
		{
			jumpCount.text = 0 + "/" + targetJumps + "\nDont fail,\nor its kidnapping time for you!\nTap LOOK BEHIND to jump!";
		}
	}

	private void Update()
	{
		GameControllerScript gc = GameControllerScript.current;
		if (gc == null) return;
		float speed = (float)(Convert.ToInt16(gc.mode == "hard") + 1);
		if (jumpDelay > 0f)
		{
			jumpDelay -= Time.deltaTime * speed;
		}
		else if (!jumpStarted && !ropeinvis)
		{
			jumpStarted = true;
			ropePosition = 1f;
			if (rope != null) rope.SetTrigger("ActivateJumpRope");
			ropeHit = false;
		}
		if (ropePosition > 0f)
		{
			ropePosition -= Time.deltaTime * speed;
		}
		else if (!ropeHit)
		{
			RopeHit();
		}
	}

	private void RopeHit()
	{
		ropeHit = true;
		GameControllerScript gc = GameControllerScript.current;
		float limit = 0.2f / (float)(Convert.ToInt16(gc != null && gc.mode == "hard") + 1);
		bool useCs = Smoothcamera == null || !Smoothcamera.activeSelf;
		float height = 0f;
		if (useCs)
		{
			if (cs != null) height = cs.jumpHeight;
		}
		else if (cs2 != null)
		{
			height = cs2.jumpHeight;
		}
		if (height <= limit)
		{
			Fail();
		}
		else
		{
			Success();
		}
		jumpStarted = false;
	}

	private void Success()
	{
		if (playtime == null || ps == null) return;
		if (playtime.audioDevice != null)
		{
			playtime.audioDevice.Stop();
			if (playtime.aud_Numbers != null && jumps >= 0 && jumps < playtime.aud_Numbers.Length && playtime.aud_Numbers[jumps] != null)
			{
				playtime.audioDevice.PlayOneShot(playtime.aud_Numbers[jumps]);
			}
		}
		jumps++;
		if (jumpCount != null)
		{
			jumpCount.text = jumps + "/" + targetJumps + "\nDont fail,\nor its kidnapping time for you!\nTap LOOK BEHIND to jump!";
		}
		jumpDelay = 0.1f;
		if (jumps >= targetJumps)
		{
			GameControllerScript gc = GameControllerScript.current;
			if (gc != null) gc.GiveScore(300);
			if (playtime.audioDevice != null)
			{
				playtime.audioDevice.Stop();
				if (playtime.aud_Congrats != null) playtime.audioDevice.PlayOneShot(playtime.aud_Congrats);
			}
			// Cooldown after a successful rope so Van Man can't instantly re-engage.
			playtime.playCool = Mathf.Max(playtime.playCool, 10f);
			playtime.jumpRopeStarted = false;
			playtime.isKidnapped = false;
			playtime.kidnapTime = 0f;
			ps.DeactivateJumpRope();
		}
	}

	private void Fail()
	{
		if (playtime == null || ps == null) return;
		if (playtime.audioDevice != null) playtime.audioDevice.Stop();
		ps.DeactivateJumpRope();
		playtime.isKidnapped = true;
		playtime.kidnapTime = 15f;
	}
}
