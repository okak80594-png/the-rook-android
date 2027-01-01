using UnityEngine;

namespace FluidMidi
{
	// Android-compatible placeholder for the original FluidSynth synthesizer.
	public class Synthesizer : MonoBehaviour
	{
		[SerializeField]
		private StreamingAsset soundFont = new StreamingAsset();
	}
}
