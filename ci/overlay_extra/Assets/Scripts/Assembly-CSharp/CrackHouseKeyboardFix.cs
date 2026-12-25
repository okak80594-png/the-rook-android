using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Android soft-keyboard bridge for uGUI and TMP input fields. Important:
// never bounce DeactivateInputField/ActivateInputField while a field is
// focused - Android opens the IME asynchronously and bouncing closes it again.
public sealed class CrackHouseKeyboardFix : MonoBehaviour
{
	private readonly List<InputField> legacyFields = new List<InputField>();
	private readonly List<TMP_InputField> tmpFields = new List<TMP_InputField>();

	private float nextRefresh;
	private int lastRefreshScene = -999999;
	private Component pendingField;
	private float pendingSince;
	private float retryAt;
	private int attempts;
	private GameObject prevSelected;
	private float nextSelectedPoll;

	private void Update()
	{
		int refreshScene = SceneManager.GetActiveScene().handle;
		if (refreshScene != lastRefreshScene || Time.unscaledTime >= nextRefresh)
		{
			lastRefreshScene = refreshScene;
			nextRefresh = Time.unscaledTime + 10.0f;
			RefreshFields();
		}

		float now = Time.unscaledTime;
		EventSystem es = EventSystem.current;
		if (es != null && now >= nextSelectedPoll)
		{
			nextSelectedPoll = now + 0.1f;
			GameObject sel = es.currentSelectedGameObject;
			if (sel != prevSelected)
			{
				prevSelected = sel;
				Component f = FieldOn(sel);
				if (f != null && IsUsable(f) && !IsFocused(f)) BeginFocus(f);
			}
		}

		int tc = Input.touchCount;
		for (int i = 0; i < tc; i++)
		{
			Touch t = Input.GetTouch(i);
			if (t.phase == TouchPhase.Began)
			{
				Component hit = FindFieldAt(t.position);
				if (hit != null) BeginFocus(hit);
			}
		}
		if (Input.GetMouseButtonDown(0))
		{
			Component hit = FindFieldAt(Input.mousePosition);
			if (hit != null) BeginFocus(hit);
		}

		if (pendingField == null) return;
		if (!IsUsable(pendingField))
		{
			pendingField = null;
			return;
		}
		if (IsFocused(pendingField))
		{
			// Field is focused: let the OS keyboard finish opening. Do not
			// deactivate/reactivate here - that is what broke typing.
			pendingField = null;
			return;
		}
		if (now < retryAt) return;
		if (attempts >= 4 || now - pendingSince > 3.0f)
		{
			pendingField = null;
			return;
		}
		attempts++;
		retryAt = now + 0.45f;
		FocusOnce(pendingField);
	}

	private void BeginFocus(Component field)
	{
		if (field == null || !IsUsable(field)) return;
		Sanitize(field);
		if (IsFocused(field))
		{
			pendingField = null;
			return;
		}
		pendingField = field;
		pendingSince = Time.unscaledTime;
		retryAt = Time.unscaledTime + 0.05f;
		attempts = 0;
		FocusOnce(field);
	}

	private static void FocusOnce(Component field)
	{
		try
		{
			Sanitize(field);
			EventSystem es = EventSystem.current;
			if (es != null && es.currentSelectedGameObject != field.gameObject)
			{
				es.SetSelectedGameObject(field.gameObject);
			}
			Selectable s = field as Selectable;
			if (s != null) s.Select();
			InputField lf = field as InputField;
			if (lf != null)
			{
				lf.ActivateInputField();
				return;
			}
			TMP_InputField tf = field as TMP_InputField;
			if (tf != null) tf.ActivateInputField();
		}
		catch (System.Exception)
		{
		}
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
			Sanitize(f);
		}
		TMP_InputField[] tf = FindObjectsOfType<TMP_InputField>();
		for (int i = 0; i < tf.Length; i++)
		{
			TMP_InputField f = tf[i];
			if (f == null || !f.gameObject.activeInHierarchy || !f.enabled) continue;
			tmpFields.Add(f);
			Sanitize(f);
		}
	}

	private Component FindFieldAt(Vector2 screenPos)
	{
		for (int i = 0; i < legacyFields.Count; i++)
		{
			InputField f = legacyFields[i];
			if (!IsUsable(f)) continue;
			RectTransform rt = f.transform as RectTransform;
			if (rt != null && RectScreenContains(rt, screenPos)) return f;
		}
		for (int i = 0; i < tmpFields.Count; i++)
		{
			TMP_InputField f = tmpFields[i];
			if (!IsUsable(f)) continue;
			RectTransform rt = f.transform as RectTransform;
			if (rt != null && RectScreenContains(rt, screenPos)) return f;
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

	private static void Sanitize(Component c)
	{
		try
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
		catch (System.Exception)
		{
		}
	}
}
