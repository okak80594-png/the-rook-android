using UnityEngine;
using UnityEngine.SceneManagement;

public class ExitTriggerScript : MonoBehaviour
{
	public GameControllerScript gc;

	private void OnTriggerEnter(Collider other)
	{
		if (gc == null || !gc.spoopMode || other == null || !other.CompareTag("Player"))
		{
			return;
		}
		gc.SaveGeneralStuff();
		PlayerPrefs.SetInt("curID", -1);
		if (gc.mode == "Story")
		{
			SaveLoadSystem sls = SaveLoadSystem.Get();
			if (sls != null && sls.Data != null && sls.Data.modeData != null && sls.Data.modeData.Length > 0)
			{
				sls.Data.modeData[0].beaten = true;
				sls.Data.modeData[0].takes = gc.lap;
				PlayerPrefs.SetInt("curID", 0);
			}
		}
		PlayerPrefs.SetFloat("CurrentTime", gc.time);
		if (gc.player != null)
		{
			PlayerPrefs.SetInt("CurrentDamage", gc.player.DamageTaken);
		}
		PlayerPrefs.SetInt("laps", gc.lap);
		SaveLoadSystem save = SaveLoadSystem.Get();
		if (save != null)
		{
			save.Save("Save", true);
		}
		SceneManager.LoadScene("Results");
	}
}
