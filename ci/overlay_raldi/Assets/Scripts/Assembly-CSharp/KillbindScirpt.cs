using UnityEngine;

public class KillbindScirpt : MonoBehaviour
{
	public GameObject ragdoll;

	public GameObject gibs;

	public bool dead;

	private void Update()
	{
		if (dead)
		{
			return;
		}
		if (Input.GetKeyDown(KeyCode.K))
		{
			Die("explode");
		}
		else if (Input.GetKeyDown(KeyCode.P))
		{
			Die("kill");
		}
	}

	public void Die(string way)
	{
		GameObject obj = (way == "kill") ? gibs : ragdoll;
		if (obj != null)
		{
			obj.SetActive(true);
		}
		dead = true;
		PlayerPrefs.SetInt("Suicides", PlayerPrefs.GetInt("Suicides", 0) + 1);
	}
}
