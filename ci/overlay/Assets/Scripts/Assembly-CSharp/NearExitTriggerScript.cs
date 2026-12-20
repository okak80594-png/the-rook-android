using UnityEngine;

public class NearExitTriggerScript : MonoBehaviour
{
	public GameControllerScript gc;

	public EntranceScript es;

	public int loc;

	private void OnTriggerEnter(Collider other)
	{
		if (gc == null)
		{
			return;
		}
		if (gc.mode == "Prime" && gc.exitsReached == 3 && gc.finaleMode && other != null && other.CompareTag("Player"))
		{
			if (gc.bc != null && gc.bc.BossHealth > 0)
			{
				gc.bc.PreBossStart(loc);
				gc.ExitReached();
				if (es != null)
				{
					es.Lower();
				}
				return;
			}
		}
		if (gc.exitsReached >= 3 || !gc.finaleMode || other == null || !other.CompareTag("Player"))
		{
			return;
		}
		if (gc.exitsReached == 2 && gc.mode == "Prime" && gc.characters != null && gc.characters.Length > 0 && gc.characters[0] != null)
		{
			gc.characters[0].SetActive(false);
		}
		gc.ExitReached();
		if (es != null)
		{
			es.Lower();
		}
		if (gc.baldiScrpt != null && gc.baldiScrpt.isActiveAndEnabled)
		{
			gc.baldiScrpt.Hear(transform.position, 8f);
		}
	}
}
