using System;
using Il2CppCommon.Prefabs.CommonButton;
using Il2CppProject.HomeScene.RoomScene.DesktopCompanionScene;
using Il2CppProject.HomeScene.RoomScene.DesktopCompanionScene.DesktopCompanionAvatarFrameObject;
using Il2CppProject.HomeScene.RoomScene.DesktopCompanionScene.DesktopCompanionEmoteButtonObject;
using Il2CppProject.HomeScene.RoomScene.DesktopCompanionScene.DesktopCompanionSettingsButtonObject;
using Il2CppTMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace GoghPetChat
{
    // MyMission editor: a capsule input that takes the place of the self head bubble (opened from the toolbar cloud
    // button or by clicking the bubble). Enter / checkmark / click outside = save, Esc = cancel.
    internal sealed class CompanionMissionEditor : IDisposable
    {
        private const float CapsuleHeight = 32f;
        private const float MinCapsuleWidth = 112f;
        private const float TextPadH = 14f;
        private const float CaretRoom = 6f;
        private const float InputFontSize = 13.5f;
        private const float ScreenMargin = 8f;

        private readonly DesktopCompanionAvatarFrameObjectView _frameView;
        private GameObject _toolbarButtonGo;
        private RectTransform _toolbarButtonRect;
        private Image _toolbarIconImage;
        private GameObject _panelGo;
        private RectTransform _panelRect;
        private TMP_InputField _inputField;
        private TextMeshProUGUI _textTmp;
        private TextMeshProUGUI _placeholderTmp;
        private Sprite _capsuleSprite;
        private Sprite _cloudSprite;
        private Sprite _confirmSprite;
        private bool _isOpen;
        private bool _disposed;
        private float _nextButtonRetryTime;
        private int _openedFrame = -1;
        private bool _wasMouseDown;
        private Rect _panelScreenRect;
        private bool _hasPanelScreenRect;

        public bool IsEditorOpen => _isOpen;
        public GameObject PanelGo => _panelGo;

        public CompanionMissionEditor(DesktopCompanionAvatarFrameObjectView frameView)
        {
            _frameView = frameView;
            _capsuleSprite = CompanionHeadPlates.CreateRoundedRectSprite(64, 64, 31);
            _cloudSprite = CreateThoughtCloudSprite(128, 128);
            _confirmSprite = CreateCheckmarkSprite(128, 128);
        }

        public bool TryGetPanelScreenRect(out Rect rect)
        {
            rect = _panelScreenRect;
            return _isOpen && _hasPanelScreenRect;
        }

        public void EnsureToolbarButton()
        {
            if (_disposed || _toolbarButtonGo != null)
                return;

            if (Time.unscaledTime < _nextButtonRetryTime)
                return;
            _nextButtonRetryTime = Time.unscaledTime + 0.5f;

            GameObject templateGo = FindToolbarButtonTemplate();
            if (templateGo == null || templateGo.transform.parent == null)
                return;

            Transform toolbarParent = templateGo.transform.parent;

            // Clone under an inactive holder so no Awake/OnEnable/Start runs on the copy before the game's
            // Zenject context/kernel and view logic are stripped (otherwise MonoKernel.Start throws a NullReferenceException).
            var holder = new GameObject("GoghPetChat_CloneHolder");
            holder.SetActive(false);
            GameObject clone;
            try
            {
                clone = UnityEngine.Object.Instantiate(templateGo, holder.transform, false);
                clone.name = "GoghPetChat_ToolbarButton";
                StripGameLogicComponents(clone);
                clone.transform.SetParent(toolbarParent, false);
            }
            finally
            {
                UnityEngine.Object.Destroy(holder);
            }

            Button btn = clone.GetComponentInChildren<Button>(true);
            if (btn == null)
                btn = clone.AddComponent<Button>();
            btn.onClick = new Button.ButtonClickedEvent();
            btn.onClick.AddListener((UnityAction)OnToolbarButtonClicked);
            btn.interactable = true;

            ApplyIconToClonedButton(clone, btn);

            var layoutGroup = toolbarParent.GetComponent<LayoutGroup>();
            _toolbarButtonRect = clone.GetComponent<RectTransform>();
            if (layoutGroup == null && _toolbarButtonRect != null)
                PositionManuallyNextToSiblings(toolbarParent, _toolbarButtonRect);

            if (_toolbarButtonRect != null)
                GoghPetChatMod.RegisterSurroundingUI(_frameView, _toolbarButtonRect);

            clone.SetActive(true);
            _toolbarButtonGo = clone;

            GoghPetChatMod.Log.Msg($"Toolbar MyMission button injected under '{toolbarParent.name}' (LayoutGroup={(layoutGroup != null ? layoutGroup.GetIl2CppType().Name : "none")}).");
        }

        private static void StripGameLogicComponents(GameObject clone)
        {
            var setView = clone.GetComponent<DesktopCompanionSettingsButtonObjectView>();
            if (setView != null) UnityEngine.Object.DestroyImmediate(setView);
            var emoteView = clone.GetComponent<DesktopCompanionEmoteButtonObjectView>();
            if (emoteView != null) UnityEngine.Object.DestroyImmediate(emoteView);

            var commonBtns = clone.GetComponentsInChildren<CommonButtonBehaviour>(true);
            for (int i = 0; i < commonBtns.Length; i++)
            {
                if (commonBtns[i] != null)
                    UnityEngine.Object.DestroyImmediate(commonBtns[i]);
            }

            // GameObjectContext / MonoKernel / installers copied from the template were never injected by a container
            var comps = clone.GetComponentsInChildren<Component>(true);
            for (int i = comps.Length - 1; i >= 0; i--)
            {
                var c = comps[i];
                if (c != null && IsZenjectComponent(c))
                    UnityEngine.Object.DestroyImmediate(c);
            }
        }

        private static bool IsZenjectComponent(Component c)
        {
            try
            {
                for (var t = c.GetIl2CppType(); t != null; t = t.BaseType)
                {
                    string ns = t.Namespace;
                    if (ns != null && ns.IndexOf("Zenject", StringComparison.Ordinal) >= 0)
                        return true;
                }
            }
            catch { }
            return false;
        }

        private GameObject FindToolbarButtonTemplate()
        {
            if (GoghPetChatMod.ActiveSettingsButtonView != null)
                return GoghPetChatMod.ActiveSettingsButtonView.gameObject;
            if (GoghPetChatMod.ActiveEmoteButtonView != null)
                return GoghPetChatMod.ActiveEmoteButtonView.gameObject;

            try
            {
                var hoverRoot = _frameView._hoverUI != null ? _frameView._hoverUI.transform : _frameView.transform;
                var sv = hoverRoot.GetComponentInChildren<DesktopCompanionSettingsButtonObjectView>(true);
                if (sv != null) return sv.gameObject;
                var ev = hoverRoot.GetComponentInChildren<DesktopCompanionEmoteButtonObjectView>(true);
                if (ev != null) return ev.gameObject;
            }
            catch { }

            return null;
        }

        // Always our own white glyphs: the room MyMission button sprites are complete round buttons (dark disc + small glyph)
        // and render as a tiny boxed icon in the companion toolbar, unlike the other white toolbar glyphs.
        private Sprite GetCurrentButtonSprite() => _isOpen ? _confirmSprite : _cloudSprite;

        private void RefreshToolbarIcon()
        {
            if (_toolbarIconImage == null) return;
            Sprite want = GetCurrentButtonSprite();
            if (want != null && _toolbarIconImage.sprite != want)
                _toolbarIconImage.sprite = want;
        }

        private void ApplyIconToClonedButton(GameObject clone, Button btn)
        {
            Sprite iconSprite = GetCurrentButtonSprite();

            var tmps = clone.GetComponentsInChildren<TMP_Text>(true);
            for (int i = 0; i < tmps.Length; i++)
            {
                if (tmps[i] != null)
                    tmps[i].gameObject.SetActive(false);
            }

            var imgs = clone.GetComponentsInChildren<Image>(true);
            Image replaced = null;
            for (int i = 0; i < imgs.Length; i++)
            {
                var img = imgs[i];
                if (img == null || !IsActiveWithin(img.gameObject, clone)) continue;
                string n = img.gameObject.name ?? "";
                if (img.color.a < 0.05f) continue;
                if (n.IndexOf("bg", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    n.IndexOf("back", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    n.IndexOf("frame", StringComparison.OrdinalIgnoreCase) >= 0)
                    continue;

                if (replaced == null)
                {
                    img.sprite = iconSprite;
                    img.overrideSprite = null;
                    img.type = Image.Type.Simple;
                    img.preserveAspect = true;
                    replaced = img;
                }
                else
                {
                    img.gameObject.SetActive(false);
                }
            }

            if (replaced == null)
            {
                var iconGo = new GameObject("MyMissionCloudIcon");
                iconGo.transform.SetParent(btn.transform, false);
                var rt = iconGo.AddComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.15f, 0.15f);
                rt.anchorMax = new Vector2(0.85f, 0.85f);
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
                replaced = iconGo.AddComponent<Image>();
                replaced.sprite = iconSprite;
                replaced.preserveAspect = true;
                replaced.color = Color.white;
                replaced.raycastTarget = false;
            }

            _toolbarIconImage = replaced;
        }

        private static bool IsActiveWithin(GameObject go, GameObject root)
        {
            for (Transform t = go.transform; t != null; t = t.parent)
            {
                if (!t.gameObject.activeSelf)
                    return false;
                if (t.gameObject.Pointer == root.Pointer)
                    return true;
            }
            return true;
        }

        private static Texture2D NewGlyphTexture(int w, int h)
        {
            // Mipmapped so the 128px glyph stays smooth when shown at toolbar size (~24px)
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, true);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Trilinear;
            return tex;
        }

        private static Sprite CreateThoughtCloudSprite(int w, int h)
        {
            var tex = NewGlyphTexture(w, h);
            var pixels = new Color32[w * h];

            var circles = new (float cx, float cy, float r)[]
            {
                (0.50f, 0.67f, 0.19f),
                (0.32f, 0.57f, 0.16f),
                (0.68f, 0.57f, 0.16f),
                (0.43f, 0.52f, 0.16f),
                (0.57f, 0.52f, 0.16f),
                (0.39f, 0.28f, 0.075f),
                (0.28f, 0.17f, 0.048f),
            };

            // Enlarge the glyph to fill the icon box like the other toolbar glyphs
            const float scale = 1.18f;
            const float pivotX = 0.5f, pivotY = 0.49f;

            for (int y = 0; y < h; y++)
            {
                float ny = pivotY + ((y + 0.5f) / h - pivotY) / scale;
                for (int x = 0; x < w; x++)
                {
                    float nx = pivotX + ((x + 0.5f) / w - pivotX) / scale;
                    float minSignedDist = 10f;
                    for (int c = 0; c < circles.Length; c++)
                    {
                        float dx = nx - circles[c].cx;
                        float dy = ny - circles[c].cy;
                        float d = Mathf.Sqrt(dx * dx + dy * dy) - circles[c].r;
                        if (d < minSignedDist) minSignedDist = d;
                    }

                    float alpha = Mathf.Clamp01(-minSignedDist * scale * w + 0.5f);
                    pixels[y * w + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(true, true);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite CreateCheckmarkSprite(int w, int h)
        {
            var tex = NewGlyphTexture(w, h);
            var pixels = new Color32[w * h];

            Vector2 p0 = new Vector2(0.18f, 0.52f);
            Vector2 p1 = new Vector2(0.41f, 0.29f);
            Vector2 p2 = new Vector2(0.82f, 0.72f);
            float halfThick = 0.075f;

            for (int y = 0; y < h; y++)
            {
                float ny = (y + 0.5f) / h;
                for (int x = 0; x < w; x++)
                {
                    float nx = (x + 0.5f) / w;
                    Vector2 p = new Vector2(nx, ny);
                    float d1 = DistToSegment(p, p0, p1);
                    float d2 = DistToSegment(p, p1, p2);
                    float d = Mathf.Min(d1, d2) - halfThick;
                    float alpha = Mathf.Clamp01(-d * w + 0.5f);
                    pixels[y * w + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(true, true);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
        }

        private static float DistToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float lenSq = ab.sqrMagnitude;
            if (lenSq < 1e-6f) return Vector2.Distance(p, a);
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq);
            return Vector2.Distance(p, a + ab * t);
        }

        private static void PositionManuallyNextToSiblings(Transform parent, RectTransform target)
        {
            float maxX = float.NegativeInfinity;
            float secondMaxX = float.NegativeInfinity;
            float refY = target.anchoredPosition.y;
            float fallbackStep = target.rect.width > 1f ? target.rect.width + 6f : 38f;

            for (int i = 0; i < parent.childCount; i++)
            {
                var child = parent.GetChild(i);
                if (child == null || child == target || !child.gameObject.activeSelf) continue;
                var rt = child.GetComponent<RectTransform>();
                if (rt == null) continue;
                float x = rt.anchoredPosition.x;
                if (x > maxX)
                {
                    secondMaxX = maxX;
                    maxX = x;
                    refY = rt.anchoredPosition.y;
                }
                else if (x > secondMaxX)
                {
                    secondMaxX = x;
                }
            }

            float step = (maxX > float.NegativeInfinity && secondMaxX > float.NegativeInfinity && (maxX - secondMaxX) > 4f)
                ? (maxX - secondMaxX)
                : fallbackStep;
            if (maxX > float.NegativeInfinity)
                target.anchoredPosition = new Vector2(maxX + step, refY);
        }

        // Cloud click -> open capsule input & switch icon to checkmark; Checkmark click -> commit & close
        private void OnToolbarButtonClicked()
        {
            if (_isOpen)
                ConfirmAndClose();
            else
                OpenEditor();
        }

        public void OpenEditor()
        {
            if (_disposed || _frameView == null || _frameView._canvas == null || _isOpen)
                return;

            EnsurePanelBuilt();
            if (_panelGo == null)
                return;

            GoghPetChatMod.GetLocalProfile(out _, out string currentMission, out _);
            _inputField.SetTextWithoutNotify(currentMission ?? "");

            _isOpen = true;
            _openedFrame = Time.frameCount;
            // Treat a button still held from the opening click as already pressed (no instant close)
            _wasMouseDown = CompanionMenuPlacement.IsLeftButtonDownGlobal();
            RefreshToolbarIcon();
            _panelGo.SetActive(true);
            _panelRect.SetAsLastSibling();
            UpdatePanelWidth(force: true);
            PlacePanel();

            try
            {
                if (EventSystem.current != null)
                    EventSystem.current.SetSelectedGameObject(_inputField.gameObject);
                _inputField.ActivateInputField();
                _inputField.MoveTextEnd(false);
            }
            catch { }
        }

        public void CloseEditor()
        {
            _isOpen = false;
            _hasPanelScreenRect = false;
            RefreshToolbarIcon();
            if (_inputField != null)
            {
                try { _inputField.DeactivateInputField(true); } catch { }
            }
            if (_panelGo != null)
                _panelGo.SetActive(false);
        }

        private void ConfirmAndClose()
        {
            if (!_isOpen)
                return;
            string val = _inputField != null ? _inputField.text : "";
            GoghPetChatMod.CommitLocalMyMission(val);
            CloseEditor();
        }

        public void Tick()
        {
            if (_disposed)
                return;

            RefreshToolbarIcon();

            if (!_isOpen || _panelGo == null)
                return;

            UpdatePanelWidth(force: false);
            PlacePanel();

            try
            {
                var kb = Keyboard.current;
                if (kb != null && kb.escapeKey != null && kb.escapeKey.wasPressedThisFrame)
                {
                    CloseEditor();
                    return;
                }
            }
            catch { }

            // Click anywhere else (not the capsule, not the toolbar checkmark) saves and closes. Empty areas of the transparent
            // window pass clicks through to the desktop, so Unity never sees them: poll the button state globally instead.
            try
            {
                bool down = CompanionMenuPlacement.IsLeftButtonDownGlobal();
                var mouse = Mouse.current;
                if (mouse != null && mouse.leftButton.isPressed)
                    down = true;

                bool pressedNow = down && !_wasMouseDown && Time.frameCount != _openedFrame;
                _wasMouseDown = down;

                if (pressedNow)
                {
                    Vector2 p;
                    if (!CompanionMenuPlacement.TryGetCursorUnityPosition(out p))
                        p = mouse != null ? mouse.position.ReadValue() : Vector2.zero;
                    bool onPanel = _hasPanelScreenRect && _panelScreenRect.Contains(p);
                    bool onButton = IsOverToolbarButton(p);
                    if (!onPanel && !onButton)
                        ConfirmAndClose();
                }
            }
            catch { }
        }

        private bool IsOverToolbarButton(Vector2 p)
        {
            if (_toolbarButtonRect == null || _toolbarButtonGo == null || !_toolbarButtonGo.activeInHierarchy)
                return false;
            return CompanionMenuPlacement.GetWorldRect(_toolbarButtonRect).Contains(p);
        }

        private void EnsurePanelBuilt()
        {
            if (_panelGo != null)
                return;

            var font = GoghPetChatMod.EnsureGameFont();
            Transform parent = _frameView._canvas != null ? _frameView._canvas.transform : _frameView.transform;

            _panelGo = new GameObject("GoghPetChat_MissionInputCapsule");
            _panelGo.transform.SetParent(parent, false);
            _panelRect = _panelGo.AddComponent<RectTransform>();
            _panelRect.pivot = new Vector2(0.5f, 0.5f);
            _panelRect.anchorMin = new Vector2(0.5f, 0.5f);
            _panelRect.anchorMax = new Vector2(0.5f, 0.5f);
            _panelRect.sizeDelta = new Vector2(MinCapsuleWidth, CapsuleHeight);

            var bgImg = _panelGo.AddComponent<Image>();
            bgImg.sprite = _capsuleSprite;
            bgImg.type = Image.Type.Sliced;
            bgImg.pixelsPerUnitMultiplier = 64f / CapsuleHeight;
            bgImg.color = new Color(0.08f, 0.08f, 0.11f, 0.88f);
            bgImg.raycastTarget = true;

            var viewportGo = new GameObject("TextArea");
            viewportGo.transform.SetParent(_panelRect, false);
            var viewportRect = viewportGo.AddComponent<RectTransform>();
            viewportRect.anchorMin = Vector2.zero;
            viewportRect.anchorMax = Vector2.one;
            viewportRect.offsetMin = new Vector2(TextPadH, 3f);
            viewportRect.offsetMax = new Vector2(-TextPadH, -3f);
            viewportGo.AddComponent<RectMask2D>();

            // Left-aligned on purpose: TMP_InputField's single-line scrolling drifts sideways and hides the newest
            // characters with centered text. The capsule width follows the text instead, so short text still looks centered.
            var phGo = new GameObject("Placeholder");
            phGo.transform.SetParent(viewportRect, false);
            var phRect = phGo.AddComponent<RectTransform>();
            phRect.anchorMin = Vector2.zero;
            phRect.anchorMax = Vector2.one;
            phRect.offsetMin = Vector2.zero;
            phRect.offsetMax = Vector2.zero;
            _placeholderTmp = phGo.AddComponent<TextMeshProUGUI>();
            if (font != null) _placeholderTmp.font = font;
            _placeholderTmp.text = "輸入你的任務";
            _placeholderTmp.fontSize = InputFontSize;
            _placeholderTmp.color = new Color(0.76f, 0.77f, 0.80f, 0.65f);
            _placeholderTmp.alignment = TextAlignmentOptions.MidlineLeft;
            _placeholderTmp.enableWordWrapping = false;
            _placeholderTmp.raycastTarget = false;

            var textGo = new GameObject("Text");
            textGo.transform.SetParent(viewportRect, false);
            var textRect = textGo.AddComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;
            _textTmp = textGo.AddComponent<TextMeshProUGUI>();
            if (font != null) _textTmp.font = font;
            _textTmp.fontSize = InputFontSize;
            _textTmp.color = Color.white;
            _textTmp.alignment = TextAlignmentOptions.MidlineLeft;
            _textTmp.enableWordWrapping = false;
            _textTmp.richText = false;
            _textTmp.raycastTarget = false;

            _inputField = _panelGo.AddComponent<TMP_InputField>();
            _inputField.targetGraphic = bgImg;
            _inputField.textViewport = viewportRect;
            _inputField.textComponent = _textTmp;
            _inputField.placeholder = _placeholderTmp;
            _inputField.lineType = TMP_InputField.LineType.SingleLine;
            _inputField.contentType = TMP_InputField.ContentType.Standard;
            _inputField.characterLimit = 0;
            _inputField.richText = false;
            _inputField.caretWidth = 2;
            _inputField.caretColor = Color.white;
            _inputField.selectionColor = new Color(0.45f, 0.68f, 0.96f, 0.42f);
            _inputField.onSubmit.AddListener((UnityAction<string>)(_ => ConfirmAndClose()));

            GoghPetChatMod.RegisterSurroundingUI(_frameView, _panelRect);
            _panelGo.SetActive(false);
        }

        private void UpdatePanelWidth(bool force)
        {
            if (_panelRect == null || _textTmp == null)
                return;

            // Label text includes the IME composition string, so the capsule grows while composing too
            string shown = _textTmp.text ?? "";
            bool empty = shown.Replace("​", "").Length == 0;

            float contentW = 0f;
            try
            {
                contentW = empty
                    ? _placeholderTmp.GetPreferredValues(_placeholderTmp.text).x
                    : _textTmp.GetPreferredValues(shown).x;
            }
            catch { }

            float w = Mathf.Clamp(Mathf.Ceil(contentW) + TextPadH * 2f + CaretRoom, MinCapsuleWidth, CompanionHeadPlates.SelfMaxBubbleWidth);
            if (!force && Mathf.Abs(w - _panelRect.sizeDelta.x) < 0.5f)
                return;

            _panelRect.sizeDelta = new Vector2(w, CapsuleHeight);
            // Re-run the input field's scroll/caret layout against the new viewport width
            try { _inputField.ForceLabelUpdate(); } catch { }
        }

        // Sits exactly where the self head bubble goes (directly above the main avatar's head)
        private void PlacePanel()
        {
            if (_panelRect == null || _frameView == null || _frameView._canvas == null)
                return;

            float canvasScale = Mathf.Max(0.01f, _frameView._canvas.scaleFactor);
            float uiScale = Mathf.Clamp(_frameView._uiScale > 0.01f ? _frameView._uiScale : 1f, 0.5f, 2f);
            float eff = canvasScale * uiScale;
            _panelRect.localScale = new Vector3(uiScale, uiScale, 1f);

            float w = _panelRect.sizeDelta.x * eff;
            float h = CapsuleHeight * eff;
            float halfW = w * 0.5f;
            float margin = ScreenMargin * eff;

            Vector2 anchor;
            if (_frameView.TryGetHeadTopScreenPosition(new Il2CppSystem.Nullable<DesktopCompanionSubAvatarKey>(), out Vector2 headPos))
                anchor = new Vector2(headPos.x, headPos.y + CompanionHeadPlates.BaseHeadGap * eff);
            else if (_frameView.TryGetMainFrameScreenRects(out Rect frameRect, out _))
                anchor = new Vector2(frameRect.center.x, frameRect.yMax + CompanionHeadPlates.BaseHeadGap * eff);
            else
                anchor = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);

            float cx = Mathf.Clamp(anchor.x, margin + halfW, Mathf.Max(margin + halfW, Screen.width - margin - halfW));
            float bottom = Mathf.Clamp(anchor.y, margin, Mathf.Max(margin, Screen.height - margin - h));

            _panelRect.position = new Vector3(cx, bottom + h * 0.5f, 0f);
            _panelScreenRect = new Rect(cx - halfW, bottom, w, h);
            _hasPanelScreenRect = true;
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _isOpen = false;
            _hasPanelScreenRect = false;
            if (_panelGo != null) UnityEngine.Object.Destroy(_panelGo);
            if (_toolbarButtonGo != null) UnityEngine.Object.Destroy(_toolbarButtonGo);
            _panelGo = null;
            _panelRect = null;
            _toolbarButtonGo = null;
            _toolbarButtonRect = null;
            _toolbarIconImage = null;
            _inputField = null;
            _textTmp = null;
            _placeholderTmp = null;
        }
    }
}
