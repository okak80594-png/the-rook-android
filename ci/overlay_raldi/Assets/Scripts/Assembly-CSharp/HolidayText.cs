using TMPro;
using UnityEngine;

public class HolidayText : MonoBehaviour
{
	private TMP_Text tmp;

	private void Start()
	{
		tmp = GetComponent<TMP_Text>();
		if (tmp != null)
		{
			tmp.text = GetStyledHolidayText(System.DateTime.Now.Month, System.DateTime.Now.Day);
		}
	}

	private string GetStyledHolidayText(int month, int day)
	{
		if (month == 9 && day >= 15 && day <= 30) return "<sprite index=0>.....";
		if (month == 1 && day == 1) return "<b><color=#00FFFF>Happy New Year's Day!</color></b>";
		if (month == 2 && day == 14) return "<i><color=#FF69B4>Happy Valentine’s Day!</color></i>";
		if (month == 2 && day != 14) return "<color=#000000><b>Happy Black History Month!</b></color>";
		if (month == 3 && day == 17) return "<color=#00FF00>Happy St. Patrick's Day!</color>";
		if (month == 4 && day == 1) return "<b><i><color=#FFA500>Happy April Fools' Day!</color></i></b>";
		if (month == 6 && day == 15) return RainbowText("Happy Pride Month!");
		if (month == 7 && day == 4) return "<b><color=#FF0000>Happy Independence Day!</color></b>";
		if (month == 10 && day == 31) return "<color=#FFA500>Happy Halloween!</color>";
		if (month == 12 && day == 25) return "<color=#FF0000>Merry Christmas!</color>";
		if (month == 12 && day == 31) return "<b><color=#00FFFF>Happy New Year's Eve!</color></b>";
		return "";
	}

	private string RainbowText(string input)
	{
		if (string.IsNullOrEmpty(input)) return "";
		string[] colors = new string[] { "#FF0000", "#FFA500", "#FFFF00", "#00FF00", "#0000FF", "#4B0082", "#8A2BE2" };
		System.Text.StringBuilder sb = new System.Text.StringBuilder();
		for (int i = 0; i < input.Length; i++)
		{
			sb.Append("<color=").Append(colors[i % colors.Length]).Append(">").Append(input[i]).Append("</color>");
		}
		return sb.ToString();
	}
}
