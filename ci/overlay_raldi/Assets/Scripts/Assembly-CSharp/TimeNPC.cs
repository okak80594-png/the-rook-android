using UnityEngine;

public class TimeNPC : MonoBehaviour
{
	public float timeScale;

	public static TimeNPC Instance { get; private set; }

	private void Awake()
	{
		if (Instance == null)
		{
			Instance = this;
		}
	}
}
