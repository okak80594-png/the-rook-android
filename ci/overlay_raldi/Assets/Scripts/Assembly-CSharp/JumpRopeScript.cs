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
	public float jumpDelay;
	public float ropePosition;
	public bool ropeHit;
	public bool jumpStarted;
	public TMP_Text instrcutions;
	public int jumpsRequired;
	private SubtitleManager sm;
	public int pointsToDeduct;
	public bool jumpingJacks;
	private bool wasInAir;
	private string originalInstructions;

	private void Awake()
	{
		if (instrcutions != null) originalInstructions = instrcutions.text;
	}

	private void OnEnable()
	{
		sm = FindObjectOfType<SubtitleManager>();
		ropeHit = true;
		jumps = 0;
		if (cs != null) cs.jumpHeight = 0f;
		pointsToDeduct = 0;
		if (jumpsRequired <= 0) jumpsRequired = 10;
		if (PlayerPrefs.GetInt("FUCKYOUPLAYTIME", 0) == 1 && !jumpingJacks)
		{
			if (playtime != null)
			{
				if (playtime.audioDevice != null) playtime.audioDevice.PlayOneShot(playtime.aud_Instrcutions);
				jumpDelay = playtime.aud_Instrcutions != null ? playtime.aud_Instrcutions.length : 0.7f;
				if (sm != null && playtime.aud_Instrcutions != null) sm.Add3DSubtitle("Jump rope ten times in a row. Once you do, I'll let you go! E-he-he-he!", playtime.aud_Instrcutions.length, Color.red, playtime.transform, playtime.audioDevice);
				jumpsRequired = 10;
			}
		}
		else if (playtime != null)
		{
			if (playtime.audioDevice != null) playtime.audioDevice.PlayOneShot(playtime.aud_ReadyGo);
			jumpDelay = 0.7f;
			if (sm != null && playtime.aud_ReadyGo != null) sm.Add3DSubtitle("Ready? Go!", playtime.aud_ReadyGo.length, Color.red, playtime.transform, playtime.audioDevice);
		}
		if (jumpCount != null) jumpCount.text = jumps + "/" + jumpsRequired;
	}

	private void Update()
	{
		if (instrcutions != null)
		{
			string key = PlayerPrefs.GetInt("SpaceToJump", 0) == 1 ? "Spacebar" : "Left Mouse Button";
			if (originalInstructions == null) originalInstructions = instrcutions.text;
			if (originalInstructions != null) instrcutions.text = originalInstructions.Replace("[JumpKey]", key);
		}
		if (!jumpingJacks)
		{
			if (jumpDelay > 0f) jumpDelay -= Time.deltaTime;
			else if (!jumpStarted)
			{
				jumpStarted = true;
				ropePosition = 1f;
				if (rope != null) rope.SetTrigger("ActivateJumpRope");
				ropeHit = false;
			}
			if (ropePosition > 0f) ropePosition -= Time.deltaTime * 2f;
			else if (!ropeHit)
			{
				ropeHit = true;
				if (cs != null && cs.jumpHeight >= 0.5f) Success();
				else Fail();
				jumpStarted = false;
			}
			if (jumps >= jumpsRequired)
			{
				CameraScript mainCs = Camera.main != null ? Camera.main.GetComponent<CameraScript>() : null;
				if (mainCs == null || mainCs.jumpHeight <= 0f)
				{
					if (playtime != null)
					{
						if (playtime.audioDevice != null) playtime.audioDevice.PlayOneShot(playtime.aud_Congrats);
						if (sm != null && playtime.aud_Congrats != null) sm.Add3DSubtitle("Wow! That's great! Let's play again... Sometime soon!", playtime.aud_Congrats.length, Color.red, playtime.transform, playtime.audioDevice);
					}
					if (ScoreManager.Instance != null) ScoreManager.Instance.AddScore(100 - pointsToDeduct, "Completed Playtime's jumprope minigame");
					if (ps != null) ps.DeactivateJumpRope();
				}
			}
		}
		else HandleJumpingJacks();
	}

	private void HandleJumpingJacks()
	{
		if (cs == null) return;
		bool inAir = cs.jumpHeight > 0.5f;
		if (wasInAir && !inAir)
		{
			jumps++;
			if (jumpCount != null) jumpCount.text = jumps + "/" + jumpsRequired;
			if (playtime != null)
			{
				int index = jumps - 1;
				if (playtime.aud_Numbers != null && index >= 0 && index < playtime.aud_Numbers.Length && index < 5)
				{
					AudioClip clip = playtime.aud_Numbers[index];
					if (playtime.audioDevice != null) playtime.audioDevice.PlayOneShot(clip);
					if (sm != null && clip != null) sm.Add3DSubtitle(jumps + "!", clip.length, Color.red, playtime.transform, playtime.audioDevice);
				}
			}
			if (jumps >= jumpsRequired && playtime != null)
			{
				if (playtime.audioDevice != null) playtime.audioDevice.PlayOneShot(playtime.aud_Congrats);
				if (sm != null && playtime.aud_Congrats != null) sm.Add3DSubtitle("Wow! That's great! Let's play again... Sometime soon!", playtime.aud_Congrats.length, Color.red, playtime.transform, playtime.audioDevice);
				if (ScoreManager.Instance != null) ScoreManager.Instance.AddScore(100 - pointsToDeduct, "Completed Playtime's jumping-jacks minigame");
				if (ps != null) ps.DeactivateJumpingJacks();
			}
		}
		wasInAir = inAir;
	}

	private void RopeHit()
	{
		ropeHit = true;
		if (cs != null && cs.jumpHeight >= 0.5f) Success(); else Fail();
		jumpStarted = false;
	}

	private void Success()
	{
		if (playtime != null)
		{
			int index = jumps;
			if (playtime.aud_Numbers != null && index < playtime.aud_Numbers.Length)
			{
				AudioClip clip = playtime.aud_Numbers[index];
				if (playtime.audioDevice != null) playtime.audioDevice.PlayOneShot(clip);
				jumps++;
				if (sm != null && clip != null) sm.Add3DSubtitle(jumps + "!", clip.length, Color.red, playtime.transform, playtime.audioDevice);
			}
			else jumps++;
		}
		if (jumpCount != null) jumpCount.text = jumps + "/" + jumpsRequired;
		jumpDelay = 0.7f;
	}

	private void Fail()
	{
		jumps = 0;
		if (jumpCount != null) jumpCount.text = jumps + "/" + jumpsRequired;
		jumpDelay = 1f;
		if (playtime != null)
		{
			if (playtime.audioDevice != null) playtime.audioDevice.PlayOneShot(playtime.aud_Oops);
			if (sm != null && playtime.aud_Oops != null) sm.Add3DSubtitle("Oops! You messed up!", playtime.aud_Oops.length, Color.red, playtime.transform, playtime.audioDevice);
		}
		pointsToDeduct += 25;
	}

	private string JumpBind()
	{
		string key = PlayerPrefs.GetInt("SpaceToJump", 0) == 1 ? "Spacebar" : "Left Mouse Button";
		if (originalInstructions != null && instrcutions != null) instrcutions.text = originalInstructions.Replace("[JumpKey]", key);
		return key;
	}
}
