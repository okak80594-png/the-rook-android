using DaldisHouseUD.DialogueSystem;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

public class triggerScript : MonoBehaviour
{
	public Sentence Text;

	public TMP_Text textthin;

	public GameObject textbox;

	public UnityEvent afterText;

	public GameControllerScript gc;

	public bool unpauseGame;

	public bool fade;

	public transitionScript ts;

	private bool texted;

	private bool done;

	private void OnTriggerEnter(Collider other)
	{
		if (other == null || other.name != "Player" || gc == null)
		{
			return;
		}
		gc.learningActive = true;
		if (textbox != null)
		{
			textbox.SetActive(true);
		}
		UnityEvent ev = new UnityEvent();
		ev.AddListener(delegate
		{
			if (textbox != null)
			{
				textbox.SetActive(false);
			}
		});
		ev.AddListener(delegate
		{
			if (ts != null)
			{
				StartCoroutine(ts.screenFade(afterText));
			}
		});
		StartCoroutine(Dialogue.WriteText(Text, textthin, ev));
		texted = true;
	}
}
