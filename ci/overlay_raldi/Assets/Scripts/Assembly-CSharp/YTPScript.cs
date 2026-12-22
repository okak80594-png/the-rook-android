using UnityEngine;

public class YTPScript : MonoBehaviour
{
	public enum YTPType
	{
		Green = 0,
		Silver = 1,
		Gold = 2
	}

	private AudioSource audioDevice;

	public AudioClip[] aud_CollectSounds;

	public GameObject[] explosionEffect;

	private YTPType ytpType;

	private SpriteRenderer sprite;

	public Sprite[] sprites;

	private Transform player;

	public int worth;

	private bool funny;

	public Sprite _99;

	public AudioClip aud_99;

	private GameControllerScript gc;

	public bool collected;

	private SubtitleManager sm;

	private void Start()
	{
		audioDevice = GetComponent<AudioSource>();
		sprite = GetComponent<SpriteRenderer>();
		sm = FindObjectOfType<SubtitleManager>();
		if (gc == null) gc = FindObjectOfType<GameControllerScript>();
		if (gc != null) player = gc.playerTransform;
		float num = Random.value;
		if (num < 0.7f) { ytpType = YTPType.Green; worth = 1; }
		else if (num < 0.95f) { ytpType = YTPType.Silver; worth = 3; }
		else { ytpType = YTPType.Gold; worth = 10; }
		if (sprites != null && sprites.Length > 0) sprite.sprite = sprites[Mathf.Clamp((int)ytpType, 0, sprites.Length - 1)];
	}

	private void Update()
	{
		if (collected || player == null) return;
		if (Vector3.Distance(base.transform.position, player.position) < 2f)
		{
			collected = true;
			if (audioDevice != null && aud_CollectSounds != null && aud_CollectSounds.Length > 0)
				audioDevice.PlayOneShot(aud_CollectSounds[Random.Range(0, aud_CollectSounds.Length)]);
			if (explosionEffect != null)
			{
				for (int i = 0; i < explosionEffect.Length; i++)
					if (explosionEffect[i] != null) explosionEffect[i].SetActive(true);
			}
			if (ScoreManager.Instance != null) ScoreManager.Instance.AddScore(worth, "YTP");
			base.gameObject.SetActive(false);
		}
	}
}
