using System.Collections;
using UnityEngine;
using UnityEngine.AI;

public class NPCClockScript : MonoBehaviour
{
	private NavMeshAgent agent;

	public Transform player;

	public bool awoken;

	private SpriteRenderer sprite;

	private void Awake()
	{
		agent = GetComponent<NavMeshAgent>();
		sprite = GetComponent<SpriteRenderer>();
	}

	private void OnEnable()
	{
		StartCoroutine(FadeIn());
	}

	private IEnumerator FadeIn()
	{
		if (sprite != null)
		{
			Color color = sprite.color;
			color.a = 0f;
			sprite.color = color;
			while (color.a < 1f)
			{
				color.a += Time.deltaTime * 2f;
				sprite.color = color;
				yield return null;
			}
			color.a = 1f;
			sprite.color = color;
		}
	}

	private void Update()
	{
		if (awoken && agent != null && player != null && agent.enabled)
		{
			agent.SetDestination(player.position);
		}
	}
}
