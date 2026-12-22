using UnityEngine;

public class TimerScript : MonoBehaviour
{
	public enum TimerMode
	{
		Detention = 0,
		Pizza = 1
	}

	public TimerMode currentMode;

	public DoorScript door;

	public PizzaTimer pTimer;

	public SpriteRenderer[] segmentRenderers;

	public Sprite[] segments;

	private int lastSecondColored;

	private void Update()
	{
		if (currentMode == TimerMode.Detention)
		{
			HandleDetentionMode();
		}
		else
		{
			HandlePizzaMode();
		}
		if (lastSecondColored != Mathf.CeilToInt(GetCurrentTime()))
		{
			lastSecondColored = Mathf.CeilToInt(GetCurrentTime());
		}
	}

	private float GetCurrentTime()
	{
		if (currentMode == TimerMode.Detention)
		{
			if (door == null)
			{
				return 0f;
			}
			return Mathf.Max(door.lockTime, door.chipLockTime);
		}
		return (pTimer != null) ? pTimer.time : 0f;
	}

	private void HandleDetentionMode()
	{
		ShowDetentionTime();
	}

	private void HandlePizzaMode()
	{
		ShowPizzaTime();
	}

	private void ShowDetentionTime()
	{
		UpdateTimeSprites(GetCurrentTime());
	}

	private void ShowPizzaTime()
	{
		UpdateTimeSprites(GetCurrentTime());
	}

	private void UpdateTimeSprites(float time)
	{
		int num = Mathf.Max(0, Mathf.CeilToInt(time));
		int num2 = num / 60;
		int num3 = num % 60;
		SetTimeSprites(num2 / 10, num2 % 10, 1, num3 / 10, num3 % 10);
	}

	private void SetTimeSprites(int minTens, int minOnes, int colon, int secTens, int secOnes)
	{
		if (segmentRenderers == null || segments == null)
		{
			return;
		}
		int[] array = new int[5] { minTens, minOnes, colon, secTens, secOnes };
		for (int i = 0; i < segmentRenderers.Length && i < array.Length; i++)
		{
			if (segmentRenderers[i] != null && array[i] >= 0 && array[i] < segments.Length)
			{
				segmentRenderers[i].sprite = segments[array[i]];
			}
		}
		SetRendererColors((lastSecondColored <= 10) ? Color.red : Color.white);
	}

	private void SetRendererColors(Color color)
	{
		if (segmentRenderers == null)
		{
			return;
		}
		for (int i = 0; i < segmentRenderers.Length; i++)
		{
			if (segmentRenderers[i] != null)
			{
				segmentRenderers[i].color = color;
			}
		}
	}
}
