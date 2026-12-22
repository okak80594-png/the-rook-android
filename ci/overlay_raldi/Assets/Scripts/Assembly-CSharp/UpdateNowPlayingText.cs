using UnityEngine;

public class UpdateNowPlayingText : MonoBehaviour
{
	public PizzaTimer pt;

	public void UpdateText()
	{
		if (pt != null)
		{
			pt.UpdateText();
		}
	}
}
