using UnityEngine;
using UnityEngine.EventSystems;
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
		Time.timeScale = 1f;
		AudioListener.pause = false;
		Cursor.lockState = CursorLockMode.None;
		Cursor.visible = true;
		SelectFirst();
	}

	private void OnEnable()
	{
		SelectFirst();
	}

	private void SelectFirst()
	{
		if (firstButton == null) return;
		if (EventSystem.current != null && firstButton.gameObject.activeInHierarchy)
		{
			EventSystem.current.SetSelectedGameObject(firstButton.gameObject);
		}
	}

	private void Update()
	{
		if (back != null && back.activeInHierarchy && Input.GetKeyDown(KeyCode.Escape))
		{
			if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(back);
		}
	}
}
