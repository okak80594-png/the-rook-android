using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// In-game cheat window opened from the TAB button or the Tab key.
public sealed class UnityExplorerMenu : MonoBehaviour
{
	private Canvas menuCanvas;
	private Font uiFont;
	private bool built;
	private bool isOpen;
	private Text noclipStatus;
	private Text immortalStatus;
	private Text infiniteItemsStatus;
	private Text infiniteStaminaStatus;
	private Text speedValueText;
	private Slider speedSlider;

	public bool IsOpen
	{
		get { return isOpen; }
	}

	private void Awake()
	{
		BuildIfNeeded();
		SetOpen(false);
	}

	private void OnDestroy()
	{
		if (isOpen)
		{
			SuperDeathCheats.MenuOpen = false;
		}
	}

	public void SetOpen(bool open)
	{
		BuildIfNeeded();
		if (menuCanvas != null)
		{
			menuCanvas.gameObject.SetActive(open);
		}
		isOpen = open;
		SuperDeathCheats.MenuOpen = open;
		if (open)
		{
			RefreshState();
		}
	}

	private Font GetFont()
	{
		if (uiFont == null)
		{
			uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
			if (uiFont == null)
			{
				uiFont = Font.CreateDynamicFontFromOSFont("Arial", 22);
			}
		}
		return uiFont;
	}

	private static void PlaceTop(RectTransform rt, float left, float top, float width, float height)
	{
		if (rt == null) return;
		rt.anchorMin = new Vector2(0f, 1f);
		rt.anchorMax = new Vector2(0f, 1f);
		rt.pivot = new Vector2(0f, 1f);
		rt.anchoredPosition = new Vector2(left, -top);
		rt.sizeDelta = new Vector2(width, height);
	}

	private Text CreateText(Transform parent, string name, string content, int fontSize, TextAnchor alignment, Color color, FontStyle style)
	{
		GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
		go.layer = 5;
		RectTransform rt = go.GetComponent<RectTransform>();
		rt.SetParent(parent, false);
		Text text = go.GetComponent<Text>();
		text.font = GetFont();
		text.text = content;
		text.fontSize = fontSize;
		text.fontStyle = style;
		text.alignment = alignment;
		text.color = color;
		text.raycastTarget = false;
		text.supportRichText = false;
		text.horizontalOverflow = HorizontalWrapMode.Overflow;
		text.verticalOverflow = VerticalWrapMode.Overflow;
		return text;
	}

	private Button CreateButton(Transform parent, string name, string label, Color background, out Text labelText)
	{
		GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
		go.layer = 5;
		RectTransform rt = go.GetComponent<RectTransform>();
		rt.SetParent(parent, false);

		Image image = go.GetComponent<Image>();
		image.color = background;
		image.raycastTarget = true;

		Button button = go.GetComponent<Button>();
		button.targetGraphic = image;
		button.transition = Selectable.Transition.ColorTint;
		ColorBlock colors = button.colors;
		colors.normalColor = Color.white;
		colors.highlightedColor = Color.white;
		colors.pressedColor = new Color(0.75f, 0.75f, 0.75f, 1f);
		colors.selectedColor = Color.white;
		colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.5f);
		colors.colorMultiplier = 1f;
		colors.fadeDuration = 0.08f;
		button.colors = colors;
		button.navigation = new Navigation { mode = Navigation.Mode.None };

		labelText = CreateText(rt, "Label", label, 22, TextAnchor.MiddleLeft, Color.white, FontStyle.Normal);
		RectTransform labelRt = labelText.rectTransform;
		labelRt.anchorMin = Vector2.zero;
		labelRt.anchorMax = Vector2.one;
		labelRt.offsetMin = new Vector2(18f, 0f);
		labelRt.offsetMax = new Vector2(-18f, 0f);
		return button;
	}

	private Button CreateRowButton(RectTransform panel, string name, string label, float top, out Text status)
	{
		Text rowLabel;
		Button button = CreateButton(panel, name, label, new Color(0.14f, 0.16f, 0.22f, 0.98f), out rowLabel);
		PlaceTop(button.GetComponent<RectTransform>(), 24f, top, 512f, 44f);
		rowLabel.fontSize = 22;
		rowLabel.fontStyle = FontStyle.Bold;
		rowLabel.rectTransform.offsetMax = new Vector2(-110f, 0f);

		status = CreateText(button.transform, name + "Status", "OFF", 19, TextAnchor.MiddleRight, new Color(0.62f, 0.65f, 0.72f, 1f), FontStyle.Bold);
		RectTransform statusRt = status.rectTransform;
		statusRt.anchorMin = Vector2.zero;
		statusRt.anchorMax = Vector2.one;
		statusRt.offsetMin = Vector2.zero;
		statusRt.offsetMax = new Vector2(-18f, 0f);
		return button;
	}

	private Slider CreateSpeedSlider(Transform parent)
	{
		GameObject root = new GameObject("SpeedSlider", typeof(RectTransform), typeof(Slider));
		root.layer = 5;
		RectTransform rt = root.GetComponent<RectTransform>();
		rt.SetParent(parent, false);
		Slider slider = root.GetComponent<Slider>();
		slider.direction = Slider.Direction.LeftToRight;
		slider.transition = Selectable.Transition.ColorTint;
		slider.navigation = new Navigation { mode = Navigation.Mode.None };

		GameObject backgroundGo = new GameObject("Background", typeof(RectTransform), typeof(Image));
		backgroundGo.layer = 5;
		RectTransform backgroundRt = backgroundGo.GetComponent<RectTransform>();
		backgroundRt.SetParent(rt, false);
		backgroundRt.anchorMin = new Vector2(0f, 0.25f);
		backgroundRt.anchorMax = new Vector2(1f, 0.75f);
		backgroundRt.offsetMin = Vector2.zero;
		backgroundRt.offsetMax = Vector2.zero;
		Image background = backgroundGo.GetComponent<Image>();
		background.color = new Color(0.19f, 0.21f, 0.28f, 1f);
		background.raycastTarget = true;

		GameObject fillAreaGo = new GameObject("Fill Area", typeof(RectTransform));
		fillAreaGo.layer = 5;
		RectTransform fillAreaRt = fillAreaGo.GetComponent<RectTransform>();
		fillAreaRt.SetParent(rt, false);
		fillAreaRt.anchorMin = new Vector2(0f, 0.25f);
		fillAreaRt.anchorMax = new Vector2(1f, 0.75f);
		fillAreaRt.offsetMin = new Vector2(2f, 0f);
		fillAreaRt.offsetMax = new Vector2(-2f, 0f);

		GameObject fillGo = new GameObject("Fill", typeof(RectTransform), typeof(Image));
		fillGo.layer = 5;
		RectTransform fillRt = fillGo.GetComponent<RectTransform>();
		fillRt.SetParent(fillAreaRt, false);
		fillRt.anchorMin = Vector2.zero;
		fillRt.anchorMax = Vector2.one;
		fillRt.offsetMin = Vector2.zero;
		fillRt.offsetMax = Vector2.zero;
		Image fill = fillGo.GetComponent<Image>();
		fill.color = new Color(0.38f, 0.62f, 0.95f, 1f);
		fill.raycastTarget = false;

		GameObject handleAreaGo = new GameObject("Handle Slide Area", typeof(RectTransform));
		handleAreaGo.layer = 5;
		RectTransform handleAreaRt = handleAreaGo.GetComponent<RectTransform>();
		handleAreaRt.SetParent(rt, false);
		handleAreaRt.anchorMin = Vector2.zero;
		handleAreaRt.anchorMax = Vector2.one;
		handleAreaRt.offsetMin = new Vector2(11f, 0f);
		handleAreaRt.offsetMax = new Vector2(-11f, 0f);

		GameObject handleGo = new GameObject("Handle", typeof(RectTransform), typeof(Image));
		handleGo.layer = 5;
		RectTransform handleRt = handleGo.GetComponent<RectTransform>();
		handleRt.SetParent(handleAreaRt, false);
		handleRt.anchorMin = new Vector2(0f, 0f);
		handleRt.anchorMax = new Vector2(0f, 1f);
		handleRt.pivot = new Vector2(0.5f, 0.5f);
		handleRt.sizeDelta = new Vector2(22f, 0f);
		handleRt.anchoredPosition = Vector2.zero;
		Image handleImage = handleGo.GetComponent<Image>();
		handleImage.color = Color.white;
		handleImage.raycastTarget = true;

		slider.fillRect = fillRt;
		slider.handleRect = handleRt;
		slider.targetGraphic = handleImage;
		ColorBlock colors = slider.colors;
		colors.normalColor = Color.white;
		colors.highlightedColor = Color.white;
		colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
		colors.selectedColor = Color.white;
		colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.5f);
		colors.colorMultiplier = 1f;
		colors.fadeDuration = 0.08f;
		slider.colors = colors;
		return slider;
	}

	private void BuildIfNeeded()
	{
		if (built) return;
		built = true;

		GameObject canvasGo = new GameObject("UnityExplorerCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
		canvasGo.layer = 5;
		canvasGo.transform.SetParent(transform, false);
		menuCanvas = canvasGo.GetComponent<Canvas>();
		menuCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
		menuCanvas.sortingOrder = 32760;
		CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
		scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
		scaler.referenceResolution = new Vector2(1280f, 720f);
		scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
		scaler.matchWidthOrHeight = 1f;

		GameObject panelGo = new GameObject("UnityExplorerWindow", typeof(RectTransform), typeof(Image), typeof(Outline));
		panelGo.layer = 5;
		RectTransform panelRt = panelGo.GetComponent<RectTransform>();
		panelRt.SetParent(canvasGo.transform, false);
		panelRt.anchorMin = new Vector2(0.5f, 0.5f);
		panelRt.anchorMax = new Vector2(0.5f, 0.5f);
		panelRt.pivot = new Vector2(0.5f, 0.5f);
		panelRt.anchoredPosition = Vector2.zero;
		panelRt.sizeDelta = new Vector2(560f, 430f);
		Image panelImage = panelGo.GetComponent<Image>();
		panelImage.color = new Color(0.055f, 0.06f, 0.085f, 0.96f);
		panelImage.raycastTarget = true;
		Outline panelOutline = panelGo.GetComponent<Outline>();
		panelOutline.effectColor = new Color(0.8f, 0.83f, 0.9f, 1f);
		panelOutline.effectDistance = new Vector2(2.5f, -2.5f);
		panelOutline.useGraphicAlpha = true;

		Text title = CreateText(panelRt, "Title", "Unity Explorer", 28, TextAnchor.MiddleLeft, Color.white, FontStyle.Bold);
		PlaceTop(title.rectTransform, 24f, 14f, 460f, 42f);

		Text closeLabel;
		Button closeButton = CreateButton(panelRt, "Close Button", "X", new Color(0.24f, 0.12f, 0.12f, 1f), out closeLabel);
		PlaceTop(closeButton.GetComponent<RectTransform>(), 500f, 16f, 36f, 36f);
		closeLabel.alignment = TextAnchor.MiddleCenter;
		closeLabel.fontSize = 20;
		closeLabel.fontStyle = FontStyle.Bold;
		closeLabel.rectTransform.offsetMin = Vector2.zero;
		closeLabel.rectTransform.offsetMax = Vector2.zero;
		closeButton.onClick.AddListener(delegate { SetOpen(false); });

		Button noclipButton = CreateRowButton(panelRt, "Noclip", "Noclip", 68f, out noclipStatus);
		noclipButton.onClick.AddListener(delegate
		{
			SuperDeathCheats.Noclip = !SuperDeathCheats.Noclip;
			RefreshState();
		});

		Button immortalButton = CreateRowButton(panelRt, "Immortal", "Immortal", 118f, out immortalStatus);
		immortalButton.onClick.AddListener(delegate
		{
			SuperDeathCheats.Immortal = !SuperDeathCheats.Immortal;
			RefreshState();
		});

		Text speedLabel = CreateText(panelRt, "Speed Label", "Speed", 22, TextAnchor.MiddleLeft, Color.white, FontStyle.Bold);
		PlaceTop(speedLabel.rectTransform, 24f, 170f, 250f, 30f);
		speedValueText = CreateText(panelRt, "Speed Value", "1.0x", 20, TextAnchor.MiddleRight, new Color(0.78f, 0.85f, 1f, 1f), FontStyle.Bold);
		PlaceTop(speedValueText.rectTransform, 300f, 170f, 236f, 30f);

		speedSlider = CreateSpeedSlider(panelRt);
		PlaceTop(speedSlider.GetComponent<RectTransform>(), 24f, 204f, 512f, 26f);
		speedSlider.minValue = SuperDeathCheats.MinSpeed;
		speedSlider.maxValue = SuperDeathCheats.MaxSpeed;
		speedSlider.wholeNumbers = false;
		speedSlider.value = Mathf.Clamp(SuperDeathCheats.SpeedMultiplier, SuperDeathCheats.MinSpeed, SuperDeathCheats.MaxSpeed);
		speedSlider.onValueChanged.AddListener(delegate(float value)
		{
			SuperDeathCheats.SpeedMultiplier = Mathf.Clamp(value, SuperDeathCheats.MinSpeed, SuperDeathCheats.MaxSpeed);
			RefreshState();
		});

		Button infiniteItemsButton = CreateRowButton(panelRt, "Infinite Items", "Infinite Items", 242f, out infiniteItemsStatus);
		infiniteItemsButton.onClick.AddListener(delegate
		{
			SuperDeathCheats.InfiniteItems = !SuperDeathCheats.InfiniteItems;
			RefreshState();
		});

		Button infiniteStaminaButton = CreateRowButton(panelRt, "Infinite Stamina", "Infinite Stamina", 292f, out infiniteStaminaStatus);
		infiniteStaminaButton.onClick.AddListener(delegate
		{
			SuperDeathCheats.InfiniteStamina = !SuperDeathCheats.InfiniteStamina;
			RefreshState();
		});

		Text notebookLabel;
		Button notebookButton = CreateButton(panelRt, "Add Notebooks", "+256 Notebook", new Color(0.14f, 0.34f, 0.23f, 0.98f), out notebookLabel);
		PlaceTop(notebookButton.GetComponent<RectTransform>(), 24f, 350f, 512f, 46f);
		notebookLabel.alignment = TextAnchor.MiddleCenter;
		notebookLabel.fontSize = 22;
		notebookLabel.fontStyle = FontStyle.Bold;
		notebookLabel.rectTransform.offsetMin = Vector2.zero;
		notebookLabel.rectTransform.offsetMax = Vector2.zero;
		notebookButton.onClick.AddListener(delegate { AddNotebooks(); });

		canvasGo.SetActive(false);
		RefreshState();
	}

	private void AddNotebooks()
	{
		GameControllerScript gameController = UnityEngine.Object.FindObjectOfType<GameControllerScript>();
		if (gameController != null)
		{
			gameController.AddNotebooks(SuperDeathCheats.NotebookAddAmount);
		}
	}

	private static void SetStatus(Text status, bool on)
	{
		if (status == null) return;
		status.text = on ? "ON" : "OFF";
		status.color = on ? new Color(0.45f, 0.95f, 0.55f, 1f) : new Color(0.62f, 0.65f, 0.72f, 1f);
	}

	private void RefreshState()
	{
		if (!built) return;
		SetStatus(noclipStatus, SuperDeathCheats.Noclip);
		SetStatus(immortalStatus, SuperDeathCheats.Immortal);
		SetStatus(infiniteItemsStatus, SuperDeathCheats.InfiniteItems);
		SetStatus(infiniteStaminaStatus, SuperDeathCheats.InfiniteStamina);
		float speed = Mathf.Clamp(SuperDeathCheats.SpeedMultiplier, SuperDeathCheats.MinSpeed, SuperDeathCheats.MaxSpeed);
		if (speedValueText != null)
		{
			speedValueText.text = speed.ToString("0.0") + "x";
		}
		if (speedSlider != null && Mathf.Abs(speedSlider.value - speed) > 0.001f)
		{
			speedSlider.SetValueWithoutNotify(speed);
		}
	}
}
