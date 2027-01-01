using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BaldiMobileControls
{
    /// <summary>
    /// Self-contained mobile touch controls (joystick + buttons) using the original
    /// Baldi's Basics layout and graphics. No Control Freak 2 / Rewired dependency.
    /// Attach to the root of "Baldi Mobile Controls.prefab".
    /// Input is polled from UnityEngine.Input (works with touch and mouse in editor).
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Baldi Mobile Controls/Baldi Touch Controls")]
    public class BaldiTouchControls : MonoBehaviour
    {
        private class ButtonState
        {
            public string key;
            public RectTransform rect;
            public bool held;
            public Image fill;
            public Color fillColor;
            public bool hasFill;
        }

        private RectTransform joystickRect;
        private RectTransform stickRect;
        private float joystickRadius = 45f;
        private readonly Dictionary<string, ButtonState> buttons = new Dictionary<string, ButtonState>();
        private readonly Dictionary<int, string> bindings = new Dictionary<int, string>();
        private readonly Dictionary<int, Vector2> lookLastPos = new Dictionary<int, Vector2>();
        private const string JoystickKey = "__joystick";
        private const string LookKey = "__look";
        private const int MouseId = -1000;

        private Vector2 move;
        private Vector2 lookDelta;
        private bool pausedHeld;
        private bool runActive;
        private bool itemSlotsInvisible;
        private bool continueMode;
        private bool inputBlocked;

        // ---- Public state ----
        public Vector2 Move { get { return move; } }
        public Vector2 LookDelta { get { return lookDelta; } }
        public bool RunActive { get { return runActive; } }
        public RectTransform GetButtonRect(string key)
        {
            ButtonState s;
            if (buttons.TryGetValue(key, out s)) return s.rect;
            return null;
        }

        // Run is a toggle (as in the original mobile controls): its fill turns
        // red while running is enabled and returns to the normal white when off.
        public void SetRunActive(bool active)
        {
            runActive = active;
            ButtonState s;
            if (buttons.TryGetValue("Run Button", out s) && s.hasFill && s.fill != null)
            {
                if (active) s.fill.color = new Color(1f, 0.12f, 0.12f, 0.85f);
                else s.fill.color = s.fillColor;
            }
        }

        public void SetInputBlocked(bool blocked)
        {
            if (inputBlocked == blocked) return;
            inputBlocked = blocked;
            ReleaseAll();
        }

        public void SetItemSlotsInvisible(bool invisible)
        {
            itemSlotsInvisible = invisible;
            if (!invisible) return;
            string[] keys = { "Item1 Button", "Item2 Button", "Item3 Button" };
            for (int i = 0; i < keys.Length; i++)
            {
                ButtonState s;
                if (!buttons.TryGetValue(keys[i], out s) || s.rect == null) continue;
                Graphic[] graphics = s.rect.GetComponentsInChildren<Graphic>(true);
                for (int j = 0; j < graphics.Length; j++)
                {
                    if (graphics[j] == null) continue;
                    Color c = graphics[j].color;
                    c.a = 0f;
                    graphics[j].color = c;
                    graphics[j].raycastTarget = false;
                }
            }
        }
        public bool RunHeld { get { return IsHeld("Run Button"); } }
        public bool LookHeld { get { return IsHeld("Look Button"); } }
        public bool InteractHeld { get { return IsHeld("Interact Button"); } }
        public bool ItemHeld { get { return IsHeld("Item Button"); } }
        public bool PauseHeld { get { return pausedHeld; } }
        public bool EHeld { get { return false; } }
        public bool QHeld { get { return false; } }
        public bool TabHeld { get { return false; } }
        public bool DropHeld { get { return IsHeld("Drop Button"); } }
        public bool ContinueHeld { get { return IsHeld("Continue Button"); } }
        public bool Item1Held { get { return IsHeld("Item1 Button"); } }
        public bool Item2Held { get { return IsHeld("Item2 Button"); } }
        public bool Item3Held { get { return IsHeld("Item3 Button"); } }
        public bool IsItemSlotHeld(int slot) { return IsHeld("Item" + slot + " Button"); }

        // ---- Events ----
        public event Action<Vector2> MoveChanged;
        public event Action InteractPressed;
        public event Action InteractReleased;
        public event Action ItemPressed;
        public event Action ItemReleased;
        public event Action RunPressed;
        public event Action RunReleased;
        public event Action LookPressed;
        public event Action LookReleased;
        public event Action PausePressed;
        public event Action PauseReleased;
        public event Action<int> ItemSlotPressed;   // slot 1..3
        public event Action<int> ItemSlotReleased;  // slot 1..3
        public event Action DropPressed;
        public event Action DropReleased;

        private bool IsHeld(string key)
        {
            ButtonState s;
            return buttons.TryGetValue(key, out s) && s.held;
        }

        private void Awake()
        {
            Transform joy = FindDeep(transform, "Touch Joystick");
            if (joy != null)
            {
                joystickRect = joy as RectTransform;
                Transform stick = FindDeep(joy, "Stick");
                if (stick != null) stickRect = stick as RectTransform;
            }
            if (joystickRect != null)
            {
                // Original mobile controls: travel radius equals the white base
                // circle radius, so at full tilt the stick center reaches the
                // base edge and the blue stick sticks halfway outside it.
                joystickRadius = Mathf.Max(1f, Mathf.Min(joystickRect.rect.width, joystickRect.rect.height) * 0.5f);
            }
            EnsureDropButton();
            HideButton("E Button");
            HideButton("Q Button");
            AddButton("Interact Button");
            AddButton("Item Button");
            AddButton("Run Button");
            AddButton("Look Button");
            AddButton("Continue Button");
            AddButton("Item1 Button");
            AddButton("Item2 Button");
            AddButton("Item3 Button");
            AddButton("Pause Button");
            AddButton("Drop Button");
            ButtonState cont;
            if (buttons.TryGetValue("Continue Button", out cont) && cont.rect != null)
            {
                cont.rect.gameObject.SetActive(false);
            }
            SetItemSlotsInvisible(true);
            SetRunActive(false);
        }

        private void HideButton(string key)
        {
            Transform t = FindDeep(transform, key);
            if (t != null) t.gameObject.SetActive(false);
        }

        private void AddButton(string key)
        {
            Transform t = FindDeep(transform, key);
            if (t == null) return;
            ButtonState s = new ButtonState();
            s.key = key;
            s.rect = t as RectTransform;
            Transform fill = t.Find("Fill");
            if (fill != null)
            {
                s.fill = fill.GetComponent<Image>();
                if (s.fill != null)
                {
                    s.fillColor = s.fill.color;
                    s.hasFill = true;
                }
            }
            buttons[key] = s;
        }

        private void EnsureDropButton()
        {
            Transform touchController = FindDeep(transform, "Touch Controller");
            if (touchController == null) return;
            if (FindDeep(transform, "Drop Button") != null) return;

            Transform interactButton = FindDeep(transform, "Interact Button");
            Image fillSource = null;
            Image outlineSource = null;
            if (interactButton != null)
            {
                Transform ft = interactButton.Find("Fill");
                if (ft != null) fillSource = ft.GetComponent<Image>();
                Transform ot = interactButton.Find("Outline");
                if (ot != null) outlineSource = ot.GetComponent<Image>();
            }

            GameObject dropGo = new GameObject("Drop Button", typeof(RectTransform));
            dropGo.layer = touchController.gameObject.layer;
            RectTransform dropRt = dropGo.GetComponent<RectTransform>();
            dropRt.SetParent(touchController, false);
            dropRt.anchorMin = new Vector2(1f, 0f);
            dropRt.anchorMax = new Vector2(1f, 0f);
            dropRt.pivot = new Vector2(0.5f, 0.5f);
            dropRt.anchoredPosition = new Vector2(-162.5f, 160f);
            dropRt.sizeDelta = new Vector2(70f, 70f);
            dropRt.localScale = Vector3.one;

            GameObject fillGo = new GameObject("Fill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            fillGo.layer = dropGo.layer;
            RectTransform fillRt = fillGo.GetComponent<RectTransform>();
            fillRt.SetParent(dropRt, false);
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.offsetMin = Vector2.zero;
            fillRt.offsetMax = Vector2.zero;
            Image fill = fillGo.GetComponent<Image>();
            if (fillSource != null) fill.sprite = fillSource.sprite;
            fill.color = new Color(1f, 1f, 1f, 0f);
            fill.raycastTarget = false;

            GameObject outlineGo = new GameObject("Outline", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            outlineGo.layer = dropGo.layer;
            RectTransform outlineRt = outlineGo.GetComponent<RectTransform>();
            outlineRt.SetParent(dropRt, false);
            outlineRt.anchorMin = Vector2.zero;
            outlineRt.anchorMax = Vector2.one;
            outlineRt.offsetMin = Vector2.zero;
            outlineRt.offsetMax = Vector2.zero;
            Image outline = outlineGo.GetComponent<Image>();
            if (outlineSource != null) outline.sprite = outlineSource.sprite;
            outline.color = new Color(1f, 1f, 1f, 0.9f);
            outline.raycastTarget = false;

            GameObject textGo = new GameObject("Text", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            textGo.layer = dropGo.layer;
            RectTransform textRt = textGo.GetComponent<RectTransform>();
            textRt.SetParent(dropRt, false);
            textRt.anchorMin = Vector2.zero;
            textRt.anchorMax = Vector2.one;
            textRt.offsetMin = new Vector2(3f, 2f);
            textRt.offsetMax = new Vector2(-3f, -2f);
            Text label = textGo.GetComponent<Text>();
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null) font = Font.CreateDynamicFontFromOSFont("Arial", 20);
            label.font = font;
            label.text = "DROP";
            label.fontSize = 19;
            label.fontStyle = FontStyle.Bold;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = Color.white;
            label.raycastTarget = false;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 10;
            label.resizeTextMaxSize = 19;
            Outline textOutline = textGo.AddComponent<Outline>();
            textOutline.effectColor = new Color(0f, 0f, 0f, 0.85f);
            textOutline.effectDistance = new Vector2(1.2f, -1.2f);
            textOutline.useGraphicAlpha = true;
        }

        private static Transform FindDeep(Transform root, string name)
        {
            Transform[] all = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++)
                if (all[i].name == name) return all[i];
            return null;
        }

        // Defeat/results screens show only one large white-circle ENTER button.
        public void SetContinueMode(bool enabled)
        {
            if (continueMode == enabled) return;
            continueMode = enabled;
            ReleaseAll();
            Transform scaled = FindDeep(transform, "SimpleTouchScaled");
            Transform dpi = FindDeep(transform, "SimpleTouchDPI");
            if (scaled != null) scaled.gameObject.SetActive(!enabled);
            if (dpi != null)
            {
                dpi.gameObject.SetActive(true);
                Transform tc = FindDeep(dpi, "Touch Controller");
                if (tc != null)
                {
                    for (int i = 0; i < tc.childCount; i++)
                    {
                        Transform ch = tc.GetChild(i);
                        ch.gameObject.SetActive(enabled ? ch.name == "Continue Button" : (ch.name != "Continue Button" && ch.name != "Q Button" && ch.name != "E Button"));
                    }
                }
            }
        }

        private void OnDisable()
        {
            ReleaseAll();
        }

        private void ReleaseAll()
        {
            List<int> ids = new List<int>(bindings.Keys);
            for (int i = 0; i < ids.Count; i++) ReleaseBinding(ids[i]);
            bindings.Clear();
            lookLastPos.Clear();
            lookDelta = Vector2.zero;
            pausedHeld = false;
            move = Vector2.zero;
            if (stickRect != null) stickRect.anchoredPosition = Vector2.zero;
        }

        private void Update()
        {
            if (joystickRect == null && buttons.Count == 0) return;

            lookDelta = Vector2.zero;
            if (inputBlocked)
            {
                UpdateBlockedTabOnly();
                return;
            }
            int n = Input.touchCount;
            for (int i = 0; i < n; i++)
            {
                Touch touch = Input.GetTouch(i);
                if (touch.phase == TouchPhase.Began)
                {
                    TryBind(touch.fingerId, touch.position);
                }
                else if (touch.phase == TouchPhase.Moved || touch.phase == TouchPhase.Stationary)
                {
                    UpdateBinding(touch.fingerId, touch.position);
                }
                else if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
                {
                    ReleaseBinding(touch.fingerId);
                }
            }

            // Mouse fallback for testing in Unity Editor (when no real touches).
            if (Input.touchCount == 0)
            {
                if (Input.GetMouseButtonDown(0)) TryBind(MouseId, Input.mousePosition);
                else if (Input.GetMouseButton(0)) UpdateBinding(MouseId, Input.mousePosition);
                else if (Input.GetMouseButtonUp(0)) ReleaseBinding(MouseId);
            }
        }

        private void UpdateBlockedTabOnly()
        {
            ButtonState tab;
            if (!buttons.TryGetValue("TAB Button", out tab) || tab.rect == null || !tab.rect.gameObject.activeInHierarchy)
            {
                return;
            }
            int n = Input.touchCount;
            for (int i = 0; i < n; i++)
            {
                Touch touch = Input.GetTouch(i);
                int id = touch.fingerId;
                if (touch.phase == TouchPhase.Began)
                {
                    if (RectTransformUtility.RectangleContainsScreenPoint(tab.rect, touch.position, null))
                    {
                        bindings[id] = "TAB Button";
                        Press(tab);
                    }
                }
                else if (touch.phase == TouchPhase.Moved || touch.phase == TouchPhase.Stationary)
                {
                    string key;
                    if (bindings.TryGetValue(id, out key) && key == "TAB Button" && !RectTransformUtility.RectangleContainsScreenPoint(tab.rect, touch.position, null))
                    {
                        ReleaseBinding(id);
                    }
                }
                else if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
                {
                    string key;
                    if (bindings.TryGetValue(id, out key) && key == "TAB Button")
                    {
                        ReleaseBinding(id);
                    }
                }
            }
            if (n == 0)
            {
                if (Input.GetMouseButtonDown(0))
                {
                    Vector2 mousePosition = Input.mousePosition;
                    if (RectTransformUtility.RectangleContainsScreenPoint(tab.rect, mousePosition, null))
                    {
                        bindings[MouseId] = "TAB Button";
                        Press(tab);
                    }
                }
                else if (Input.GetMouseButtonUp(0))
                {
                    string key;
                    if (bindings.TryGetValue(MouseId, out key) && key == "TAB Button")
                    {
                        ReleaseBinding(MouseId);
                    }
                }
            }
        }

        private void TryBind(int id, Vector2 screenPos)
        {
            if (bindings.ContainsKey(id)) return;

            // Joystick first (bigger touch area).
            if (joystickRect != null && joystickRect.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(joystickRect, screenPos, null))
            {
                bindings[id] = JoystickKey;
                UpdateJoystick(screenPos);
                return;
            }

            foreach (KeyValuePair<string, ButtonState> kv in buttons)
            {
                ButtonState s = kv.Value;
                if (s.rect != null && s.rect.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(s.rect, screenPos, null))
                {
                    bindings[id] = kv.Key;
                    Press(s);
                    return;
                }
            }

            // Anywhere else on screen is the swipe-to-look area (the original
            // controls had invisible TouchPad regions for camera look).
            bindings[id] = LookKey;
            lookLastPos[id] = screenPos;
        }

        private void UpdateBinding(int id, Vector2 screenPos)
        {
            string key;
            if (!bindings.TryGetValue(id, out key)) return;
            if (key == JoystickKey)
            {
                UpdateJoystick(screenPos);
            }
            else if (key == LookKey)
            {
                Vector2 last;
                if (lookLastPos.TryGetValue(id, out last))
                {
                    lookDelta += screenPos - last;
                    lookLastPos[id] = screenPos;
                }
                else
                {
                    lookLastPos[id] = screenPos;
                }
            }
            else
            {
                // Keep the button held while the finger is down. (Original controls keep it held.)
            }
        }

        private void ReleaseBinding(int id)
        {
            string key;
            if (!bindings.TryGetValue(id, out key)) return;
            bindings.Remove(id);
            if (key == JoystickKey)
            {
                SetMove(Vector2.zero);
                if (stickRect != null) stickRect.anchoredPosition = Vector2.zero;
            }
            else if (key == LookKey)
            {
                lookLastPos.Remove(id);
            }
            else
            {
                ButtonState s;
                if (buttons.TryGetValue(key, out s)) Release(s);
            }
        }

        private void UpdateJoystick(Vector2 screenPos)
        {
            if (joystickRect == null) return;
            Vector2 local;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(joystickRect, screenPos, null, out local))
                return;
            Rect r = joystickRect.rect;
            Vector2 center = new Vector2((0.5f - joystickRect.pivot.x) * r.width, (0.5f - joystickRect.pivot.y) * r.height);
            Vector2 delta = local - center;
            Vector2 value = delta / joystickRadius;
            if (value.magnitude > 1f) value = value.normalized;
            SetMove(value);
            if (stickRect != null) stickRect.anchoredPosition = value * joystickRadius;
        }

        private void SetMove(Vector2 value)
        {
            if (move == value) return;
            move = value;
            if (MoveChanged != null) MoveChanged(move);
        }

        private void Press(ButtonState s)
        {
            if (s.held) return;
            s.held = true;
            bool isRun = s.key == "Run Button";
            bool isItemSlot = s.key.StartsWith("Item") && s.key.EndsWith(" Button") && s.key != "Item Button";
            if (!isRun && !isItemSlot && s.key != "Drop Button" && s.hasFill && s.fill != null)
            {
                Color c = s.fillColor;
                c.a = Mathf.Min(1f, c.a + 0.45f);
                s.fill.color = c;
            }
            switch (s.key)
            {
                case "Interact Button": if (InteractPressed != null) InteractPressed(); break;
                case "Item Button": if (ItemPressed != null) ItemPressed(); break;
                case "Run Button": if (RunPressed != null) RunPressed(); break;
                case "Look Button": if (LookPressed != null) LookPressed(); break;
                case "Pause Button": pausedHeld = true; if (PausePressed != null) PausePressed(); break;
                case "Item1 Button": if (ItemSlotPressed != null) ItemSlotPressed(1); break;
                case "Item2 Button": if (ItemSlotPressed != null) ItemSlotPressed(2); break;
                case "Item3 Button": if (ItemSlotPressed != null) ItemSlotPressed(3); break;
                case "Drop Button": if (DropPressed != null) DropPressed(); break;
            }
        }

        private void Release(ButtonState s)
        {
            if (!s.held) return;
            s.held = false;
            bool isRun = s.key == "Run Button";
            bool isItemSlot = s.key.StartsWith("Item") && s.key.EndsWith(" Button") && s.key != "Item Button";
            if (!isRun && !isItemSlot && s.key != "Drop Button" && s.hasFill && s.fill != null) s.fill.color = s.fillColor;
            switch (s.key)
            {
                case "Interact Button": if (InteractReleased != null) InteractReleased(); break;
                case "Item Button": if (ItemReleased != null) ItemReleased(); break;
                case "Run Button": if (RunReleased != null) RunReleased(); break;
                case "Look Button": if (LookReleased != null) LookReleased(); break;
                case "Pause Button": pausedHeld = false; if (PauseReleased != null) PauseReleased(); break;
                case "Item1 Button": if (ItemSlotReleased != null) ItemSlotReleased(1); break;
                case "Item2 Button": if (ItemSlotReleased != null) ItemSlotReleased(2); break;
                case "Item3 Button": if (ItemSlotReleased != null) ItemSlotReleased(3); break;
                case "Drop Button": if (DropReleased != null) DropReleased(); break;
            }
        }
    }
}
