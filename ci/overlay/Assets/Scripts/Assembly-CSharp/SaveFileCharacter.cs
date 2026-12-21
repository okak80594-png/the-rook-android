using System;
using UnityEngine;

[Serializable]
public class SaveFileCharacter
{
	[SerializeField]
	public SpriteRenderer renderer;

	[SerializeField]
	public Animator animator;

	[SerializeField]
	public AudioClip SelectSound;
}
