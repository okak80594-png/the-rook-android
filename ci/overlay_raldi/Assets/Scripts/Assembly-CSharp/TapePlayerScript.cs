using UnityEngine;

public class TapePlayerScript : MonoBehaviour
{
	private Sprite openSprite;

	public Sprite closedSprite;

	public SpriteRenderer sprite;

	public GameControllerScript gc;

	private AudioSource audioDevice;

	public AudioClip aud_TapeInsert;

	private SubtitleManager sm;

	public HudGaugeManager sg;

	public Sprite closedSprite32;

	private void Start()
	{
		audioDevice = GetComponent<AudioSource>();
		sm = FindObjectOfType<SubtitleManager>();
		if (sprite == null)
		{
			sprite = GetComponent<SpriteRenderer>();
		}
		if (sprite != null)
		{
			openSprite = sprite.sprite;
		}
	}

	private void Update()
	{
		if (!(RaldiMobileInput.PrimaryClickDown() || Input.GetKeyDown(KeyCode.E)) || Time.timeScale == 0f)
		{
			return;
		}
		Camera main = Camera.main;
		if (main == null)
		{
			return;
		}
		Ray ray = main.ScreenPointToRay(new Vector3(Screen.width / 2, Screen.height / 2, 0f));
		RaycastHit hit;
		if (!Physics.Raycast(ray, out hit) || hit.transform != base.transform)
		{
			return;
		}
		if (Vector3.Distance(main.transform.position, base.transform.position) <= 10f)
		{
			Play();
		}
	}

	public void Play()
	{
		if (sprite != null)
		{
			sprite.sprite = (closedSprite != null) ? closedSprite : closedSprite32;
		}
		if (audioDevice != null && aud_TapeInsert != null)
		{
			audioDevice.PlayOneShot(aud_TapeInsert);
		}
		if (sm != null && aud_TapeInsert != null)
		{
			sm.Add3DSubtitle("*Tape inserted*", aud_TapeInsert.length, Color.white, base.transform, audioDevice);
		}
	}
}
