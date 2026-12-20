using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;

public class MouseoverScript : MonoBehaviour, ISelectHandler, IEventSystemHandler, IDeselectHandler, IPointerEnterHandler, IPointerExitHandler
{
	public UnityEvent mouseOver;

	public UnityEvent mouseLeave;

	public void OnSelect(BaseEventData eventData)
	{
		if (mouseOver != null)
		{
			mouseOver.Invoke();
		}
	}

	public void OnPointerEnter(PointerEventData eventData)
	{
		if (mouseOver != null)
		{
			mouseOver.Invoke();
		}
	}

	public void OnDeselect(BaseEventData eventData)
	{
		if (mouseLeave != null)
		{
			mouseLeave.Invoke();
		}
	}

	public void OnPointerExit(PointerEventData eventData)
	{
		if (mouseLeave != null)
		{
			mouseLeave.Invoke();
		}
	}
}
