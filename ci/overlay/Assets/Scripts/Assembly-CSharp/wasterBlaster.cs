using UnityEngine;
using UnityEngine.UI;

public class wasterBlaster : MonoBehaviour
{
	public Image wastSprite;
	public Sprite wasteredImage;
	public float delay;
	public float stay;
	private float startStay;
	private float btimer;
	public AudioSource aud;
	public AudioClip charge;
	public AudioClip Wastered;
	public Image theBlast;
	public BoxCollider2D col;
	private bool wasted;

	private void Start()
	{
		if (aud != null)
		{
			aud.PlayOneShot(charge);
		}
		startStay = stay;
		if (theBlast != null)
		{
			Color c = theBlast.color;
			c.a = 0f;
			theBlast.color = c;
		}
	}

	private void Update()
	{
		if (delay > 0f)
		{
			delay -= Time.deltaTime;
			return;
		}
		if (!wasted)
		{
			wast();
		}
		if (stay > 0f)
		{
			stay -= Time.deltaTime;
			if (theBlast != null)
			{
				Color c = theBlast.color;
				if (btimer > 0f)
				{
					btimer -= Time.deltaTime;
				}
				else
				{
					float third = startStay / 3f;
					if (stay <= third)
					{
						c.a = Mathf.Max(0f, c.a - 0.1f);
					}
					if (stay <= third * 2f)
					{
						c.a = Mathf.Min(1f, c.a + 0.1f);
					}
					btimer = 0f;
				}
				theBlast.color = c;
			}
		}
		else
		{
			Destroy(gameObject);
		}
	}

	private void wast()
	{
		if (wasted)
		{
			return;
		}
		if (aud != null)
		{
			aud.PlayOneShot(Wastered);
		}
		if (col != null)
		{
			col.enabled = true;
		}
		if (theBlast != null)
		{
			theBlast.enabled = true;
		}
		if (wastSprite != null)
		{
			wastSprite.sprite = wasteredImage;
		}
		wasted = true;
	}
}
