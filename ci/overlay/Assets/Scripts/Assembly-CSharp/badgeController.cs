using UnityEngine;

public class badgeController : MonoBehaviour
{
	public PlayerData Data;

	public badge[] badges;

	public bool[] badgesGot;

	public int takesGot;

	public Sprite[] rankIcons;

	public Sprite[] takeIcons;

	[ContextMenu("Check")]
	public void CheckBadges(PlayerData fileselected)
	{
		Data = fileselected;
		if (fileselected == null)
		{
			return;
		}
		if (badgesGot == null || badgesGot.Length < 2)
		{
			badgesGot = new bool[2];
		}
		if (fileselected.time <= 1f)
		{
			badgesGot[0] = false;
			badgesGot[1] = false;
		}
		else
		{
			ModeData[] md = fileselected.modeData;
			if (md != null && md.Length != 0 && md[0] != null)
			{
				badgesGot[0] = md[0].beaten;
				badgesGot[1] = Data.BeatDaldos;
			}
			else
			{
				badgesGot[0] = Data.foundWaster;
				badgesGot[1] = Data.BeatDaldos;
			}
		}
		UpdateBadgeUI();
	}

	public void UpdateBadgeUI()
	{
		if (badges == null || badgesGot == null)
		{
			return;
		}
		for (int i = 0; i < badges.Length; i++)
		{
			badge b = badges[i];
			if (b == null)
			{
				continue;
			}
			bool got = i < badgesGot.Length && badgesGot[i];
			if (b.badgeObject != null)
			{
				b.badgeObject.SetActive(got);
			}
			if (b.modeID == -1)
			{
				continue;
			}
			if (Data == null || Data.modeData == null || Data.modeData.Length == 0 || Data.time <= 0f)
			{
				continue;
			}
			if (b.modeID < 0 || b.modeID >= Data.modeData.Length)
			{
				continue;
			}
			ModeData md = Data.modeData[b.modeID];
			if (md == null)
			{
				continue;
			}
			if (takeIcons != null && takeIcons.Length != 0 && b.takeIcon != null)
			{
				int takeIdx = Mathf.Clamp(md.takes, 0, takeIcons.Length - 1);
				b.takeIcon.sprite = takeIcons[takeIdx];
			}
			if (rankIcons != null && rankIcons.Length != 0 && b.rankIcon != null)
			{
				int rankIdx = Mathf.Clamp(md.rank, 0, rankIcons.Length - 1);
				b.rankIcon.sprite = rankIcons[rankIdx];
			}
		}
	}
}
