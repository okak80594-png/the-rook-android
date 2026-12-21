using System.Collections.Generic;
using UnityEngine;

public class PizzaTowerTrailEffect : MonoBehaviour
{
	private SpriteRenderer OGSprite;
	public int numberOfTrails;
	public float trailSpeed;
	private float trailTimer;
	public Color color;
	public List<SpriteRenderer> trails = new List<SpriteRenderer>();

	public void Start()
	{
		trailTimer = trailSpeed;
		OGSprite = GetComponent<SpriteRenderer>();
		for (int i = 0; i < numberOfTrails; i++)
		{
			GameObject obj = new GameObject("trailClone");
			obj.transform.SetParent(transform.parent);
			obj.transform.position = transform.position;
			obj.transform.rotation = transform.rotation;
			obj.transform.localScale = transform.lossyScale;
			SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
			sr.color = color;
			if (OGSprite != null)
			{
				sr.sprite = OGSprite.sprite;
			}
			trails.Add(sr);
		}
	}

	public void Update()
	{
		if (trailTimer > 0f)
		{
			trailTimer -= Time.deltaTime;
			return;
		}
		trailTimer = trailSpeed;
		if (trails != null && trails.Count > 0)
		{
			SpriteRenderer sr = trails[0];
			ResetTrail(sr.gameObject);
			trails.RemoveAt(0);
			trails.Add(sr);
		}
	}

	public SpriteRenderer ResetTrail(GameObject trail)
	{
		if (trail == null)
		{
			return null;
		}
		SpriteRenderer sr = trail.GetComponent<SpriteRenderer>();
		trail.transform.position = transform.position;
		trail.transform.rotation = transform.rotation;
		trail.transform.localScale = transform.lossyScale;
		if (sr != null)
		{
			sr.color = color;
			if (OGSprite != null)
			{
				sr.sprite = OGSprite.sprite;
			}
		}
		return sr;
	}

	private void OnDisable()
	{
		if (trails != null)
		{
			for (int i = 0; i < trails.Count; i++)
			{
				if (trails[i] != null)
				{
					trails[i].gameObject.SetActive(false);
				}
			}
		}
	}

	private void OnEnable()
	{
		if (trails != null)
		{
			for (int i = 0; i < trails.Count; i++)
			{
				if (trails[i] != null)
				{
					trails[i].gameObject.SetActive(true);
				}
			}
		}
	}
}
