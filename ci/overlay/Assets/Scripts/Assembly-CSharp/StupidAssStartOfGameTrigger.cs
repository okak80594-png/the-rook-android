using System.Collections;
using UnityEngine;

public class StupidAssStartOfGameTrigger : MonoBehaviour
{
	public GameControllerScript gc;

	public GameObject ultercallThing;

	public bool triggered;

	public Animator daldiwav;

	private bool anim;

	private void OnTriggerEnter(Collider col)
	{
		if (!triggered && col != null && col.CompareTag("Player") && gc != null && !gc.spoopMode)
		{
			if (gc.tutorBaldi != null)
			{
				gc.tutorBaldi.Play();
			}
			if (ultercallThing != null)
			{
				ultercallThing.SetActive(true);
			}
			triggered = true;
		}
	}

	private void Update()
	{
		if (!anim && triggered && gc != null && !gc.spoopMode && gc.notebooks < 1 && gc.tutorBaldi != null && gc.tutorBaldi.isPlaying)
		{
			anim = true;
			StartCoroutine(lazyAFFix());
		}
	}

	private IEnumerator lazyAFFix()
	{
		yield return new WaitForSeconds(0.7f);
		if (daldiwav != null)
		{
			daldiwav.SetTrigger("wave");
		}
	}
}
