using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Makes OnGUI/uGUI input fields (especially the TMP fields in the mod/cheat menu)
// open the Android soft keyboard reliably. Mod-menu field backgrounds have
// raycastTarget=false and some fields use NoKeyboardScript (keyboardType=-1),
// so plain pointer clicks often do nothing.
public sealed class CrackHouseKeyboardFix : MonoBehaviour
{
	private readonly List<InputField> legacyFields = new List<InputField>();
	private readonly List<TMP_InputField> tmpFields = new List<TMP_InputField>();

	private float nextRefresh;
	private int lastRefreshScene = -999999;
	private float nextAttempt;
	private float forceUntil;
	private Component forcingField;
	private GameObject prevSelected;
	private float nextSelectedPoll;

	private void Update()
	{
		int refreshScene = SceneManager.GetActiveScene().handle;
		if (refreshScene != lastRefreshScene || Time.unscaledTime >= nextRefresh)
		{
			lastRefreshScene = refreshScene;
			nextRefresh = Time.unscaledTime + 5.0f;
			RefreshFields();
		}

		EventSystem es = EventSystem.current;
		if (es != null && Time.unscaledTime >= nextSelectedPoll)
		{
			nextSelectedPoll = Time.unscaledTime + 0.05f;
			GameObject sel = es.currentSelectedGameObject;
			if (sel != prevSelected)
			{
				prevSelected = sel;
				Component f = FieldOn(sel);
				if (f != null && f != forcingField)
				{
					BeginForce(f);
				}
			}
		}

		// A tap anywhere on the field rectangle (including the empty background)
		// starts keyboard activation, even if the raycast target is disabled.
		int tc = Input.touchCount;
		for (int i = 0; i < tc; i++)
		{
			Touch t = Input.GetTouch(i);
			if (t.phase != TouchPhase.Began) continue;
			Component hit = FindFieldAt(t.position);
			if (hit != null)
			{
				BeginForce(hit);
			}
		}
		if (Input.GetMouseButtonDown(0))
		{
			Component hit = FindFieldAt(Input.mousePosition);
			if (hit != null) BeginForce(hit);
		}

		if (forcingField == null) return;
		float now = Time.unscaledTime;
		if (now > forceUntil || !IsUsable(forcingField))
		{
			forcingField = null;
			return;
		}
		if (IsFocused(forcingField) && KeyboardShown(forcingField))
		{
			forcingField = null;
			return;
		}
		if (now < nextAttempt) return;
		nextAttempt = now + 0.12f;

		Sanitize(forcingField);
		es = EventSystem.current;
		if (es == null) return;
		if (es.currentSelectedGameObject != forcingField.gameObject)
		{
			es.SetSelectedGameObject(forcingField.gameObject);
		}
		if (IsFocused(forcingField))
		{
			if (KeyboardShown(forcingField))
			{
				forcingField = null;
				return;
			}
			// Focused but the OS keyboard is gone: bounce focus so uGUI/TMP
			// actually re-opens TouchScreenKeyboard instead of early-returning.
			Deactivate(forcingField);
			Activate(forcingField);
		}
		else
		{
			SelectField(forcingField);
			Activate(forcingField);
		}
	}

	private void BeginForce(Component field)
	{
		if (field == null) return;
		Sanitize(field);
		float now = Time.unscaledTime;
		forcingField = field;
		forceUntil = now + 1.1f;
		nextAttempt = 0f;
	}

	private void RefreshFields()
	{
		legacyFields.Clear();
		tmpFields.Clear();
		InputField[] lf = FindObjectsOfType<InputField>();
		for (int i = 0; i < lf.Length; i++)
		{
			InputField f = lf[i];
			if (f == null || !f.gameObject.activeInHierarchy || !f.enabled) continue;
			legacyFields.Add(f);
			if ((int)f.keyboardType < 0) f.keyboardType = TouchScreenKeyboardType.Default;
			Graphic g = f.targetGraphic;
			if (g != null && !g.raycastTarget) g.raycastTarget = true;
		}
		TMP_InputField[] tf = FindObjectsOfType<TMP_InputField>();
		for (int i = 0; i < tf.Length; i++)
		{
			TMP_InputField f = tf[i];
			if (f == null || !f.gameObject.activeInHierarchy || !f.enabled) continue;
			tmpFields.Add(f);
			if ((int)f.keyboardType < 0) f.keyboardType = TouchScreenKeyboardType.Default;
			Graphic g = f.targetGraphic;
			if (g != null && !g.raycastTarget) g.raycastTarget = true;
		}
	}

	private Component FindFieldAt(Vector2 screenPos)
	{
		for (int i = 0; i < legacyFields.Count; i++)
		{
			InputField f = legacyFields[i];
			if (!IsUsable(f)) continue;
			RectTransform rt = f.transform as RectTransform;
			if (rt != null && RectScreenContains(rt, screenPos))
			{
				return f;
			}
		}
		for (int i = 0; i < tmpFields.Count; i++)
		{
			TMP_InputField f = tmpFields[i];
			if (!IsUsable(f)) continue;
			RectTransform rt = f.transform as RectTransform;
			if (rt != null && RectScreenContains(rt, screenPos))
			{
				return f;
			}
		}
		return null;
	}

	private static bool RectScreenContains(RectTransform rt, Vector2 screenPos)
	{
		Canvas c = rt.GetComponentInParent<Canvas>();
		if (c == null || !c.gameObject.activeInHierarchy) return false;
		Camera cam = c.renderMode != RenderMode.ScreenSpaceOverlay ? c.worldCamera : null;
		return RectTransformUtility.RectangleContainsScreenPoint(rt, screenPos, cam);
	}

	private static Component FieldOn(GameObject go)
	{
		if (go == null) return null;
		TMP_InputField tf = go.GetComponent<TMP_InputField>();
		if (tf != null) return tf;
		return go.GetComponent<InputField>();
	}

	private static bool IsUsable(Component c)
	{
		if (c == null) return false;
		InputField lf = c as InputField;
		if (lf != null) return lf.enabled && lf.gameObject.activeInHierarchy && lf.interactable;
		TMP_InputField tf = c as TMP_InputField;
		if (tf != null) return tf.enabled && tf.gameObject.activeInHierarchy && tf.interactable;
		return false;
	}

	private static bool IsFocused(Component c)
	{
		InputField lf = c as InputField;
		if (lf != null) return lf.isFocused;
		TMP_InputField tf = c as TMP_InputField;
		return tf != null && tf.isFocused;
	}

	private static void Deactivate(Component c)
	{
		InputField lf = c as InputField;
		if (lf != null)
		{
			lf.DeactivateInputField();
			return;
		}
		TMP_InputField tf = c as TMP_InputField;
		if (tf != null) tf.DeactivateInputField();
	}

	private static void Activate(Component c)
	{
		InputField lf = c as InputField;
		if (lf != null)
		{
			lf.ActivateInputField();
			return;
		}
		TMP_InputField tf = c as TMP_InputField;
		if (tf != null) tf.ActivateInputField();
	}

	private static void SelectField(Component c)
	{
		Selectable s = c as Selectable;
		if (s != null) s.Select();
	}

	private static void Sanitize(Component c)
	{
		InputField lf = c as InputField;
		if (lf != null)
		{
			if ((int)lf.keyboardType < 0) lf.keyboardType = TouchScreenKeyboardType.Default;
			Graphic g = lf.targetGraphic;
			if (g != null && !g.raycastTarget) g.raycastTarget = true;
			return;
		}
		TMP_InputField tf = c as TMP_InputField;
		if (tf != null)
		{
			if ((int)tf.keyboardType < 0) tf.keyboardType = TouchScreenKeyboardType.Default;
			Graphic g = tf.targetGraphic;
			if (g != null && !g.raycastTarget) g.raycastTarget = true;
		}
	}

	private static readonly System.Reflection.FieldInfo tmpKeyboardField =
		typeof(TMP_InputField).GetField("m_SoftKeyboard", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);

	private static bool KeyboardShown(Component field)
	{
		try
		{
			if (!TouchScreenKeyboard.isSupported) return false;
			TouchScreenKeyboard kb = null;
			InputField lf = field as InputField;
			if (lf != null)
			{
				kb = lf.touchScreenKeyboard;
			}
			else if (tmpKeyboardField != null)
			{
				kb = tmpKeyboardField.GetValue(field) as TouchScreenKeyboard;
			}
			return kb != null && kb.status == TouchScreenKeyboard.Status.Visible;
		}
		catch (System.Exception)
		{
			return false;
		}
	}
}
