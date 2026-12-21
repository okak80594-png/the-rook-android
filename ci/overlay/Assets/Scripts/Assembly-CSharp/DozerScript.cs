using System.Collections;
using UnityEngine;
using UnityEngine.Video;

public class DozerScript : MonoBehaviour
{
	private float cooldownTime;
	public AudioSource dozySound;
	public Animator dozerImag;
	public VideoPlayer Jumpscare;
	public bool hurtMove;
	public PlayerScript ps;

	private void Start()
	{
		cooldownTime = Random.Range(10f, 15f);
		if (Jumpscare != null)
		{
			Jumpscare.loopPointReached += endJumpscare;
		}
	}

	private void Update()
	{
		if (hurtMove && ps != null && ps._Input != null && ps._Input.MoveInput != Vector2.zero)
		{
			if (Jumpscare != null)
			{
				Jumpscare.gameObject.SetActive(true);
			}
		}
		if (cooldownTime > 0f)
		{
			cooldownTime -= Time.deltaTime;
		}
		else
		{
			StartCoroutine(Seein());
			cooldownTime = Random.Range(10f, 15f);
		}
	}

	public IEnumerator Seein()
	{
		if (dozySound != null)
		{
			dozySound.Play();
		}
		if (dozerImag != null)
		{
			dozerImag.gameObject.SetActive(true);
		}
		yield return new WaitForSeconds(1.25f);
		if (dozySound != null)
		{
			dozySound.Stop();
		}
		if (dozerImag != null)
		{
			dozerImag.Play("See");
		}
		hurtMove = true;
		yield return new WaitForSeconds(0.25f);
		hurtMove = false;
		if (dozerImag != null)
		{
			dozerImag.gameObject.SetActive(false);
		}
	}

	public void endJumpscare(VideoPlayer vid)
	{
		if (ps != null)
		{
			ps.hurt(1);
		}
		if (Jumpscare != null)
		{
			Jumpscare.gameObject.SetActive(false);
		}
	}
}
