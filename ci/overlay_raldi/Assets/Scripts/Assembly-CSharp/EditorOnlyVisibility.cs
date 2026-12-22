using UnityEngine;

public class EditorOnlyVisibility : MonoBehaviour
{
	public Color color;

	public EditorOnlyVisibility()
	{
		color = Color.green;
	}

	private void OnDrawGizmos()
	{
	}
}
