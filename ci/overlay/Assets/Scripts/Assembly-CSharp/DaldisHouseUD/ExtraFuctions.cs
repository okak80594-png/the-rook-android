using System.Collections;
using System.Collections.Generic;
using System.IO;
using DG.Tweening;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Networking;
using UnityEngine.UI;

namespace DaldisHouseUD
{
	public static class ExtraFuctions
	{
		private static Canvas canvas;
		private static Image flash;

		public static bool CheckInput()
		{
			return Input.anyKey || Input.GetAxis("Mouse ScrollWheel") != 0f || Input.GetAxis("Mouse X") != 0f || Input.GetAxis("Mouse Y") != 0f;
		}

		private static void CheckCanvas()
		{
			if (canvas == null)
			{
				GameObject go = new GameObject("Canvas");
				canvas = go.AddComponent<Canvas>();
				canvas.renderMode = RenderMode.ScreenSpaceOverlay;
				canvas.sortingOrder = 5;
				Object.DontDestroyOnLoad(go);
			}
		}

		private static void EnsureFlash()
		{
			CheckCanvas();
			if (flash == null)
			{
				GameObject go = new GameObject("Flash");
				flash = go.AddComponent<Image>();
				flash.transform.SetParent(canvas.transform, false);
				FitToImageToScreen(flash.rectTransform);
				Object.DontDestroyOnLoad(go);
			}
		}

		private static void FadeFlash(float time)
		{
			if (flash == null) return;
			DOTween.To(() => flash.color.a, delegate(float a)
			{
				if (flash == null) return;
				Color c = flash.color;
				c.a = a;
				flash.color = c;
			}, 0f, time);
		}

		public static void screenFlash(float time, Color color, AudioClip sfx)
		{
			EnsureFlash();
			flash.color = color;
			FadeFlash(time);
		}

		public static void screenFlash(Color color)
		{
			screenFlash(1f, color, null);
		}

		public static void screenFlash(float time = 1f, Sprite imag = null)
		{
			EnsureFlash();
			flash.sprite = imag;
			flash.color = Color.white;
			FadeFlash(time);
		}

		public static void screenFlash(Sprite imag = null, AudioClip sfx = null, float time = 1f)
		{
			EnsureFlash();
			flash.sprite = imag;
			if (sfx != null)
			{
				SimpleSoundPlayer.PlaySound(sfx, 1f, null);
			}
			flash.color = Color.white;
			FadeFlash(time);
		}

		public static IEnumerator ImageStay(float time = 1f, Sprite imag = null, AudioClip sfx = null, AudioMixerGroup mixer = null, bool StopAudioWhenStop = false)
		{
			EnsureFlash();
			flash.sprite = imag;
			flash.color = Color.white;
			AudioSource aud = null;
			if (sfx != null)
			{
				aud = SimpleSoundPlayer.PlaySound(sfx, 1f, mixer);
			}
			yield return new WaitForSecondsRealtime(time);
			if (StopAudioWhenStop && aud != null)
			{
				aud.Stop();
			}
			if (flash != null)
			{
				flash.color = new Color(1f, 1f, 1f, 0f);
			}
		}

		private static void FitToImageToScreen(RectTransform image)
		{
			if (image == null) return;
			image.anchorMin = Vector2.zero;
			image.anchorMax = Vector2.one;
			image.offsetMin = Vector2.zero;
			image.offsetMax = Vector2.zero;
			image.pivot = new Vector2(0.5f, 0.5f);
		}

		public static Sprite LoadSprite(string path)
		{
			byte[] bytes = File.ReadAllBytes(path);
			Texture2D tex = new Texture2D(2, 2);
			ImageConversion.LoadImage(tex, bytes);
			return Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
		}

		public static Sprite[] LoadSprites(string folder)
		{
			List<Sprite> list = new List<Sprite>();
			string[] files = Directory.GetFiles(folder);
			for (int i = 0; i < files.Length; i++)
			{
				if (files[i].Contains("meta")) continue;
				list.Add(LoadSprite(files[i]));
			}
			return list.ToArray();
		}

		public static AudioClip LoadSound(string path)
		{
			UnityWebRequest req = UnityWebRequestMultimedia.GetAudioClip("file://" + path, AudioType.OGGVORBIS);
			req.SendWebRequest();
			while (!req.isDone)
			{
			}
			return DownloadHandlerAudioClip.GetContent(req);
		}

		public static AudioClip[] LoadSounds(string folder)
		{
			List<AudioClip> list = new List<AudioClip>();
			string[] files = Directory.GetFiles(folder);
			for (int i = 0; i < files.Length; i++)
			{
				if (files[i].Contains("meta")) continue;
				if (files[i].Contains("ogg"))
				{
					list.Add(LoadSound(files[i]));
				}
			}
			return list.ToArray();
		}

		public static string[] ReadTextFile(string path)
		{
			StreamReader sr = new StreamReader(path);
			List<string> list = new List<string>();
			string line;
			while ((line = sr.ReadLine()) != null)
			{
				list.Add(line);
			}
			sr.Close();
			return list.ToArray();
		}
	}
}
