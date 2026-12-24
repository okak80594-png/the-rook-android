using UnityEngine;

// Android port: the PC hover effect lerps localScale +0.2 on pointer enter/exit.
// On touch, pressing/releasing buttons made them jump and shift around, so the
// effect is disabled. Hover() stays as a no-op so existing UnityEvent persistent
// calls (MouseoverScript -> Hover(bool)) keep resolving without errors.
public class ExpandingMenuButton : MonoBehaviour
{
	public void Hover(bool hovered)
	{
	}
}
