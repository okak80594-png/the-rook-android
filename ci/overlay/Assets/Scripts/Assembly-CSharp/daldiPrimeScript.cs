using System.Collections;
using UnityEngine;
using UnityEngine.AI;

public class daldiPrimeScript : MonoBehaviour
{
	public GameControllerScript gc;
	public DaldiPrimeBossFightController bc;
	public Transform player;
	public NavMeshAgent agent;
	public AudioClip[] boos_Hits;
	public AudioClip boos_Heel;
	public AudioClip boos_no;
	public float poseDelay;
	private AudioSource audioDevice;
	private float poseTime = 1f;
	private float prevDelay = 1.25f;
	public float midiSpeed;
	private bool refreshMusic;
	public bool isHit;
	public SpriteRenderer sprite;
	public Sprite[] norm;
	public Sprite hurg;
	public Sprite dladi;

	private void Start()
	{
		midiSpeed = 1f;
		if (norm != null && norm.Length > 0 && sprite != null)
		{
			sprite.sprite = norm[0];
		}
		audioDevice = GetComponent<AudioSource>();
		agent = GetComponent<NavMeshAgent>();
	}

	private void FixedUpdate()
	{
		if (player != null && agent != null)
		{
			agent.SetDestination(player.position + new Vector3(Random.Range(-2, 2), 0f, Random.Range(-2, 2)));
		}
	}

	private void Update()
	{
		if (poseTime > 0f && poseDelay > 0f)
		{
			poseTime -= Time.deltaTime;
		}
		else if (poseDelay > 0f && norm != null && norm.Length > 0 && sprite != null)
		{
			Sprite next = norm[Random.Range(0, norm.Length)];
			int guard = 0;
			while (next == sprite.sprite && norm.Length > 1 && guard < 20)
			{
				next = norm[Random.Range(0, norm.Length)];
				guard++;
			}
			sprite.sprite = next;
			poseTime = poseDelay;
		}

		if (isHit)
		{
			if (bc != null && bc.bossMusic != null)
			{
				bc.bossMusic.Tempo = 0.001f;
			}
			refreshMusic = false;
			return;
		}
		if (bc == null)
		{
			return;
		}
		if (bc.BossHealth == 1)
		{
			if (bc.bossMusic != null)
			{
				bc.bossMusic.Tempo = 0.001f;
			}
			refreshMusic = false;
			return;
		}
		if (!refreshMusic)
		{
			if (bc.bossMusic != null && bc.bossMusicDrums != null)
			{
				bc.bossMusic.Seek(bc.bossMusicDrums.Ticks);
			}
			refreshMusic = true;
		}
		if (bc.bossMusic != null)
		{
			bc.bossMusic.Tempo = midiSpeed;
		}
		if (bc.bossMusicDrums != null)
		{
			bc.bossMusicDrums.Tempo = midiSpeed;
		}
	}

	public void OnTriggerStay(Collider col)
	{
		if (col == null)
		{
			return;
		}
		ProjectileScript proj = col.GetComponent<ProjectileScript>();
		if (!col.CompareTag("throw") || proj == null || !proj.Thrown)
		{
			return;
		}
		Destroy(col.gameObject);
		if (proj.currentDamage == 0)
		{
			if (bc != null)
			{
				bc.comboTime += 5f;
			}
			if (audioDevice != null && boos_no != null)
			{
				audioDevice.PlayOneShot(boos_no);
			}
			return;
		}
		if (bc == null)
		{
			return;
		}
		if (sprite != null && boos_Hits != null && bc.daldiHits > 0 && boos_Hits.Length > 0)
		{
			AudioClip clip = boos_Hits[Random.Range(0, boos_Hits.Length)];
			if (proj.currentDamage > 0)
			{
				if (audioDevice != null) audioDevice.PlayOneShot(clip);
			}
			else if (proj.currentDamage < 0)
			{
				if (audioDevice != null && boos_Heel != null) audioDevice.PlayOneShot(boos_Heel);
			}
		}
		if (gc != null)
		{
			gc.god = true;
		}
		prevDelay = poseDelay;
		poseDelay = 0f;
		if (sprite != null)
		{
			sprite.sprite = hurg;
		}
		if (agent != null)
		{
			agent.isStopped = true;
		}
		midiSpeed += 0.025f;
		bc.BossHurt(proj.currentDamage);
		StopAllCoroutines();
		StartCoroutine(AfterHit());
	}

	private IEnumerator AfterHit()
	{
		yield return new WaitForSeconds(1f);
		if (sprite != null)
		{
			sprite.color = Color.white;
		}
		if (gc != null)
		{
			gc.god = false;
		}
		if (sprite != null && norm != null && norm.Length > 0)
		{
			sprite.sprite = norm[0];
		}
		if (bc != null && bc.BossHealth > 0)
		{
			poseDelay = Mathf.Clamp(prevDelay - 0.025f, 0.1f, 2f);
			if (agent != null)
			{
				agent.isStopped = false;
			}
			isHit = false;
			if (agent != null)
			{
				agent.speed += 2.25f;
			}
			if (bc.daldiHits <= 1 && agent != null)
			{
				agent.isStopped = true;
				agent.speed = 0f;
			}
		}
	}
}
