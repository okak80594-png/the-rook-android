using UnityEngine;

public class NotebookScript : MonoBehaviour
{
	public float openingDistance;
	public GameControllerScript gc;
	public BaldiScript bsc;
	public float respawnTime;
	public bool up;
	public Transform player;
	public GameObject learningGame;
	private AudioSource audioDevice;
	private SubtitleManager sm;
	public MathMachineScript mm;
	public bool lastCollectedPizzaMode;
	private NotebookRandom nr;

	private void Start()
	{
		up = true;
		sm = FindObjectOfType<SubtitleManager>();
		audioDevice = GetComponent<AudioSource>();
		nr = GetComponent<NotebookRandom>();
		if (gc == null) gc = FindObjectOfType<GameControllerScript>();
		if (player == null && gc != null) player = gc.playerTransform;
		if (nr != null) nr.Refresh();
	}

	private void Update()
	{
		if (gc == null) return;
		if (gc.mode == "endless")
		{
			if (respawnTime > 0f)
			{
				if (player != null && (base.transform.position - player.position).magnitude > 60f && gc.notebooks > 0)
				{
					respawnTime -= Time.deltaTime;
				}
			}
			else if (!up)
			{
				Respawn();
			}
		}
		if (!RaldiMobileInput.PrimaryClickDown() || Time.timeScale == 0f) return;
		Camera cam = Camera.main;
		if (cam == null || player == null) return;
		Ray ray = cam.ScreenPointToRay(new Vector3(Screen.width / 2, Screen.height / 2, 0f));
		RaycastHit hitInfo;
		if (!Physics.Raycast(ray, out hitInfo) || hitInfo.transform == null) return;
		bool isNotebook = hitInfo.transform.CompareTag("Notebook") || hitInfo.transform == base.transform || hitInfo.transform.IsChildOf(base.transform);
		if (!isNotebook) return;
		if (Vector3.Distance(player.position, base.transform.position) >= openingDistance) return;
		Vector3 pos = base.transform.position;
		base.transform.position = new Vector3(pos.x, -20f, pos.z);
		up = false;
		respawnTime = 99f;
		if (PlayerPrefs.GetInt("YCTP", 0) == 1 && gc.mode != "pizza")
		{
			if (learningGame != null)
			{
				GameObject gameObject = Object.Instantiate(learningGame);
				MathGameScript mgs = gameObject.GetComponent<MathGameScript>();
				if (mgs != null)
				{
					mgs.gc = gc;
					if (player != null) mgs.playerPosition = player.position;
				}
				else
				{
					gc.CollectNotebook();
				}
			}
			else
			{
				gc.CollectNotebook();
			}
		}
		else
		{
			if (gc.notebooks == gc.maxNotebooks - 1 && gc.mode == "pizza")
			{
				lastCollectedPizzaMode = true;
			}
			gc.CollectNotebook();
		}
	}

	public void Respawn()
	{
		if (nr != null)
		{
			nr.Refresh();
			Vector3 p = base.transform.localPosition;
			base.transform.localPosition = new Vector3(p.x, 4f, p.z);
		}
		if (PlayerPrefs.GetInt("MathMachines", 0) == 1 && mm != null) mm.ResetMachine();
		up = true;
		GameObject audioGo = new GameObject("RespawnAudio");
		if (audioGo == null) return;
		audioGo.transform.position = base.transform.position;
		AudioSource src = audioGo.AddComponent<AudioSource>();
		if (audioDevice != null && src != null)
		{
			src.clip = audioDevice.clip;
			src.spatialBlend = audioDevice.spatialBlend;
			src.dopplerLevel = audioDevice.dopplerLevel;
			src.minDistance = audioDevice.minDistance;
			src.maxDistance = audioDevice.maxDistance;
			src.rolloffMode = audioDevice.rolloffMode;
			src.volume = audioDevice.volume;
			src.Play();
			if (sm != null && src.clip != null) sm.Add3DSubtitle("*A notebook respawned!*", src.clip.length, Color.white, src.transform, src);
			float delay = src.clip != null ? src.clip.length + 0.1f : 0.1f;
			Object.Destroy(audioGo, delay);
		}
	}
}
