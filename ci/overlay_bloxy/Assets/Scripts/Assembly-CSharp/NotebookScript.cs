using UnityEngine;

public class NotebookScript : MonoBehaviour
{
	public float openingDistance = 15f;
	public GameControllerScript gc;
	public BaldiScript bsc;
	public float respawnTime;
	public bool up;
	public Transform player;
	public GameObject learningGame;
	public AudioSource audioDevice;
	private Vector3 startPos;
	private bool collecting;
	private Collider col;

	private void Start()
	{
		if (gc == null) gc = GameControllerScript.Instance ?? FindObjectOfType<GameControllerScript>();
		if (player == null && gc != null) player = gc.playerTransform;
		if (bsc == null && gc != null) bsc = gc.baldiScrpt;
		if (audioDevice == null) audioDevice = GetComponent<AudioSource>();
		col = GetComponent<Collider>();
		startPos = transform.position;
		up = true;
		collecting = false;
	}

	public void Respawn()
	{
		transform.position = startPos;
		up = true;
		collecting = false;
		gameObject.SetActive(true);
		if (col != null) col.enabled = true;
	}

	public void Despawn()
	{
		up = false;
		transform.position = startPos + Vector3.down * 50f;
	}

	public void TryCollect(Transform collector, bool fromTrigger)
	{
		if (!up || collecting || gc == null) return;
		if (gc.gamePaused || gc.learningActive || gc.gameOver) return;
		collecting = true;
		up = false;
		if (col != null) col.enabled = false;
		Vector3 pos = transform.position;
		transform.position = new Vector3(pos.x, pos.y - 50f, pos.z);
		if (audioDevice != null && audioDevice.clip != null) audioDevice.Play();
		gc.CollectNotebook();
		if (learningGame != null && !gc.learningActive)
		{
			GameObject go = Instantiate(learningGame);
			MathGameScript mgs = go.GetComponentInChildren<MathGameScript>(true);
			if (mgs != null)
			{
				mgs.gc = gc;
				mgs.baldiScript = bsc;
				if (collector != null) mgs.playerPosition = collector.position;
				gc.ActivateLearningGame();
			}
			else
			{
				Destroy(go);
			}
		}
	}

	private void Update()
	{
		if (!up || collecting || gc == null) return;
		if (gc.gamePaused || gc.learningActive || gc.gameOver) return;
		if (player == null) player = gc.playerTransform;
		if (player == null) return;
		float dist = Vector3.Distance(player.position, transform.position);
		BloxyInputManager bim = BloxyInputManager.Instance;
		if (dist <= 2.8f)
		{
			TryCollect(player, true);
			return;
		}
		if (dist <= openingDistance && bim != null && (bim.PrimaryClickDown() || bim.GetActionDown("Interact")))
		{
			TryCollect(player, false);
		}
	}
}
