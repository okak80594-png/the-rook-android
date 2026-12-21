using UnityEngine;

public class Clipboard : MonoBehaviour
{
	private Animator animator;

	private bool up;

	private void Awake()
	{
		animator = gameObject.GetComponent<Animator>();
		if (animator != null)
		{
			animator.StopPlayback();
		}
	}

	public void AnimMove()
	{
		if (animator != null)
		{
			animator.Play(up ? "Clipboard_Down" : "Clipboard_Move");
		}
		up = !up;
	}
}
