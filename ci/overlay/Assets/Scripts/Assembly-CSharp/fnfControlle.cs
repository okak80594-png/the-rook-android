using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class fnfControlle : MonoBehaviour
{
	public InputManager _Input;
	public Transform[] arrows;
	public int hp = 100;
	public Slider hpSlid;
	public float timer = 3f;
	public PNMScript pmn;
	public AudioSource music;
	[SerializeField]
	private Transform upcomingArrowHolder;

	private void OnEnable()
	{
		if (music != null)
		{
			music.Play();
		}
		hp = 100;
		_Input = InputManager.Current != null ? InputManager.Current : FindObjectOfType<InputManager>();
		StartCoroutine(spawnNoteWithDelay(0, 2f));
		StartCoroutine(spawnNoteWithDelay(3, 2.5f));
		StartCoroutine(spawnNoteWithDelay(0, 3f));
		StartCoroutine(spawnNoteWithDelay(3, 3.5f));
		StartCoroutine(spawnNoteWithDelay(0, 4f));
		StartCoroutine(spawnNoteWithDelay(3, 4.5f));
	}

	private float Axis(string name)
	{
		try
		{
			return Input.GetAxis(name);
		}
		catch
		{
			if (name == "Forward")
			{
				return (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) ? 1f : 0f) - (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) ? 1f : 0f);
			}
			return (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1f : 0f) - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f);
		}
	}

	private void Update()
	{
		if (timer > 0f)
		{
			timer -= Time.deltaTime;
		}
		float fwd = Axis("Forward");
		if (fwd == -1f)
		{
			hit(2);
		}
		else if (fwd == 1f)
		{
			hit(3);
		}
		float strafe = Axis("Strafe");
		if (strafe == -1f)
		{
			hit(1);
		}
		else if (strafe == 1f)
		{
			hit(4);
		}
	}

	private void SpawnNote(int arrow)
	{
		if (upcomingArrowHolder != null)
		{
			Transform child = upcomingArrowHolder.GetChild(arrow);
			Transform clone = Instantiate(child, upcomingArrowHolder);
			if (clone != null)
			{
				clone.gameObject.SetActive(true);
				Rigidbody2D rb = clone.GetComponent<Rigidbody2D>();
				if (rb != null)
				{
					rb.simulated = true;
				}
			}
		}
	}

	private IEnumerator spawnNoteWithDelay(int arrow, float time)
	{
		timer += time;
		yield return new WaitForSeconds(time);
		SpawnNote(arrow);
	}

	private void hit(int arrow)
	{
		if (arrows == null || arrow < 0 || arrow >= arrows.Length || arrows[arrow] == null)
		{
			return;
		}
		Vector2 pos = arrows[arrow].position;
		Collider2D[] hits = Physics2D.OverlapCircleAll(pos, 50f);
		if (hits != null && hits.Length > 0)
		{
			Debug.Log("hit");
			for (int i = 0; i < hits.Length; i++)
			{
				if (hits[i] != null)
				{
					Destroy(hits[i].gameObject);
				}
			}
		}
	}

	public void hurt()
	{
	}
}
