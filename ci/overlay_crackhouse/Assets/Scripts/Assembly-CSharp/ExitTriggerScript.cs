using UnityEngine;

public class ExitTriggerScript : MonoBehaviour
{
	public GameControllerScript gc;
	private bool triggered;

	private void OnTriggerEnter(Collider other)
	{
		Handle(other);
	}

	private void OnTriggerStay(Collider other)
	{
		Handle(other);
	}

	private void Handle(Collider other)
	{
		if (triggered || other == null) return;
		if (gc == null) gc = GameControllerScript.current;
		if (gc == null || gc.player == null) return;
		if (!(gc.notebooks >= 10 && other.CompareTag("Player")) || gc.player.gameOver) return;
		triggered = true;
		int value = gc.beastCardCollected ? 1 : 0;
		// Refresh rank from the current score before saving results.
		gc.CheckRank();
		PlayerStats stats = CrackHouseFastFind.PlayerStats();
		if (stats != null) stats.Save();
		PlayerPrefs.SetInt("HadBeastCard", value);
		PlayerPrefs.SetInt("CurSessionRank", gc.rank);
		PlayerPrefs.SetInt("CurSessionScore", gc.score);
		PlayerPrefs.SetFloat("CurSessionPlaytime", gc.playTime);
		if (gc.mode == "hard")
		{
			CrackHouseMobilePatch.RequestScene("Pizza Tower Rank");
		}
		else
		{
			CrackHouseMobilePatch.RequestScene("Results");
		}
	}
}
