using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;

namespace BBX.Dialogue.GUI
{
	public class TextMeshAnimator : MonoBehaviour
	{
		public TMP_Text TMProText;
		private int _visibleCount;
		private int _frameCount;
		private const float WaveAmount = 0.1f;
		private const float WaveSpeed = 0.1f;
		private const float WaveSeparation = 20f;
		private const float DefaultShakeAmount = 1f;
		private readonly Dictionary<int, Vector3[]> _defaultShakeVertices = new Dictionary<int, Vector3[]>();

		private void Start()
		{
			if (TMProText == null) return;
			Parse();
			TMProText.ForceMeshUpdate();
			TMProText.alpha = 0f;
			StartCoroutine(RunText());
		}

		private void Parse()
		{
			if (TMProText == null) return;
			string text = TMProText.text;
			text = Regex.Replace(text, @"(<)(shake|wave)(=)([+-]?\d*\.\d+)(?![-+0-9\.])(>)", "<link=$2|$4>");
			text = Regex.Replace(text, @"(<)(shake|wave)(>)", "<link=$2>");
			text = Regex.Replace(text, @"(</)(shake|wave)(>)", "</link>");
			TMProText.text = text;
			TMProText.ForceMeshUpdate();
		}

		private IEnumerator RunText()
		{
			if (TMProText == null) yield break;
			TMP_TextInfo textInfo = TMProText.textInfo;
			int charCount = textInfo.characterCount;
			_visibleCount = 0;
			yield return new WaitForEndOfFrame();
			while (_visibleCount < charCount)
			{
				if (_visibleCount >= 0 && _visibleCount < textInfo.characterCount)
				{
					Alpha(textInfo, _visibleCount, 255);
				}
				_visibleCount++;
				yield return null;
			}
			yield return new WaitForSeconds(1f);
		}

		private void Update()
		{
			if (TMProText == null || TMProText.textInfo == null) return;
			TMP_TextInfo textInfo = TMProText.textInfo;
			for (int i = 0; i < textInfo.linkCount; i++)
			{
				Animate(textInfo, textInfo.linkInfo[i]);
			}
			_frameCount++;
		}

		private void Alpha(TMP_TextInfo textInfo, int index, byte value)
		{
			if (textInfo == null || textInfo.characterInfo == null || index < 0 || index >= textInfo.characterInfo.Length) return;
			if (!textInfo.characterInfo[index].isVisible) return;
			TMP_CharacterInfo ci = textInfo.characterInfo[index];
			if (textInfo.meshInfo == null || ci.materialReferenceIndex < 0 || ci.materialReferenceIndex >= textInfo.meshInfo.Length) return;
			Color32[] colors = textInfo.meshInfo[ci.materialReferenceIndex].colors32;
			if (colors == null) return;
			for (int j = 0; j < 4; j++)
			{
				int vi = ci.vertexIndex + j;
				if (vi >= 0 && vi < colors.Length)
				{
					Color32 c = colors[vi];
					c.a = value;
					colors[vi] = c;
				}
			}
			TMProText.UpdateVertexData(TMP_VertexDataUpdateFlags.Colors32);
		}

		private void Animate(TMP_TextInfo textInfo, TMP_LinkInfo link)
		{
			if (TMProText == null || textInfo == null) return;
			string linkID = link.GetLinkID();
			int start = link.linkTextfirstCharacterIndex;
			int end = start + link.linkTextLength;
			if (textInfo.characterInfo == null || textInfo.meshInfo == null) return;
			if (start < 0) start = 0;
			if (end > textInfo.characterInfo.Length) end = textInfo.characterInfo.Length;
			for (int i = start; i < end; i++)
			{
				if (i >= _visibleCount) continue;
				TMP_CharacterInfo ci = textInfo.characterInfo[i];
				if (!ci.isVisible) continue;
				if (ci.materialReferenceIndex < 0 || ci.materialReferenceIndex >= textInfo.meshInfo.Length) continue;
				TMP_MeshInfo mi = textInfo.meshInfo[ci.materialReferenceIndex];
				if (mi.vertices == null || mi.mesh == null) continue;
				if (linkID == "wave")
				{
					Wave(mi.vertices, ci.vertexIndex);
				}
				else if (linkID != null && linkID.Contains("shake"))
				{
					Shake(mi.vertices, link, ci.vertexIndex);
				}
				mi.mesh.SetVertices(new List<Vector3>(mi.vertices));
				TMProText.UpdateGeometry(mi.mesh, ci.materialReferenceIndex);
			}
		}

		private void Wave(IList<Vector3> destinationVertices, int vertexIndex)
		{
			if (destinationVertices == null) return;
			for (int j = 0; j < 4; j++)
			{
				int idx = vertexIndex + j;
				if (idx < 0 || idx >= destinationVertices.Count) continue;
				Vector3 v = destinationVertices[idx];
				Vector3 wave = WaveVector(WaveAmount, _frameCount * WaveSpeed + v.x / WaveSeparation);
				destinationVertices[idx] = new Vector3(v.x, v.y + wave.y, v.z);
			}
		}

		private void Shake(IList<Vector3> destinationVertices, TMP_LinkInfo link, int vertexIndex)
		{
			if (destinationVertices == null) return;
			if (!_defaultShakeVertices.ContainsKey(vertexIndex))
			{
				Vector3[] copy = new Vector3[destinationVertices.Count];
				for (int i = 0; i < copy.Length; i++) copy[i] = destinationVertices[i];
				_defaultShakeVertices.Add(vertexIndex, copy);
			}
			string linkID = link.GetLinkID();
			float amount = (linkID != null && linkID.Contains("shake")) ? ShakeAmount(linkID) : DefaultShakeAmount;
			float rx = Random.Range(-amount, amount);
			float ry = Random.Range(-amount, amount);
			Vector3[] defaults = _defaultShakeVertices[vertexIndex];
			for (int j = 0; j < 4; j++)
			{
				int idx = vertexIndex + j;
				if (idx < 0 || idx >= destinationVertices.Count || idx >= defaults.Length) continue;
				Vector3 b = defaults[idx];
				destinationVertices[idx] = new Vector3(b.x + rx, b.y + ry, b.z);
			}
		}

		private static float ShakeAmount(string shake)
		{
			if (shake == null || !shake.Contains("shake")) return DefaultShakeAmount;
			Match m = Regex.Match(shake, @"(shake\|)([+-]?\d*\.\d+)(?![-+0-9\.])");
			float v;
			if (m.Success && float.TryParse(m.Groups[2].Value, out v)) return v;
			return DefaultShakeAmount;
		}

		private static Vector3 WaveVector(float amount, float time)
		{
			return new Vector3(0f, Mathf.Sin(time) * amount, 0f);
		}

		private static Vector3 ShakeVector(float amount)
		{
			return new Vector3(Random.Range(-amount, amount), Random.Range(-amount, amount), 0f);
		}
	}
}
