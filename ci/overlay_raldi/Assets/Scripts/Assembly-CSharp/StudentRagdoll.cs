using System.Collections;
using UnityEngine;

public class StudentRagdoll : MonoBehaviour
{
	public AudioSource audioDevice;

	public AudioClip[] aud_Screams;

	public CharacterController cc;

	public GameControllerScript gc;

	[SerializeField]
	private float gameOverTimer = 1f;

	public PlayerScript ps;

	private SubtitleManager sm;

	private void Start()
	{
		if (gc == null)
		{
			gc = FindObjectOfType<GameControllerScript>();
		}
		if (ps == null)
		{
			ps = FindObjectOfType<PlayerScript>();
		}
		sm = FindObjectOfType<SubtitleManager>();
		if (audioDevice != null && aud_Screams != null && aud_Screams.Length > 0)
		{
			AudioClip audioClip = aud_Screams[Random.Range(0, aud_Screams.Length)];
			audioDevice.PlayOneShot(audioClip);
			if (sm != null && audioClip != null)
			{
				sm.Add3DSubtitle("*Scream!*", audioClip.length, Color.white, base.transform, audioDevice);
			}
		}
		StartCoroutine(KeepTheHudOff());
	}

	private IEnumerator KeepTheHudOff()
	{
		yield break;
	}

	private void Update()
	{
		if (gameOverTimer > 0f)
		{
			gameOverTimer -= Time.deltaTime;
			if (gameOverTimer <= 0f && ps != null && !ps.gameOver)
			{
				ps.GameOver("Baldi");
			}
		}
	}
}
