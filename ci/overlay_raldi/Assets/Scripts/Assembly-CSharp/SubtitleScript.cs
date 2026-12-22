using TMPro;
using UnityEngine;

public class SubtitleScript : MonoBehaviour
{
	public float duration;

	public string text;

	public bool is3d;

	public bool infinite;

	public Color textColor = Color.white;

	public Transform producer;

	public AudioSource producerAud;

	public SubtitleManager sm;

	public TMP_Text tmpTxt;

	public RectTransform bg;

	private float aspectRatio;

	public bool kewl;

	public TMP_FontAsset[] fonts;

	private void Start()
	{
		if (tmpTxt == null)
		{
			tmpTxt = GetComponentInChildren<TMP_Text>();
		}
		if (tmpTxt != null)
		{
			tmpTxt.text = text;
			tmpTxt.color = textColor;
		}
		aspectRatio = (float)Screen.width / Mathf.Max(1f, (float)Screen.height);
	}

	public void Recycle()
	{
		if (sm != null)
		{
			sm.RemoveSubtitle(this);
		}
		else
		{
			Destroy(base.gameObject);
		}
	}

	private void LateUpdate()
	{
		if (!is3d || producer == null || tmpTxt == null)
		{
			return;
		}
		Camera main = Camera.main;
		if (main == null)
		{
			return;
		}
		tmpTxt.enabled = true;
	}

	private void OnEnable()
	{
		if (tmpTxt != null)
		{
			tmpTxt.text = text;
			tmpTxt.color = textColor;
		}
	}
}
