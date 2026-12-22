using UnityEngine;

public class DiscordButtonScript : MonoBehaviour
{
	public string inviteCode;

	public void JoinDiscord()
	{
		Application.OpenURL("https://discord.gg/" + inviteCode);
	}
}
