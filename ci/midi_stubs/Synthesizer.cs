using UnityEngine;

namespace FluidMidi
{
	// Android port: FluidSynth is replaced by pre-rendered OGG loops, so the
	// synthesizer component only keeps its serialized data for scene compatibility.
	public class Synthesizer : MonoBehaviour
	{
		[SerializeField]
		private StreamingAsset soundFont = new StreamingAsset();

		internal void AddReference()
		{
		}

		internal void RemoveReference()
		{
		}
	}
}
