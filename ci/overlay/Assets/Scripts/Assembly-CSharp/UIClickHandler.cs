using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;

public class UIClickHandler : MonoBehaviour, IPointerClickHandler, IEventSystemHandler
{
	public UnityEvent onLeftClick;

	public UnityEvent onRightClick;

	public UnityEvent onMiddleClick;

	public void OnPointerClick(PointerEventData eventData)
	{
		if (eventData == null)
		{
			return;
		}
		UnityEvent unityEvent = null;
		switch (eventData.button)
		{
		case PointerEventData.InputButton.Left:
			unityEvent = onLeftClick;
			break;
		case PointerEventData.InputButton.Right:
			unityEvent = onRightClick;
			break;
		case PointerEventData.InputButton.Middle:
			unityEvent = onMiddleClick;
			break;
		}
		if (unityEvent != null)
		{
			unityEvent.Invoke();
		}
	}
}
