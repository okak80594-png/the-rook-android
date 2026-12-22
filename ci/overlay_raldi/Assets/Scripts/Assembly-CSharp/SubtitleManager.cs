using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SubtitleManager : MonoBehaviour
{
	public float localTimeScale;

	public Transform subtitleHud;

	public Transform cameraTransform;

	public GameObject subtitlePrefab;

	public List<SubtitleScript> subtitles2d;

	public List<SubtitleScript> subtitles3d;

	public List<SubtitleScript> pooledSubtitles;

	private bool subtitlesVisible = true;

	private void LateUpdate()
	{
		localTimeScale = Time.timeScale;
		if (subtitles2d != null)
		{
			for (int i = subtitles2d.Count - 1; i >= 0; i--)
			{
				if (subtitles2d[i] != null)
				{
					subtitles2d[i].duration -= Time.unscaledDeltaTime;
					if (subtitles2d[i].duration <= 0f && !subtitles2d[i].infinite) RemoveSubtitle(subtitles2d[i]);
				}
			}
		}
		if (subtitles3d != null)
		{
			for (int j = subtitles3d.Count - 1; j >= 0; j--)
			{
				if (subtitles3d[j] != null)
				{
					subtitles3d[j].duration -= Time.unscaledDeltaTime;
					if (subtitles3d[j].duration <= 0f && !subtitles3d[j].infinite) RemoveSubtitle(subtitles3d[j]);
				}
			}
		}
	}

	private void OnDestroy()
	{
		if (subtitles2d != null) subtitles2d.Clear();
		if (subtitles3d != null) subtitles3d.Clear();
		if (pooledSubtitles != null) pooledSubtitles.Clear();
	}

	public void AddChained3DSubtitle(string[] texts, float[] durations, Color[] colors, Transform producer, AudioSource producerAudio = null)
	{
		StartCoroutine(ChainedSubtitleLoop(texts, durations, colors, producer, producerAudio));
	}

	public void AddChained2DSubtitle(string[] texts, float[] durations, Color[] colors)
	{
		StartCoroutine(ChainedSubtitleLoop(texts, durations, colors, null, null));
	}

	public SubtitleScript Add3DSubtitle(string text, float duration, Color color, Transform producer, AudioSource producerAudio = null)
	{
		SubtitleScript subtitleScript = AddSubtitle(text, duration, color);
		if (subtitleScript != null)
		{
			subtitleScript.is3d = true;
			subtitleScript.producer = producer;
			subtitleScript.producerAud = producerAudio;
			if (subtitles3d == null) subtitles3d = new List<SubtitleScript>();
			subtitles3d.Add(subtitleScript);
		}
		return subtitleScript;
	}

	public SubtitleScript Add2DSubtitle(string text, float duration, Color color)
	{
		SubtitleScript subtitleScript = AddSubtitle(text, duration, color);
		if (subtitleScript != null)
		{
			subtitleScript.is3d = false;
			if (subtitles2d == null) subtitles2d = new List<SubtitleScript>();
			subtitles2d.Add(subtitleScript);
		}
		return subtitleScript;
	}

	private SubtitleScript AddSubtitle(string text, float duration, Color color)
	{
		SubtitleScript subtitleScript = TryGetPooledSubtitle();
		if (subtitleScript == null)
		{
			if (subtitlePrefab == null) return null;
			GameObject gameObject = Instantiate(subtitlePrefab);
			subtitleScript = gameObject.GetComponent<SubtitleScript>();
		}
		if (subtitleScript == null) return null;
		subtitleScript.text = text;
		subtitleScript.duration = duration;
		subtitleScript.textColor = color;
		subtitleScript.sm = this;
		subtitleScript.gameObject.SetActive(true);
		if (subtitleHud != null) subtitleScript.transform.SetParent(subtitleHud, false);
		return subtitleScript;
	}

	private SubtitleScript TryGetPooledSubtitle()
	{
		if (pooledSubtitles != null && pooledSubtitles.Count > 0)
		{
			SubtitleScript subtitleScript = pooledSubtitles[0];
			pooledSubtitles.RemoveAt(0);
			return subtitleScript;
		}
		return null;
	}

	private void AddToPool(SubtitleScript subtitle)
	{
		if (subtitle == null) return;
		subtitle.gameObject.SetActive(false);
		if (pooledSubtitles == null) pooledSubtitles = new List<SubtitleScript>();
		if (!pooledSubtitles.Contains(subtitle)) pooledSubtitles.Add(subtitle);
	}

	public void RemoveSubtitle(SubtitleScript subtitle)
	{
		if (subtitle == null) return;
		if (subtitles2d != null) subtitles2d.Remove(subtitle);
		if (subtitles3d != null) subtitles3d.Remove(subtitle);
		AddToPool(subtitle);
	}

	private void DestroySubtitle(SubtitleScript subtitle)
	{
		if (subtitle != null) Destroy(subtitle.gameObject);
	}

	public void RemoveSubtitle(string subtitleText)
	{
		if (subtitles2d != null)
		{
			for (int i = subtitles2d.Count - 1; i >= 0; i--)
				if (subtitles2d[i] != null && subtitles2d[i].text == subtitleText) RemoveSubtitle(subtitles2d[i]);
		}
		if (subtitles3d != null)
		{
			for (int j = subtitles3d.Count - 1; j >= 0; j--)
				if (subtitles3d[j] != null && subtitles3d[j].text == subtitleText) RemoveSubtitle(subtitles3d[j]);
		}
	}

	public void StopChainedSubtitles()
	{
		StopAllCoroutines();
	}

	public void ToggleSubtitleVisibility()
	{
		SetSubtitleVisibility(!subtitlesVisible);
	}

	public void SetSubtitleVisibility(bool visible)
	{
		subtitlesVisible = visible;
		if (subtitleHud != null) subtitleHud.gameObject.SetActive(visible);
	}

	private IEnumerator ChainedSubtitleLoop(string[] texts, float[] durations, Color[] colors, Transform producer = null, AudioSource producerAudio = null)
	{
		if (texts == null) yield break;
		for (int i = 0; i < texts.Length; i++)
		{
			float duration = (durations != null && i < durations.Length) ? durations[i] : 2f;
			Color color = (colors != null && i < colors.Length) ? colors[i] : Color.white;
			if (producer != null) Add3DSubtitle(texts[i], duration, color, producer, producerAudio);
			else Add2DSubtitle(texts[i], duration, color);
			yield return new WaitForSecondsRealtime(duration);
		}
	}
}
