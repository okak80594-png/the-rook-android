using UnityEngine;

public class PickupScript : MonoBehaviour
{
	private int oldID;
	public int itemID;
	public bool up;
	public GameControllerScript gc;
	public Transform player;
	private Vector3 startPos;
	private Collider col;
	private Renderer[] renderers;

	private void Start()
	{
		oldID = itemID;
		if (gc == null) gc = GameControllerScript.Instance ?? FindObjectOfType<GameControllerScript>();
		if (player == null && gc != null) player = gc.playerTransform;
		col = GetComponent<Collider>();
		renderers = GetComponentsInChildren<Renderer>(true);
		startPos = transform.position;
		up = true;
	}

	public void Respawn()
	{
		transform.position = startPos;
		up = true;
		gameObject.SetActive(true);
		if (col != null) col.enabled = true;
		foreach (Renderer r in renderers) if (r != null) r.enabled = true;
	}

	private void Update()
	{
		if (!up || gc == null) return;
		if (gc.gamePaused || gc.learningActive || gc.gameOver) return;
		if (player == null) player = gc.playerTransform;
		if (player == null) return;
		float dist = Vector3.Distance(player.position, transform.position);
		if (dist <= 2.6f)
		{
			TryCollect();
			return;
		}
		BloxyInputManager bim = BloxyInputManager.Instance;
		if (bim != null && dist <= 12f && (bim.PrimaryClickDown() || bim.GetActionDown("Interact")))
		{
			TryCollect();
		}
	}

	public void TryCollect()
	{
		if (!up || gc == null) return;
		up = false;
		gc.CollectItem(itemID);
		if (col != null) col.enabled = false;
		foreach (Renderer r in renderers) if (r != null) r.enabled = false;
		transform.position = startPos + Vector3.down * 50f;
	}

	public void DestroyItem()
	{
		up = false;
		gameObject.SetActive(false);
	}
}
