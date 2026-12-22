using UnityEngine;
using UnityEngine.UI;

public class LipSync : MonoBehaviour
{
	public bool useSprites;

	public bool altSprites;

	public bool delay;

	public float delayTime;

	public float volumeThreshold;

	public string animName;

	public Sprite[] syncedSprites;

	public Sprite[] syncedAltSprites;

	public AudioSource audioDevice;

	private SpriteRenderer spriteRenderer;

	private Image image;

	private Animator animator;

	private int currentFrame;

	private float[] array;

	private float timeSinceLastChange;

	public bool kewl;

	private void Start()
	{
		spriteRenderer = GetComponent<SpriteRenderer>();
		image = GetComponent<Image>();
		animator = GetComponent<Animator>();
		if (audioDevice == null) audioDevice = GetComponent<AudioSource>();
		array = new float[256];
	}

	private void Update()
	{
		float volumeLevel = GetVolumeLevel();
		if (delay)
		{
			timeSinceLastChange += Time.deltaTime;
			if (timeSinceLastChange < delayTime) return;
			timeSinceLastChange = 0f;
		}
		if (volumeLevel > volumeThreshold)
		{
			if (useSprites)
			{
				currentFrame++;
				UpdateSprite();
			}
			else if (animator != null && !string.IsNullOrEmpty(animName))
			{
				animator.SetBool(animName, true);
			}
		}
		else if (!useSprites && animator != null && !string.IsNullOrEmpty(animName))
		{
			animator.SetBool(animName, false);
		}
	}

	private void UpdateSprite()
	{
		Sprite[] sprites = (altSprites && syncedAltSprites != null && syncedAltSprites.Length > 0) ? syncedAltSprites : syncedSprites;
		if (sprites == null || sprites.Length == 0) return;
		Sprite sprite = sprites[Mathf.Abs(currentFrame) % sprites.Length];
		if (spriteRenderer != null) spriteRenderer.sprite = sprite;
		if (image != null) image.sprite = sprite;
	}

	private float GetVolumeLevel()
	{
		if (audioDevice == null || array == null) return 0f;
		audioDevice.GetOutputData(array, 0);
		float num = 0f;
		for (int i = 0; i < array.Length; i++) num += Mathf.Abs(array[i]);
		return num / array.Length;
	}
}
