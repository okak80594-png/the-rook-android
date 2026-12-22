using UnityEngine;

public class PacmanNotebookColorScript : MonoBehaviour
{
	private void Start()
	{
		SpriteRenderer component = GetComponent<SpriteRenderer>();
		if (component != null)
		{
			component.color = new Color(Random.value, Random.value, Random.value, 1f);
		}
	}
}
