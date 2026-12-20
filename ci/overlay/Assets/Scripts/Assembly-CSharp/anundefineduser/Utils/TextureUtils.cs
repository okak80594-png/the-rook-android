using UnityEngine;

namespace anundefineduser.Utils
{
	public class TextureUtils
	{
		public static void ClearOutRenderTexture(RenderTexture renderTexture)
		{
			RenderTexture active = RenderTexture.active;
			RenderTexture.active = renderTexture;
			GL.Clear(true, true, Color.clear);
			RenderTexture.active = active;
		}
	}
}
