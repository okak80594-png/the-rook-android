using UnityEngine;

public class TimePlayer : MonoBehaviour
{
	public float timeScale;

	public static TimePlayer Instance { get; private set; }

	private void Awake()
	{
		if (Instance == null)
		{
			Instance = this;
		}
	}
}
