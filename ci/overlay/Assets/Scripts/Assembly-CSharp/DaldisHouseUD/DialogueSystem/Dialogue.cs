using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

namespace DaldisHouseUD.DialogueSystem
{
	public class Dialogue
	{
		private static bool ConfirmPressed()
		{
			if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space))
			{
				return true;
			}
			if (Input.GetMouseButtonDown(0))
			{
				return true;
			}
			if (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began)
			{
				return true;
			}
			if (DaldiMobileInput.PrimaryClickFrame())
			{
				return true;
			}
			return false;
		}

		public static IEnumerator WriteText(Sentence sentance, TMP_Text TextThingy, UnityEvent afterText)
		{
			if (sentance == null)
			{
				yield break;
			}
			Line[] lines = sentance.lines;
			if (lines == null)
			{
				yield break;
			}
			for (int i = 0; i < lines.Length; i++)
			{
				Line line = lines[i];
				if (line == null)
				{
					continue;
				}
				if (line.UseVoiceClip)
				{
					SimpleSoundPlayer.PlaySound(line.VoiceClip, 1f, null);
				}
				if (TextThingy != null)
				{
					TextThingy.text = "";
				}
				bool keyPressed = ConfirmPressed();
				int checkBeforeKeyRelease = 3;
				string lineText = line.Text ?? "";
				char[] chars = lineText.ToCharArray();
				for (int j = 0; j < chars.Length; j++)
				{
					char c = chars[j];
					if (ConfirmPressed() && !keyPressed)
					{
						break;
					}
					if (checkBeforeKeyRelease > 0)
					{
						checkBeforeKeyRelease--;
					}
					else
					{
						keyPressed = false;
					}
					if (TextThingy != null)
					{
						TextThingy.text += c.ToString();
					}
					if ((char.IsLetter(c) || char.IsDigit(c)) && !line.UseVoiceClip)
					{
						SimpleSoundPlayer.PlaySound(line.WriteSound, 1f, null);
					}
					yield return new WaitForSecondsRealtime(line.WriteSpeed);
				}
				yield return new WaitForSecondsRealtime(1f);
				if (TextThingy != null)
				{
					TextThingy.text = lineText;
				}
				yield return new WaitUntil(ConfirmPressed);
			}
			AudioSource src = SimpleSoundPlayer.PlaySound(null, 1f, null);
			if (src != null)
			{
				src.Stop();
			}
			if (afterText != null)
			{
				afterText.Invoke();
			}
		}

		public static IEnumerator WriteTextSimple(Line line, TMP_Text TextThingy)
		{
			if (line == null)
			{
				yield break;
			}
			if (line.UseVoiceClip)
			{
				SimpleSoundPlayer.PlaySound(line.VoiceClip, 1f, null);
			}
			if (TextThingy != null)
			{
				TextThingy.text = "";
			}
			char[] chars = (line.Text ?? "").ToCharArray();
			for (int i = 0; i < chars.Length; i++)
			{
				char c = chars[i];
				if (TextThingy != null)
				{
					TextThingy.text += c.ToString();
				}
				if ((char.IsLetter(c) || char.IsDigit(c)) && !line.UseVoiceClip)
				{
					SimpleSoundPlayer.PlaySound(line.WriteSound, 1f, null);
				}
				yield return new WaitForSecondsRealtime(line.WriteSpeed);
			}
		}

		private static void CheckVoiceLine(Line line)
		{
			if (line != null && line.UseVoiceClip)
			{
				SimpleSoundPlayer.PlaySound(line.VoiceClip, 1f, null);
			}
		}
	}
}
