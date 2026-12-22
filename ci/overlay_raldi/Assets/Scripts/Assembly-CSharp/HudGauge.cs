using UnityEngine;
using UnityEngine.UI;

public class HudGauge : MonoBehaviour
{
	[SerializeField]
	private Image dialImage;

	[SerializeField]
	private Image iconImage;

	[SerializeField]
	private Image iconImageSub;

	[SerializeField]
	private Sprite[] dialSprite;

	public Vector3 position;

	[SerializeField]
	private float dialSpeed;

	private float targetValue;

	private float currentValue;

	private float remainingTime;

	public int screenRank;

	private bool active;

	private float totalTime;

	public float RemainingTime => remainingTime;

	public bool Active => active;

	private void Awake()
	{
		position = base.transform.localPosition;
	}

	private void Update()
	{
		if (!active) return;
		if (remainingTime > 0f) remainingTime -= Time.deltaTime;
		UpdateDial();
	}

	private void UpdateDial()
	{
		if (dialImage == null || dialSprite == null || dialSprite.Length == 0) return;
		currentValue = Mathf.MoveTowards(currentValue, targetValue, dialSpeed * Time.deltaTime);
		int index = Mathf.Clamp(Mathf.RoundToInt(currentValue * (dialSprite.Length - 1)), 0, dialSprite.Length - 1);
		dialImage.sprite = dialSprite[index];
	}

	public void Activate(Sprite icon, float totalTime, Sprite subIcon = null)
	{
		active = true;
		this.totalTime = totalTime;
		remainingTime = totalTime;
		if (iconImage != null)
		{
			iconImage.sprite = icon;
			iconImage.enabled = true;
		}
		if (iconImageSub != null)
		{
			iconImageSub.sprite = subIcon;
			iconImageSub.enabled = subIcon != null;
		}
		SetImagesOpacity(1f);
		SetValue(totalTime, totalTime);
	}

	public void Deactivate()
	{
		active = false;
		SetImagesOpacity(0f);
	}

	public void SetValue(float totalTime, float remainingTime)
	{
		this.totalTime = Mathf.Max(0.001f, totalTime);
		this.remainingTime = remainingTime;
		targetValue = Mathf.Clamp01(1f - remainingTime / this.totalTime);
	}

	public void SetMaxValue(float totalTime)
	{
		SetValue(totalTime, totalTime);
	}

	public void SetMaxValium(float totalTime)
	{
		SetMaxValue(totalTime);
	}

	public void SetMaxValium(float totalTime, float remainingTime)
	{
		SetValue(totalTime, remainingTime);
	}

	private void SetImagesOpacity(float alpha)
	{
		if (dialImage != null) { Color c = dialImage.color; c.a = alpha; dialImage.color = c; }
		if (iconImage != null) { Color c2 = iconImage.color; c2.a = alpha; iconImage.color = c2; }
		if (iconImageSub != null) { Color c3 = iconImageSub.color; c3.a = alpha; iconImageSub.color = c3; }
	}
}
