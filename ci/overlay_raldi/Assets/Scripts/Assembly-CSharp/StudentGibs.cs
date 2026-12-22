using System.Collections;
using UnityEngine;

public class StudentGibs : MonoBehaviour
{
	public GameControllerScript gc;

	[SerializeField]
	private float gameOverTimer = 1f;

	public PlayerScript ps;

	public CharacterController cc;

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
		if (cc == null)
		{
			cc = GetComponent<CharacterController>();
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
