using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Fast Android replacement for Extra's launch alpha warning:
//  - the scene Animator fades the text from alpha 0 during the first 2.5s, so
//    it must be stopped and the text forced visible immediately
//  - waits a readable 2.8s (or accepts a tap/key after 0.4s), no 5s wait
public class AlphaWarningscript : MonoBehaviour
{
	public AudioSource music;

	public AudioClip accept;

	private float elapsed;
	private bool loading;
	private bool prepared;

	private void Start()
	{
		PrepareWarning();
	}

	private void PrepareWarning()
	{
		if (prepared)
		{
			return;
		}
		prepared = true;
		Animator anim = GetComponent<Animator>();
		if (anim != null)
		{
			anim.enabled = false;
		}
		TMP_Text[] tmp = GetComponentsInChildren<TMP_Text>(true);
		for (int i = 0; i < tmp.Length; i++)
		{
			if (tmp[i] == null) continue;
			Color c = tmp[i].color;
			c.a = 1f;
			tmp[i].color = c;
			tmp[i].enableVertexGradient = false;
			if (tmp[i].canvasRenderer != null)
			{
				tmp[i].canvasRenderer.SetAlpha(1f);
			}
			Material mat = tmp[i].fontSharedMaterial;
			if (mat != null && mat.HasProperty("_FaceColor"))
			{
				Color fc = mat.GetColor("_FaceColor");
				fc.a = 1f;
				mat.SetColor("_FaceColor", fc);
			}
			tmp[i].SetAllDirty();
		}
		Text[] legacy = GetComponentsInChildren<Text>(true);
		for (int i = 0; i < legacy.Length; i++)
		{
			if (legacy[i] == null) continue;
			Color c = legacy[i].color;
			c.a = 1f;
			legacy[i].color = c;
		}
		CanvasGroup[] groups = GetComponentsInChildren<CanvasGroup>(true);
		for (int i = 0; i < groups.Length; i++)
		{
			if (groups[i] == null) continue;
			groups[i].alpha = 1f;
		}
	}

	private void Update()
	{
		if (!prepared)
		{
			PrepareWarning();
		}
		elapsed += Time.unscaledDeltaTime;
		if (loading)
		{
			return;
		}
		bool skip = elapsed >= 0.4f && (UnityEngine.Input.touchCount > 0 || UnityEngine.Input.anyKeyDown);
		if (skip || elapsed >= 2.8f)
		{
			loading = true;
			SceneManager.LoadScene("SaveFileSelection");
		}
	}
}
