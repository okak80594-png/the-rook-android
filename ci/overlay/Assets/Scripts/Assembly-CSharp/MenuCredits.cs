using System;
using UnityEngine;

public class MenuCredits : MonoBehaviour
{
	[Serializable]
	public class creditThing
	{
		[SerializeField]
		public float x;

		[SerializeField]
		public Color bgColorA;

		[SerializeField]
		public Color bgColorB;
	}

	public creditThing[] credits;

	public float nextX;

	public Color nextBgColA;

	public Color nextBgColB;

	public float speed;

	private int index;

	public Transform TheMenu;

	public GameObject forwardButton;

	public GameObject backButton;

	public MeshRenderer background;

	private void Start()
	{
		if (credits != null && index >= 0 && index < credits.Length && credits[index] != null)
		{
			nextX = credits[index].x;
			nextBgColA = credits[index].bgColorA;
			nextBgColB = credits[index].bgColorB;
		}
	}

	private void FixedUpdate()
	{
		if (TheMenu == null)
		{
			return;
		}
		float t = Mathf.Clamp01(speed);
		Vector3 pos = TheMenu.localPosition;
		pos.x = Mathf.Lerp(pos.x, nextX, t);
		TheMenu.localPosition = pos;
		if (background != null)
		{
			Material mat = background.material;
			if (mat != null)
			{
				Color a = mat.GetColor("_ColorA");
				mat.SetColor("_ColorA", Color.Lerp(a, nextBgColA, t));
				Color b = mat.GetColor("_ColorB");
				mat.SetColor("_ColorB", Color.Lerp(b, nextBgColB, t));
			}
		}
	}

	public void GoForward()
	{
		index++;
		if (credits != null && index >= 0 && index < credits.Length && credits[index] != null)
		{
			nextX = credits[index].x;
			nextBgColA = credits[index].bgColorA;
			nextBgColB = credits[index].bgColorB;
			if (backButton != null)
			{
				backButton.SetActive(true);
			}
			if (index == credits.Length - 1 && forwardButton != null)
			{
				forwardButton.SetActive(false);
			}
		}
	}

	public void GoBack()
	{
		index--;
		if (credits != null && index >= 0 && index < credits.Length && credits[index] != null)
		{
			nextX = credits[index].x;
			nextBgColA = credits[index].bgColorA;
			nextBgColB = credits[index].bgColorB;
			if (forwardButton != null)
			{
				forwardButton.SetActive(true);
			}
		}
		if (index == 0 && backButton != null)
		{
			backButton.SetActive(false);
		}
	}
}
