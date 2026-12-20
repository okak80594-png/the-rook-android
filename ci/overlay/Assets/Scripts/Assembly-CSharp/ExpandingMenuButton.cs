using UnityEngine;
using UnityEngine.EventSystems;

public class ExpandingMenuButton : MonoBehaviour, ISelectHandler, IEventSystemHandler, IDeselectHandler, IPointerEnterHandler, IPointerExitHandler
{
	private bool hover;

	private Vector3 ogScale;

	private Vector3 hoverScale;

	public Vector3 bounceScale;

	public float expandAmmo = 0.2f;

	public float lerpSpeed = 10f;

	private void Start()
	{
		ogScale = transform.localScale;
		hoverScale = new Vector3(ogScale.x + expandAmmo, ogScale.y + expandAmmo, ogScale.z + expandAmmo);
	}

	private void Update()
	{
		Vector3 target = hover ? hoverScale : ogScale;
		float t = Mathf.Clamp01(Time.unscaledDeltaTime * lerpSpeed);
		transform.localScale = Vector3.Lerp(transform.localScale, target, t);
	}

	public void Bounce()
	{
		transform.localScale = bounceScale;
	}

	public void RandomRotation(float angle)
	{
		float z = Random.Range(-angle, angle);
		transform.rotation = Quaternion.Euler(0f, 0f, z);
	}

	public void Hover(bool hovered)
	{
		hover = hovered;
	}

	public void OnSelect(BaseEventData eventData)
	{
		hover = true;
	}

	public void OnPointerEnter(PointerEventData eventData)
	{
		hover = true;
	}

	public void OnDeselect(BaseEventData eventData)
	{
		hover = false;
	}

	public void OnPointerExit(PointerEventData eventData)
	{
		hover = false;
	}
}
