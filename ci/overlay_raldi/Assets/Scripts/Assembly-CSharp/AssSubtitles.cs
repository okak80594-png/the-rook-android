using System.Collections;
using UnityEngine;

public class AssSubtitles : MonoBehaviour
{
	private SubtitleManager sm;

	private void Start()
	{
		sm = FindObjectOfType<SubtitleManager>();
		if (sm != null)
		{
			StartCoroutine(ShowMainMenuSubtitles());
		}
	}

	private IEnumerator ShowMainMenuSubtitles()
	{
		yield break;
	}
}
