using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class discordSceneChecker : Singleton<discordSceneChecker>
{
	private DiscordController discord;
	private string lastscene;

	private void Start()
	{
		discord = DiscordController.current;
		SceneManager.activeSceneChanged += UpdateFunction;
		UpdateDiscord(SceneManager.GetActiveScene());
	}

	private void Update()
	{
	}

	private IEnumerator DoTheThingDiscord()
	{
		yield break;
	}

	private void UpdateFunction(Scene current, Scene next)
	{
		UpdateDiscord(next);
	}

	private void UpdateDiscord(Scene _scene)
	{
		if (_scene.name != lastscene)
		{
			lastscene = _scene.name;
			if (discord != null)
			{
				discord.UpdateStatus(_scene.name, "", "nosignal", "");
			}
		}
	}

	private void OnDestroy()
	{
		SceneManager.activeSceneChanged -= UpdateFunction;
	}
}
