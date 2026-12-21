using TMPro;
using UnityEngine;

public class WegaController : MonoBehaviour
{
	public GameControllerScript gc;

	public PlayerScript ps;

	public GameObject CollectablesPrefab;

	public GameObject WegaUI;

	public int Collectables;

	public TMP_Text CollectableCounter;

	[ContextMenu("Start le weger")]
	public void StartWegga()
	{
		if (WegaUI != null)
		{
			WegaUI.SetActive(true);
		}
		GameObject gameObject = Object.Instantiate(CollectablesPrefab, Vector3.zero, Quaternion.identity);
		if (gameObject != null)
		{
			for (int i = 0; i < gameObject.transform.childCount; i++)
			{
				WegaModeCollectable component = gameObject.transform.GetChild(i).GetComponent<WegaModeCollectable>();
				component.wc = this;
				Collectables++;
			}
		}
	}

	public void CollectCollectable()
	{
		Collectables--;
		if (CollectableCounter != null)
		{
			CollectableCounter.text = Collectables + " Left";
		}
	}
}
