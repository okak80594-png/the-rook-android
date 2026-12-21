using UnityEngine;

public class DiscordController : MonoBehaviour
{
	public static DiscordController current;
	private long time;

	private void Awake()
	{
		current = this;
	}

	private void Start()
	{
	}

	private void OnDisable()
	{
		if (current == this)
		{
			current = null;
		}
	}

	public void UpdateStatus(string details = "", string state = "", string largeImage = "", string largeText = "")
	{
	}

	private void Update()
	{
		time++;
	}
}
