using TMPro;
using UnityEngine;

public class JumpRopeScript : MonoBehaviour
{
	public TMP_Text jumpCount;
	public Animator rope;
	public CameraScript cs;
	public PlayerScript ps;
	public PlaytimeScript playtime;
	public GameObject mobileIns;
	public int jumps;
	public int maxJumps;
	public float jumpDelay;
	public float ropePosition;
	public bool ropeHit;
	public bool jumpStarted;

	private void OnEnable()
	{
		jumpDelay = 0.5f;
		ropeHit = true;
		jumps = 0;
		if (ps != null && ps.gc != null && ps.gc.mode == "random")
		{
			maxJumps = Random.Range(1, 10);
		}
		if (jumpCount != null)
		{
			jumpCount.text = "0/" + maxJumps;
		}
		if (cs != null)
		{
			cs.jumpHeight = 0f;
		}
		if (playtime != null && playtime.audioDevice != null)
		{
			playtime.audioDevice.PlayOneShot(playtime.aud_ReadyGo);
		}
	}

	private void Update()
	{
		if (jumpDelay > 0f)
		{
			jumpDelay -= Time.deltaTime;
		}
		else if (!jumpStarted)
		{
			jumpStarted = true;
			ropePosition = 0.5f;
			if (rope != null)
			{
				rope.Play("ActivateJumpRope");
			}
			ropeHit = false;
		}
		if (ropePosition > 0f)
		{
			ropePosition -= Time.deltaTime;
		}
		else if (!ropeHit)
		{
			RopeHit();
		}
	}

	private void RopeHit()
	{
		ropeHit = true;
		if (cs != null)
		{
			if (cs.jumpHeight > 0.2f)
			{
				Success();
			}
			else if (ps != null)
			{
				ps.hurt(1);
			}
		}
		jumpStarted = false;
	}

	private void Success()
	{
		if (playtime != null && playtime.audioDevice != null)
		{
			playtime.audioDevice.Stop();
			if (playtime.aud_Numbers != null && jumps < playtime.aud_Numbers.Length)
			{
				playtime.audioDevice.PlayOneShot(playtime.aud_Numbers[jumps]);
			}
		}
		jumps++;
		if (jumpCount != null)
		{
			jumpCount.text = jumps + "/" + maxJumps;
		}
		jumpDelay = 0.25f;
		if (jumps >= maxJumps)
		{
			if (playtime != null && playtime.audioDevice != null)
			{
				playtime.audioDevice.Stop();
				playtime.audioDevice.PlayOneShot(playtime.aud_Congrats);
			}
			if (ps != null)
			{
				ps.DeactivateJumpRope();
			}
		}
	}

	private void Fail()
	{
		if (ps != null)
		{
			ps.hurt(1);
		}
	}
}
