using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class BsodaEffectScript : MonoBehaviour
{
	private NavMeshAgent agent;

	[HideInInspector]
	public Vector3 otherVelocity;

	[HideInInspector]
	public bool inBsoda;

	private float failSave;

	[HideInInspector]
	public bool inNoSquee;

	private float noSqueeFailSave;

	public bool slipping;

	private SubtitleManager sm;

	public int bananas;

	public Vector3 direction;

	public GameObject gumWad;

	public int gums;

	public AudioClip aud_Splat;

	public GameControllerScript gc;

	public Sprite stun;

	public Sprite gumSprite;

	private List<GameObject> gumWads;

	private List<Transform> goinBananas;

	public bool forceMuffle;

	private AudioSource audioDevice;

	private void Start()
	{
		agent = GetComponent<NavMeshAgent>();
		audioDevice = GetComponent<AudioSource>();
		sm = FindObjectOfType<SubtitleManager>();
		if (gc == null) gc = FindObjectOfType<GameControllerScript>();
		gumWads = new List<GameObject>();
		goinBananas = new List<Transform>();
	}

	private void Update()
	{
		if (inBsoda && agent != null)
		{
			agent.velocity = otherVelocity;
			failSave -= Time.deltaTime;
			if (failSave <= 0f) inBsoda = false;
		}
		if (inNoSquee)
		{
			noSqueeFailSave -= Time.deltaTime;
			if (noSqueeFailSave <= 0f) inNoSquee = false;
		}
		if (slipping && agent != null)
		{
			agent.velocity = direction;
		}
	}

	private void OnTriggerEnter(Collider other)
	{
		if (other == null) return;
		if (other.CompareTag("Player") && agent != null && !slipping)
		{
			if (gums > 0)
			{
				gums--;
				StartCoroutine(Gum(other.gameObject));
			}
			else if (bananas > 0 && goinBananas.Count > 0)
			{
				bananas--;
				Transform banana = goinBananas[0];
				goinBananas.RemoveAt(0);
				if (banana != null) StartCoroutine(NanaPeel(banana));
			}
		}
	}

	private void OnTriggerStay(Collider other)
	{
		if (other == null) return;
		if (other.CompareTag("BSODA") || other.CompareTag("Bsoda"))
		{
			inBsoda = true;
			Rigidbody component = other.GetComponent<Rigidbody>();
			if (component != null)
			{
				otherVelocity = component.velocity;
			}
			else if (agent != null)
			{
				otherVelocity = other.transform.forward * agent.speed * 1.5f;
			}
			failSave = 1f;
		}
		if (other.name == "Gotta Sweep" && agent != null)
		{
			inBsoda = true;
			NavMeshAgent component2 = other.GetComponent<NavMeshAgent>();
			otherVelocity = other.transform.forward * agent.speed * 0.1f + ((component2 != null) ? component2.velocity : Vector3.zero);
			failSave = 1f;
		}
		if (other.CompareTag("NoSquee") || other.name.Contains("NoSquee"))
		{
			inNoSquee = true;
			noSqueeFailSave = 1f;
		}
	}

	private void OnTriggerExit(Collider other)
	{
		if (other == null) return;
		if (other.CompareTag("BSODA") || other.CompareTag("Bsoda") || other.name == "Gotta Sweep") inBsoda = false;
		if (other.CompareTag("NoSquee") || other.name.Contains("NoSquee")) inNoSquee = false;
	}

	private IEnumerator FourStun()
	{
		yield return new WaitForSeconds(4f);
	}

	private IEnumerator NanaPeel(Transform banana)
	{
		if (agent == null) yield break;
		slipping = true;
		agent.enabled = false;
		direction = (base.transform.position - banana.position).normalized * 15f;
		if (direction.sqrMagnitude < 0.01f) direction = base.transform.forward * 15f;
		yield return new WaitForSeconds(1f);
		if (agent != null)
		{
			agent.enabled = true;
			agent.Warp(base.transform.position);
		}
		slipping = false;
		banana.gameObject.SetActive(false);
	}

	private void PostSlipping(Transform banana)
	{
		slipping = false;
		if (banana != null) banana.gameObject.SetActive(false);
	}

	private IEnumerator Gum(GameObject gum)
	{
		if (agent == null) yield break;
		agent.speed = 0f;
		Vector3 pos = base.transform.position;
		gum.transform.position = pos + base.transform.forward * 0.5f;
		yield return new WaitForSeconds(5f);
		if (agent != null) agent.speed = 5f;
		if (gum != null) gum.SetActive(false);
	}

	private void OnDisable()
	{
		if (agent != null) agent.enabled = true;
	}
}
