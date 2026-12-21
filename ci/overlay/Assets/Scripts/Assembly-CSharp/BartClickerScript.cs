using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BartClickerScript : MonoBehaviour
{
	public int barts;
	public int bpc;
	public int bps;
	public TMP_Text text;
	public Image bartImage;
	private bool hasRefreshed;
	private float timer;
	public GameObject BartSelectPrefab;
	public Transform BartSelectParent;
	public GameObject BartClickerMenu;
	public GameObject BartSelectorMenu;
	public AudioSource Aud;
	public AudioClip[] bartClickVoices;
	private GameObject bartParticle;
	private Transform particleHolder;
	private GameObject circle;

	private void Start()
	{
		if (barts < 0) barts = 0;
		if (bpc <= 0) bpc = 1;
		timer = 1f;
		hasRefreshed = false;
		if (BartSelectorMenu != null) BartSelectorMenu.SetActive(false);
		if (BartClickerMenu != null) BartClickerMenu.SetActive(true);
		UpdateText();
		RefreshBartSelector();
	}

	private void UpdateText()
	{
		if (text != null)
		{
			text.text = barts + "\n" + bpc + " per click\n" + bps + " per second";
		}
	}

	private void Update()
	{
		if (circle != null)
		{
			circle.transform.Rotate(new Vector3(0f, 0f, -90f * Time.unscaledDeltaTime));
		}
		if (bps > 0)
		{
			timer -= Time.unscaledDeltaTime;
			if (timer <= 0f)
			{
				timer += 1f;
				barts += bps;
				UpdateText();
			}
		}
	}

	public void Exit()
	{
		if (BartClickerMenu != null) BartClickerMenu.SetActive(true);
		if (BartSelectorMenu != null) BartSelectorMenu.SetActive(false);
	}

	public void clickBart()
	{
		barts += bpc;
		UpdateText();
		EmitParticle();
		if (Aud != null && bartClickVoices != null && bartClickVoices.Length > 0)
		{
			Aud.PlayOneShot(bartClickVoices[Random.Range(0, bartClickVoices.Length)]);
		}
		CheckIfNotRefresh();
	}

	private void EmitParticle()
	{
		if (bartParticle == null || particleHolder == null) return;
		GameObject p = Instantiate(bartParticle, particleHolder);
		p.transform.localPosition = new Vector3(Random.Range(-60f, 60f), Random.Range(-30f, 30f), 0f);
		p.SetActive(true);
		StartCoroutine(ParticleTimer(p));
	}

	private IEnumerator ParticleTimer(GameObject particle)
	{
		float t = 0f;
		float life = 0.5f;
		Vector3 start = particle.transform.localPosition;
		while (t < life && particle != null)
		{
			t += Time.unscaledDeltaTime;
			particle.transform.localPosition = start + new Vector3(0f, t * 180f, 0f);
			yield return null;
		}
		if (particle != null) Destroy(particle);
	}

	public void addBpc(int amount)
	{
		bpc += amount;
		UpdateText();
	}

	public void addBps(int amount)
	{
		bps += amount;
		UpdateText();
	}

	public void SelectBart(Sprite Bart)
	{
		if (bartImage != null && Bart != null) bartImage.sprite = Bart;
		Exit();
	}

	public void CheckIfNotRefresh()
	{
		if (barts >= 100 && !hasRefreshed)
		{
			hasRefreshed = true;
			RefreshBartSelector();
		}
	}

	public void RefreshBartSelector()
	{
		if (BartSelectParent == null || BartSelectPrefab == null) return;
		for (int i = BartSelectParent.childCount - 1; i >= 0; i--)
		{
			Destroy(BartSelectParent.GetChild(i).gameObject);
		}
		for (int i = 0; i < 6; i++)
		{
			GameObject go = Instantiate(BartSelectPrefab, BartSelectParent);
			go.SetActive(true);
			Image img = go.GetComponentInChildren<Image>();
			Button btn = go.GetComponentInChildren<Button>();
			if (btn != null)
			{
				btn.onClick.AddListener(delegate
				{
					if (img != null) SelectBart(img.sprite);
				});
			}
		}
	}
}
