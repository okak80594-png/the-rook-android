using UnityEngine;

[CreateAssetMenu]
public class Sentence : ScriptableObject
{
	[SerializeField]
	public Line[] lines;
}
