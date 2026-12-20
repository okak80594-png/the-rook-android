using System;
using TMPro;
using UnityEngine;

public class DetentionTextScript : MonoBehaviour
{
	public DoorScript door;

	public PrincipalScript ps;

	private TMP_Text text;

	private void Start()
	{
		text = GetComponent<TMP_Text>();
	}

	private void Update()
	{
		if (text == null || ps == null)
		{
			return;
		}
		PlayerScript player = ps.playerScript;
		if (player == null)
		{
			return;
		}
		GameControllerScript gc = player.gc;
		if (gc == null)
		{
			return;
		}
		if (gc.killing)
		{
			int killSeconds = (int)Math.Round(gc.killingTime);
			text.text = "markiplier has straped a bomb to your chest \n" + killSeconds.ToString() + " S";
			return;
		}
		if (door == null || door.openTime <= 0f)
		{
			text.text = "";
			return;
		}
		int doorSeconds = (int)Math.Round(door.openTime);
		text.text = "YOU ARE A [fucking] STUPID IDOT BITCH! \n" + doorSeconds.ToString() + " S";
	}
}
