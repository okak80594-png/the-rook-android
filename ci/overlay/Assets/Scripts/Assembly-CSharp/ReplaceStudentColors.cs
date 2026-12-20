using UnityEngine;
using UnityEngine.UI;

public class ReplaceStudentColors : MonoBehaviour
{
	public Image im;

	private float play_r;

	private float play_g;

	private float play_b;

	private void Update()
	{
		SaveLoadSystem sls = SaveLoadSystem.Get();
		if (sls == null || sls.Data == null)
		{
			return;
		}
		PlayerData data = sls.Data;
		if (play_r == data.playerColor_r && play_g == data.playerColor_g && play_b == data.playerColor_b)
		{
			return;
		}
		play_r = data.playerColor_r;
		play_g = data.playerColor_g;
		play_b = data.playerColor_b;
		if (im != null)
		{
			Material mat = im.material;
			if (mat != null)
			{
				mat.SetColor("_TargetColor", new Color(play_r, play_g, play_b, 1f));
			}
		}
	}
}
