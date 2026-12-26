using UnityEngine;

public class Lap2PortalColliderScript : MonoBehaviour
{
	public EntranceScript root;
	public bool lap2initialized;

	public void ResetTrigger()
	{
		lap2initialized = false;
	}

	private void OnTriggerEnter(Collider other)
	{
		TryEnter(other);
	}

	private void OnTriggerStay(Collider other)
	{
		TryEnter(other);
	}

	private void TryEnter(Collider other)
	{
		if (lap2initialized || other == null) return;
		GameControllerScript gc = GameControllerScript.current;
		if (gc == null || gc.mode != "hard" || !gc.CanStartNextLap()) return;
		if (root != null && !root.IsRaised()) return;
		PlayerScript player = gc.player;
		bool isPlayer = other.CompareTag("Player") || (player != null && (other.transform == player.transform || other.transform.IsChildOf(player.transform)));
		if (!isPlayer) return;
		lap2initialized = true;
		gc.GiveScore(1250);
		gc.ActivateLap2();
	}
}
