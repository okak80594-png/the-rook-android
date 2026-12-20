using UnityEngine;
using UnityEngine.UI;

public class MenuController : MonoBehaviour
{
	public UIController uc;

	public Selectable firstButton;

	public Selectable dummyButtonPC;

	public Selectable dummyButtonElse;

	public GameObject back;

	private void Start()
	{
	}

	public void OnEnable()
	{
		if (uc != null)
		{
			uc.dummyButtonPC = firstButton;
			uc.dummyButtonElse = dummyButtonPC;
			uc.dummyButtonElse = dummyButtonElse;
			uc.SwitchMenu();
		}
	}
}
