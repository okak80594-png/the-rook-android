using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class LapPortalScript : MonoBehaviour
{
	public GameControllerScript gc;

	private SpriteRenderer sprite;

	public SpriteRenderer lapWarningSprite;

	public Transform player;

	public PlayerScript ps;

	public AudioClip[] lapSounds;

	public Image white;

	public AudioSource audioDevice;

	public GameObject lap2Flag;

	public GameObject lap3Flag;

	public GameObject lap4Flag;

	public GameObject lap5Flag;

	public PizzaTimer timer;

	public EntranceScript entrance;

	public Sprite lap3;

	public Sprite lap4;

	public Sprite lap5;

	private void Start()
	{
		sprite = GetComponent<SpriteRenderer>();
		if (gc == null) gc = FindObjectOfType<GameControllerScript>();
		if (ps == null) ps = FindObjectOfType<PlayerScript>();
		if (player == null && gc != null) player = gc.playerTransform;
	}

	private void Update()
	{
		if (timer != null && timer.lap2 && lap2Flag != null) lap2Flag.SetActive(true);
		if (timer != null && timer.lap3 && lap3Flag != null) lap3Flag.SetActive(true);
		if (timer != null && timer.lap4 && lap4Flag != null) lap4Flag.SetActive(true);
		if (timer != null && timer.lap5 && lap5Flag != null) lap5Flag.SetActive(true);
	}

	public void ToggleTransparency(bool transparent)
	{
		if (lapWarningSprite != null)
		{
			Color color = lapWarningSprite.color;
			color.a = transparent ? 0.5f : 1f;
			lapWarningSprite.color = color;
		}
	}

	private void OnTriggerEnter(Collider other)
	{
		if (other == null || !other.CompareTag("Player") || gc == null || gc.isTransitioning) return;
		gc.lap++;
		if (gc.lap > 1) StartCoroutine(FadeTransition());
		if (audioDevice != null && lapSounds != null && lapSounds.Length > 0)
		{
			int index = Mathf.Clamp(gc.lap - 1, 0, lapSounds.Length - 1);
			if (lapSounds[index] != null) audioDevice.PlayOneShot(lapSounds[index]);
		}
		if (timer != null) timer.ActivateLap(gc.lap);
	}

	private void DoTransition()
	{
		if (entrance != null) entrance.Lower();
	}

	private IEnumerator FadeTransition()
	{
		gc.isTransitioning = true;
		yield return FadeOut(0.5f);
		DoTransition();
		yield return FadeIn(0.5f);
		gc.isTransitioning = false;
	}

	private IEnumerator FadeIn(float duration)
	{
		if (white == null) yield break;
		float t = 0f;
		while (t < duration)
		{
			t += Time.deltaTime;
			Color color = white.color;
			color.a = 1f - Mathf.Clamp01(t / duration);
			white.color = color;
			yield return null;
		}
	}

	private IEnumerator FadeOut(float duration)
	{
		if (white == null) yield break;
		float t = 0f;
		while (t < duration)
		{
			t += Time.deltaTime;
			Color color = white.color;
			color.a = Mathf.Clamp01(t / duration);
			white.color = color;
			yield return null;
		}
	}
}
