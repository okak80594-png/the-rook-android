using System;
using UnityEngine;

[Serializable]
public class Line
{
	[SerializeField]
	[TextArea]
	public string Text;

	[SerializeField]
	public float WriteSpeed = 0.02f;

	[SerializeField]
	public AudioClip WriteSound;

	[SerializeField]
	public AudioClip VoiceClip;

	[SerializeField]
	public bool UseVoiceClip;
}
