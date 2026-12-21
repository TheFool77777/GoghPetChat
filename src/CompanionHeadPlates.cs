using System;
using System.Collections.Generic;
using Il2CppProject.HomeScene.RoomScene.DesktopCompanionScene;
using Il2CppProject.HomeScene.RoomScene.DesktopCompanionScene.DesktopCompanionAvatarFrameObject;
using Il2CppTMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace GoghPetChat
{
    internal sealed class CompanionHeadPlates : IDisposable
    {
        private sealed class PlateSlot
        {
            public GameObject Root;
            public RectTransform RootRect;
            public RectTransform BubbleRect;
            public Image BorderImage;
            public Image BgImage;
            public TextMeshProUGUI MissionText;
            public TextMeshProUGUI NameText;
            public RectTransform FlameRect;
            public Image FlameImage;
            public string LastName;
            public string LastMission;
            public bool LastFocus;
            public bool LastIsSelf;
            public Sprite LastFlameSprite;
            public Vector2 SmoothedPos;
            public bool HasSmoothedPos;
            public Vector2 MeasuredLocalSize;
        }

        private struct LayoutItem
        {
            public string Id;
            public bool IsSelf;
            public bool IsDetached;
            public bool IsHovered;
            public PlateSlot Slot;
            public Vector2 AnchorScreen;
            public Vector2 PlacedScreen;
            public float WidthPx;
            public float HeightPx;
        }

        private const string SelfKey = "__self__";
        // Self bubble stands alone, so it can be wider before wrapping; roommate bubbles stay compact for the crowd rows
        internal const float SelfMaxBubbleWidth = 280f;
        private const float OtherMaxBubbleWidth = 186f;
        private const float MinBubbleWidth = 54f;
        private const float PadH = 14f;
        private const float PadV = 5f;
        private const float LineGap = 1f;
        private const float MissionFontSize = 13.5f;
        private const float NameFontSizeWithMission = 10.5f;
        private const float NameFontSizeAlone = 11.5f;
        private const float FlameSize = 13f;
        private const float FlameGap = 3f;
        internal const float BaseHeadGap = 10f;
        private const float ScreenMargin = 8f;

        // Matches vanilla dark translucent capsule nameplate
        private static readonly Color CapsuleBgColor = new Color(0.05f, 0.05f, 0.07f, 0.80f);
        private static readonly Color SelfBorderColor = new Color(0.00f, 0.00f, 0.00f, 0.00f);
        private static readonly Color OtherBorderColor = new Color(0.00f, 0.00f, 0.00f, 0.00f);
        private static readonly Color HoverBorderColor = new Color(1.00f, 0.86f, 0.45f, 0.85f);
        private static readonly Color MissionTextColor = new Color(1.00f, 1.00f, 1.00f, 0.98f);
        private static readonly Color NameTextSubColor = new Color(0.84f, 0.85f, 0.88f, 0.72f);
        private static readonly Color NameTextAloneColor = new Color(0.92f, 0.93f, 0.96f, 0.90f);

        private readonly DesktopCompanionAvatarFrameObjectView _frameView;
        private readonly GameObject _containerGo;
        private readonly RectTransform _containerRect;
        private readonly Dictionary<string, PlateSlot> _slots = new();
        private readonly HashSet<string> _activeIds = new();
        private readonly HashSet<ulong> _detachedIdSet = new();
        private readonly List<DesktopCompanionSubAvatarKey> _stripKeyBuffer = new();
        private readonly List<DesktopCompanionSubAvatarKey> _detachedKeyBuffer = new();
        private readonly List<LayoutItem> _independentItems = new();
        private readonly List<LayoutItem> _clusteredItems = new();
        private readonly List<LayoutItem> _allPlacedItems = new();
        private readonly List<Rect> _occupiedRects = new();
        private readonly List<List<int>> _rowsBuffer = new();

        private Sprite _capsuleSprite;
        private Sprite _fallbackFlameSprite;
        private bool _disposed;

        // Click target for editing the self bubble, on a canvas sorted BELOW the companion canvas: every game graphic
        // (avatar hit area, toolbar, drag handle, buttons) wins the raycast first, the bubble only gets clicks nobody else wants.
        private readonly GameObject _hitLayerGo;
        private readonly Canvas _hitLayerCanvas;
        private readonly GameObject _selfHitGo;
        private readonly RectTransform _selfHitRect;

        // Top edge (screen Y) of the self bubble or of the inline editor; NaN when neither is shown
        public float SelfTopScreenY { get; private set; } = float.NaN;

        public CompanionHeadPlates(DesktopCompanionAvatarFrameObjectView frameView)
        {
            _frameView = frameView;
            _capsuleSprite = CreateRoundedRectSprite(64, 64, 31);
            _fallbackFlameSprite = CreateFlameSprite(32, 32);

            Transform parent = frameView._canvas != null ? frameView._canvas.transform : frameView.transform;
            _containerGo = new GameObject("GoghPetChat_HeadPlates");
            _containerGo.transform.SetParent(parent, false);

            _containerRect = _containerGo.AddComponent<RectTransform>();
            _containerRect.anchorMin = Vector2.zero;
            _containerRect.anchorMax = Vector2.one;
            _containerRect.offsetMin = Vector2.zero;
            _containerRect.offsetMax = Vector2.zero;
            _containerRect.SetAsLastSibling();

            _hitLayerGo = new GameObject("GoghPetChat_SelfBubbleHitLayer");
            _hitLayerGo.transform.SetParent(parent, false);
            var layerRect = _hitLayerGo.AddComponent<RectTransform>();
            layerRect.anchorMin = Vector2.zero;
            layerRect.anchorMax = Vector2.one;
            layerRect.offsetMin = Vector2.zero;
            layerRect.offsetMax = Vector2.zero;
            _hitLayerCanvas = _hitLayerGo.AddComponent<Canvas>();
            _hitLayerGo.AddComponent<GraphicRaycaster>();

            _selfHitGo = new GameObject("SelfBubbleHit");
            _selfHitGo.transform.SetParent(layerRect, false);
            _selfHitRect = _selfHitGo.AddComponent<RectTransform>();
            _selfHitRect.pivot = new Vector2(0.5f, 0f);
            _selfHitRect.anchorMin = new Vector2(0.5f, 0.5f);
            _selfHitRect.anchorMax = new Vector2(0.5f, 0.5f);
            var hitImg = _selfHitGo.AddComponent<Image>();
            hitImg.color = new Color(1f, 1f, 1f, 0f);
            hitImg.raycastTarget = true;
            var hitBtn = _selfHitGo.AddComponent<Button>();
            hitBtn.transition = Selectable.Transition.None;
            hitBtn.targetGraphic = hitImg;
            hitBtn.onClick.AddListener((UnityAction)OnSelfBubbleClicked);
            _selfHitGo.SetActive(false);
        }

        private static void OnSelfBubbleClicked()
        {
            GoghPetChatMod.MissionEditor?.OpenEditor();
        }

        private void SyncHitLayerSorting(Canvas canvas)
        {
            Canvas basis = (canvas.isRootCanvas || canvas.overrideSorting) ? canvas : canvas.rootCanvas;
            if (basis == null || _hitLayerCanvas == null)
                return;
            if (!_hitLayerCanvas.overrideSorting)
                _hitLayerCanvas.overrideSorting = true;
            if (_hitLayerCanvas.sortingLayerID != basis.sortingLayerID)
                _hitLayerCanvas.sortingLayerID = basis.sortingLayerID;
            int want = basis.sortingOrder - 1;
            if (_hitLayerCanvas.sortingOrder != want)
                _hitLayerCanvas.sortingOrder = want;
        }

        public void Tick()
        {
            if (_disposed || _frameView == null || _containerGo == null)
                return;

            var canvas = _frameView._canvas;
            if (canvas == null)
                return;

            float canvasScale = Mathf.Max(0.01f, canvas.scaleFactor);
            float uiScale = Mathf.Clamp(_frameView._uiScale > 0.01f ? _frameView._uiScale : 1f, 0.5f, 2f);
            float eff = canvasScale * uiScale;

            // Keep head plates below edit popup panel
            if (GoghPetChatMod.MissionEditor?.PanelGo != null)
            {
                int panelIdx = GoghPetChatMod.MissionEditor.PanelGo.transform.GetSiblingIndex();
                if (_containerRect.GetSiblingIndex() > panelIdx)
                    _containerRect.SetSiblingIndex(Mathf.Max(0, panelIdx - 1));
            }

            // Game controls that sit near heads (six-dot strip drag handle, per-roommate hide button) must stay above our bubbles
            KeepGameControlsAbovePlates(canvas);

            SyncHitLayerSorting(canvas);

            // Detect hovered roommate
            bool hasHovered = false;
            bool hasPtr = false;
            Vector2 ptrPos = default;
            DesktopCompanionSubAvatarKey hoveredKey = default;
            try
            {
                var getPtr = _frameView._getPointerScreenPosition;
                if (getPtr != null)
                {
                    ptrPos = getPtr.Invoke();
                    hasPtr = true;
                    hasHovered = _frameView.TryGetHoveredSubAvatar(ptrPos, out hoveredKey);
                }
            }
            catch { }

            _activeIds.Clear();
            _independentItems.Clear();
            _clusteredItems.Clear();
            _allPlacedItems.Clear();
            SelfTopScreenY = float.NaN;

            // While the inline editor is open it replaces the self bubble (same spot above the head)
            var editor = GoghPetChatMod.MissionEditor;
            bool editingSelf = editor != null && editor.IsEditorOpen;
            bool hasEditorRect = false;
            Rect editorRect = default;
            if (editingSelf && editor.TryGetPanelScreenRect(out editorRect))
            {
                hasEditorRect = true;
                SelfTopScreenY = editorRect.yMax;
            }

            // 1. Self (independent bubble right above own head; MyMission only, no nickname)
            var nullKey = new Il2CppSystem.Nullable<DesktopCompanionSubAvatarKey>();
            if (!editingSelf && _frameView.TryGetHeadTopScreenPosition(nullKey, out Vector2 mainHeadPos))
            {
                GoghPetChatMod.GetLocalProfile(out _, out string selfMission, out bool selfFocus);
                if (!string.IsNullOrEmpty(selfMission))
                {
                    var slot = GetOrCreateSlot(SelfKey);
                    UpdateSlotContent(slot, "", selfMission, selfFocus, isSelf: true);
                    _activeIds.Add(SelfKey);
                    _independentItems.Add(new LayoutItem
                    {
                        Id = SelfKey,
                        IsSelf = true,
                        IsDetached = true,
                        IsHovered = false,
                        Slot = slot,
                        AnchorScreen = new Vector2(mainHeadPos.x, mainHeadPos.y + BaseHeadGap * eff),
                        WidthPx = slot.MeasuredLocalSize.x * eff,
                        HeightPx = slot.MeasuredLocalSize.y * eff
                    });
                }
            }

            // 2. Collect strip roommates vs detached roommates separately
            CollectSubAvatarKeys(_stripKeyBuffer, _detachedKeyBuffer);

            // 2a. Detached roommates -> independent bubble right above each detached head
            for (int i = 0; i < _detachedKeyBuffer.Count; i++)
            {
                var key = _detachedKeyBuffer[i];
                var nullableKey = new Il2CppSystem.Nullable<DesktopCompanionSubAvatarKey>(key);
                if (!_frameView.TryGetHeadTopScreenPosition(nullableKey, out Vector2 headPos))
                    continue;
                if (!GoghPetChatMod.TryGetRoommateProfile(key, out string name, out string mission, out bool isFocus))
                    continue;
                if (string.IsNullOrEmpty(name) && string.IsNullOrEmpty(mission))
                    continue;

                string id = $"{key.SourceIndex}:{key.SubAvatarId}";
                var slot = GetOrCreateSlot(id);
                UpdateSlotContent(slot, name, mission, isFocus, isSelf: false);
                _activeIds.Add(id);

                bool isHovered = hasHovered && hoveredKey.SourceIndex == key.SourceIndex && hoveredKey.SubAvatarId == key.SubAvatarId;
                _independentItems.Add(new LayoutItem
                {
                    Id = id,
                    IsSelf = false,
                    IsDetached = true,
                    IsHovered = isHovered,
                    Slot = slot,
                    AnchorScreen = new Vector2(headPos.x, headPos.y + BaseHeadGap * eff),
                    WidthPx = slot.MeasuredLocalSize.x * eff,
                    HeightPx = slot.MeasuredLocalSize.y * eff
                });
            }

            // 2b. Clustered strip roommates -> multi-column horizontal rows gently stacking upward
            for (int i = 0; i < _stripKeyBuffer.Count; i++)
            {
                var key = _stripKeyBuffer[i];
                var nullableKey = new Il2CppSystem.Nullable<DesktopCompanionSubAvatarKey>(key);
                if (!_frameView.TryGetHeadTopScreenPosition(nullableKey, out Vector2 headPos))
                    continue;
                if (!GoghPetChatMod.TryGetRoommateProfile(key, out string name, out string mission, out bool isFocus))
                    continue;
                if (string.IsNullOrEmpty(name) && string.IsNullOrEmpty(mission))
                    continue;

                string id = $"{key.SourceIndex}:{key.SubAvatarId}";
                var slot = GetOrCreateSlot(id);
                UpdateSlotContent(slot, name, mission, isFocus, isSelf: false);
                _activeIds.Add(id);

                bool isHovered = hasHovered && hoveredKey.SourceIndex == key.SourceIndex && hoveredKey.SubAvatarId == key.SubAvatarId;
                _clusteredItems.Add(new LayoutItem
                {
                    Id = id,
                    IsSelf = false,
                    IsDetached = false,
                    IsHovered = isHovered,
                    Slot = slot,
                    AnchorScreen = new Vector2(headPos.x, headPos.y + BaseHeadGap * eff),
                    WidthPx = slot.MeasuredLocalSize.x * eff,
                    HeightPx = slot.MeasuredLocalSize.y * eff
                });
            }

            // Hide inactive slots
            foreach (var kv in _slots)
            {
                bool active = _activeIds.Contains(kv.Key);
                if (kv.Value.Root != null && kv.Value.Root.activeSelf != active)
                {
                    kv.Value.Root.SetActive(active);
                    if (!active)
                        kv.Value.HasSmoothedPos = false;
                }
            }

            float padX = 7f * eff;
            float padY = 6f * eff;
            float screenW = Screen.width;
            float screenH = Screen.height;
            float margin = ScreenMargin * eff;

            // Step A: Place independent bubbles (self + detached roommates) directly over their heads
            _occupiedRects.Clear();
            if (hasEditorRect)
                _occupiedRects.Add(editorRect);
            _independentItems.Sort((a, b) =>
            {
                if (a.IsSelf != b.IsSelf) return a.IsSelf ? -1 : 1;
                return a.AnchorScreen.y.CompareTo(b.AnchorScreen.y);
            });

            for (int i = 0; i < _independentItems.Count; i++)
            {
                var item = _independentItems[i];
                float halfW = item.WidthPx * 0.5f;
                float x = Mathf.Clamp(item.AnchorScreen.x, margin + halfW, Mathf.Max(margin + halfW, screenW - margin - halfW));
                float y = Mathf.Clamp(item.AnchorScreen.y, margin, Mathf.Max(margin, screenH - margin - item.HeightPx));

                // Only nudge upward if two detached roommates were placed right on top of each other
                for (int iter = 0; iter < 8; iter++)
                {
                    float blockerTop = FindHighestOverlapTop(x, y, item.WidthPx, item.HeightPx, padX, padY);
                    if (blockerTop < 0f) break;
                    y = Mathf.Min(screenH - margin - item.HeightPx, blockerTop + padY);
                }

                item.PlacedScreen = new Vector2(x, y);
                _occupiedRects.Add(new Rect(x - halfW, y, item.WidthPx, item.HeightPx));
                _allPlacedItems.Add(item);
            }

            // Step B: Place clustered strip roommates in horizontal rows that grow gently upward
            if (_clusteredItems.Count > 0)
            {
                PlaceClusteredStripItems(eff, padX, padY, screenW, screenH, margin);
            }

            // Step C: Apply smoothed positions, scale and hover highlight borders
            float smoothT = 1f - Mathf.Exp(-24f * Mathf.Max(0.001f, Time.unscaledDeltaTime));
            PlateSlot hoveredSlot = null;
            bool selfHitPlaced = false;

            for (int i = 0; i < _allPlacedItems.Count; i++)
            {
                var item = _allPlacedItems[i];
                var slot = item.Slot;

                if (!slot.HasSmoothedPos || Vector2.Distance(slot.SmoothedPos, item.PlacedScreen) > 180f)
                {
                    slot.SmoothedPos = item.PlacedScreen;
                    slot.HasSmoothedPos = true;
                }
                else
                {
                    slot.SmoothedPos = Vector2.Lerp(slot.SmoothedPos, item.PlacedScreen, smoothT);
                }

                slot.RootRect.localScale = new Vector3(uiScale, uiScale, 1f);
                slot.RootRect.position = new Vector3(slot.SmoothedPos.x, slot.SmoothedPos.y, 0f);

                bool highlighted = item.IsHovered;
                if (item.IsSelf)
                {
                    var selfRect = new Rect(slot.SmoothedPos.x - item.WidthPx * 0.5f, slot.SmoothedPos.y, item.WidthPx, item.HeightPx);
                    SelfTopScreenY = selfRect.yMax;
                    // Subtle hint that the bubble is clickable
                    highlighted = hasPtr && selfRect.Contains(ptrPos);

                    _selfHitRect.localScale = slot.RootRect.localScale;
                    _selfHitRect.sizeDelta = slot.MeasuredLocalSize;
                    _selfHitRect.position = slot.RootRect.position;
                    selfHitPlaced = true;
                }

                slot.BorderImage.color = highlighted
                    ? HoverBorderColor
                    : (item.IsSelf ? SelfBorderColor : OtherBorderColor);

                if (item.IsHovered)
                    hoveredSlot = slot;
            }

            if (_selfHitGo.activeSelf != selfHitPlaced)
                _selfHitGo.SetActive(selfHitPlaced);

            if (hoveredSlot != null)
                hoveredSlot.RootRect.SetAsLastSibling();
        }

        private void KeepGameControlsAbovePlates(Canvas canvas)
        {
            Canvas basis = (canvas.isRootCanvas || canvas.overrideSorting) ? canvas : canvas.rootCanvas;
            if (basis == null)
                return;

            try
            {
                var handle = _frameView._subAvatarHandle;
                if (handle != null)
                    RaiseAboveCanvas(handle.gameObject, basis);
            }
            catch { }

            try
            {
                var hideButton = _frameView._hideSubAvatarButton;
                if (hideButton != null)
                    RaiseAboveCanvas(hideButton.gameObject, basis);
            }
            catch { }
        }

        // Nested override-sorting canvas renders after everything in the companion canvas; its own raycaster keeps the
        // control clickable/draggable (graphics inside a nested canvas are only seen by that canvas's raycaster).
        private static void RaiseAboveCanvas(GameObject go, Canvas basis)
        {
            // overrideSorting set on an inactive canvas does not reliably stick, so (re)apply once it is shown
            if (go == null || !go.activeInHierarchy)
                return;

            var nested = go.GetComponent<Canvas>();
            if (nested == null)
                nested = go.AddComponent<Canvas>();

            int wantOrder = basis.sortingOrder + 1;
            if (!nested.overrideSorting)
                nested.overrideSorting = true;
            if (nested.sortingLayerID != basis.sortingLayerID)
                nested.sortingLayerID = basis.sortingLayerID;
            if (nested.sortingOrder != wantOrder)
                nested.sortingOrder = wantOrder;

            if (go.GetComponent<GraphicRaycaster>() == null)
                go.AddComponent<GraphicRaycaster>();
        }

        private void PlaceClusteredStripItems(float eff, float padX, float padY, float screenW, float screenH, float margin)
        {
            int count = _clusteredItems.Count;

            // Sort left-to-right by actual avatar X position so bubble horizontal order matches the crowd
            _clusteredItems.Sort((a, b) =>
            {
                int cx = a.AnchorScreen.x.CompareTo(b.AnchorScreen.x);
                if (cx != 0) return cx;
                return a.AnchorScreen.y.CompareTo(b.AnchorScreen.y);
            });

            // Compute crowd bounds
            float minAnchorX = float.MaxValue;
            float maxAnchorX = float.MinValue;
            float maxAnchorY = float.MinValue;
            float totalWidth = 0f;

            for (int i = 0; i < count; i++)
            {
                var it = _clusteredItems[i];
                if (it.AnchorScreen.x < minAnchorX) minAnchorX = it.AnchorScreen.x;
                if (it.AnchorScreen.x > maxAnchorX) maxAnchorX = it.AnchorScreen.x;
                if (it.AnchorScreen.y > maxAnchorY) maxAnchorY = it.AnchorScreen.y;
                totalWidth += it.WidthPx + (i > 0 ? padX : 0f);
            }

            // If only 1 roommate in strip, place directly over their head (still avoiding self/detached)
            if (count == 1)
            {
                var item = _clusteredItems[0];
                float halfW = item.WidthPx * 0.5f;
                float x = Mathf.Clamp(item.AnchorScreen.x, margin + halfW, Mathf.Max(margin + halfW, screenW - margin - halfW));
                float y = Mathf.Clamp(item.AnchorScreen.y, margin, Mathf.Max(margin, screenH - margin - item.HeightPx));
                for (int iter = 0; iter < 8; iter++)
                {
                    float blockerTop = FindHighestOverlapTop(x, y, item.WidthPx, item.HeightPx, padX, padY);
                    if (blockerTop < 0f) break;
                    y = Mathf.Min(screenH - margin - item.HeightPx, blockerTop + padY);
                }
                item.PlacedScreen = new Vector2(x, y);
                _occupiedRects.Add(new Rect(x - halfW, y, item.WidthPx, item.HeightPx));
                _allPlacedItems.Add(item);
                return;
            }

            float stripSpan = Mathf.Max(140f * eff, maxAnchorX - minAnchorX);
            float groupCenterX = (minAnchorX + maxAnchorX) * 0.5f;

            // Choose a balanced horizontal row width (~3-4 bubbles per row) instead of stacking into a single vertical tower
            float hardMaxRowW = Mathf.Clamp(Mathf.Max(stripSpan * 1.9f, 440f * eff), 300f * eff, Mathf.Max(300f * eff, screenW - margin * 2f));
            int estRows = Mathf.Max(1, Mathf.CeilToInt(totalWidth / hardMaxRowW));
            float targetRowW = estRows > 1 ? Mathf.Min(hardMaxRowW, (totalWidth / estRows) * 1.12f) : hardMaxRowW;

            // Partition sorted items into balanced horizontal rows
            _rowsBuffer.Clear();
            var curRow = new List<int>();
            float curW = 0f;
            for (int i = 0; i < count; i++)
            {
                float w = _clusteredItems[i].WidthPx;
                float nextW = curRow.Count == 0 ? w : (curW + padX + w);
                if (curRow.Count > 0 && nextW > targetRowW)
                {
                    _rowsBuffer.Add(curRow);
                    curRow = new List<int> { i };
                    curW = w;
                }
                else
                {
                    curRow.Add(i);
                    curW = nextW;
                }
            }
            if (curRow.Count > 0)
                _rowsBuffer.Add(curRow);

            // Lay out rows from bottom (closest to heads) gently upward
            float rowY = Mathf.Clamp(maxAnchorY, margin, Mathf.Max(margin, screenH - margin - 40f * eff));
            float rowGapY = padY + 2f * eff;

            for (int r = 0; r < _rowsBuffer.Count; r++)
            {
                var row = _rowsBuffer[r];
                float rowWidth = 0f;
                float rowMaxH = 0f;
                for (int k = 0; k < row.Count; k++)
                {
                    var it = _clusteredItems[row[k]];
                    rowWidth += it.WidthPx + (k > 0 ? padX : 0f);
                    if (it.HeightPx > rowMaxH) rowMaxH = it.HeightPx;
                }

                // Ideal left edge centered over crowd, clamped inside screen
                float leftX = groupCenterX - rowWidth * 0.5f;
                leftX = Mathf.Clamp(leftX, margin, Mathf.Max(margin, screenW - margin - rowWidth));

                // If the row collides horizontally with an independent bubble (e.g. Self on the left), try shifting the row sideways first
                if (RowOverlapsOccupied(leftX, rowY, rowWidth, rowMaxH, padX, padY))
                {
                    float shiftedRight = TryShiftRowHorizontally(leftX, rowY, rowWidth, rowMaxH, padX, padY, margin, screenW);
                    if (!float.IsNaN(shiftedRight))
                    {
                        leftX = shiftedRight;
                    }
                    else
                    {
                        // Otherwise lift rowY just above the blocking independent bubble
                        float blockerTop = FindHighestOverlapTop(leftX + rowWidth * 0.5f, rowY, rowWidth, rowMaxH, padX, padY);
                        if (blockerTop >= 0f)
                            rowY = Mathf.Min(screenH - margin - rowMaxH, blockerTop + padY);
                    }
                }

                // If rows would exceed the top of the monitor, clamp cleanly
                if (rowY + rowMaxH > screenH - margin)
                    rowY = Mathf.Max(margin, screenH - margin - rowMaxH);

                float cursorX = leftX;
                for (int k = 0; k < row.Count; k++)
                {
                    int idx = row[k];
                    var it = _clusteredItems[idx];
                    float cx = cursorX + it.WidthPx * 0.5f;
                    it.PlacedScreen = new Vector2(cx, rowY);
                    _clusteredItems[idx] = it;
                    _occupiedRects.Add(new Rect(cursorX, rowY, it.WidthPx, it.HeightPx));
                    _allPlacedItems.Add(it);
                    cursorX += it.WidthPx + padX;
                }

                rowY += rowMaxH + rowGapY;
            }
        }

        private bool RowOverlapsOccupied(float leftX, float y, float width, float height, float padX, float padY)
        {
            return FindHighestOverlapTop(leftX + width * 0.5f, y, width, height, padX, padY) >= 0f;
        }

        private float TryShiftRowHorizontally(float leftX, float y, float width, float height, float padX, float padY, float margin, float screenW)
        {
            float maxLeft = Mathf.Max(margin, screenW - margin - width);
            for (int i = 0; i < _occupiedRects.Count; i++)
            {
                Rect r = _occupiedRects[i];
                if (!RectsOverlap(leftX - padX * 0.5f, y - padY * 0.5f, width + padX, height + padY, r))
                    continue;

                // Try shifting right past the blocker
                float rightCandidate = r.xMax + padX;
                if (rightCandidate <= maxLeft && !RowOverlapsOccupied(rightCandidate, y, width, height, padX, padY))
                    return rightCandidate;

                // Try shifting left past the blocker
                float leftCandidate = r.xMin - padX - width;
                if (leftCandidate >= margin && !RowOverlapsOccupied(leftCandidate, y, width, height, padX, padY))
                    return leftCandidate;
            }
            return float.NaN;
        }

        private float FindHighestOverlapTop(float centerX, float y, float w, float h, float padX, float padY)
        {
            float minX = centerX - w * 0.5f - padX * 0.5f;
            float minY = y - padY * 0.5f;
            float pw = w + padX;
            float ph = h + padY;
            float highest = -1f;
            for (int i = 0; i < _occupiedRects.Count; i++)
            {
                Rect r = _occupiedRects[i];
                if (RectsOverlap(minX, minY, pw, ph, r) && r.yMax > highest)
                    highest = r.yMax;
            }
            return highest;
        }

        private static bool RectsOverlap(float minX, float minY, float w, float h, Rect b)
        {
            return minX < b.xMax && (minX + w) > b.xMin && minY < b.yMax && (minY + h) > b.yMin;
        }

        private void CollectSubAvatarKeys(
            List<DesktopCompanionSubAvatarKey> stripOut,
            List<DesktopCompanionSubAvatarKey> detachedOut)
        {
            stripOut.Clear();
            detachedOut.Clear();
            _detachedIdSet.Clear();

            try
            {
                var tex = _frameView._subAvatarTextures;

                // 1. Detached roommates first
                if (tex.Detached != null)
                {
                    var detList = tex.Detached.TryCast<Il2CppSystem.Collections.Generic.List<DesktopCompanionSubAvatarTextures.DetachedTexture>>();
                    if (detList != null)
                    {
                        for (int i = 0; i < detList.Count; i++)
                        {
                            var k = detList[i].Key;
                            if (_detachedIdSet.Add(k.SubAvatarId))
                                detachedOut.Add(k);
                        }
                    }
                    else
                    {
                        var detArr = tex.Detached.TryCast<Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<DesktopCompanionSubAvatarTextures.DetachedTexture>>();
                        if (detArr != null)
                        {
                            for (int i = 0; i < detArr.Length; i++)
                            {
                                var k = detArr[i].Key;
                                if (_detachedIdSet.Add(k.SubAvatarId))
                                    detachedOut.Add(k);
                            }
                        }
                    }
                }

                // 2. Clustered strip roommates (exclude any that are detached)
                if (tex.Keys != null)
                {
                    var keyList = tex.Keys.TryCast<Il2CppSystem.Collections.Generic.List<DesktopCompanionSubAvatarKey>>();
                    if (keyList != null)
                    {
                        for (int i = 0; i < keyList.Count; i++)
                        {
                            var k = keyList[i];
                            if (!_detachedIdSet.Contains(k.SubAvatarId))
                                stripOut.Add(k);
                        }
                    }
                    else
                    {
                        var keyArr = tex.Keys.TryCast<Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<DesktopCompanionSubAvatarKey>>();
                        if (keyArr != null)
                        {
                            for (int i = 0; i < keyArr.Length; i++)
                            {
                                var k = keyArr[i];
                                if (!_detachedIdSet.Contains(k.SubAvatarId))
                                    stripOut.Add(k);
                            }
                        }
                    }
                }
            }
            catch { }
        }

        private PlateSlot GetOrCreateSlot(string id)
        {
            if (_slots.TryGetValue(id, out var existing) && existing.Root != null)
                return existing;

            var slot = new PlateSlot();
            var font = GoghPetChatMod.EnsureGameFont();

            slot.Root = new GameObject($"PetChatPlate_{id}");
            slot.Root.transform.SetParent(_containerRect, false);
            slot.RootRect = slot.Root.AddComponent<RectTransform>();
            slot.RootRect.pivot = new Vector2(0.5f, 0f);
            slot.RootRect.anchorMin = new Vector2(0.5f, 0.5f);
            slot.RootRect.anchorMax = new Vector2(0.5f, 0.5f);
            slot.RootRect.sizeDelta = new Vector2(80f, 30f);

            // Outer hover/self border capsule
            var borderGo = new GameObject("Border");
            borderGo.transform.SetParent(slot.RootRect, false);
            slot.BubbleRect = borderGo.AddComponent<RectTransform>();
            slot.BubbleRect.pivot = new Vector2(0.5f, 0f);
            slot.BubbleRect.anchorMin = new Vector2(0.5f, 0f);
            slot.BubbleRect.anchorMax = new Vector2(0.5f, 0f);
            slot.BubbleRect.anchoredPosition = Vector2.zero;
            slot.BorderImage = borderGo.AddComponent<Image>();
            slot.BorderImage.sprite = _capsuleSprite;
            slot.BorderImage.type = Image.Type.Sliced;
            slot.BorderImage.color = OtherBorderColor;
            slot.BorderImage.raycastTarget = false;

            // Inner dark translucent capsule fill
            var bgGo = new GameObject("Bg");
            bgGo.transform.SetParent(slot.BubbleRect, false);
            var bgRect = bgGo.AddComponent<RectTransform>();
            bgRect.anchorMin = Vector2.zero;
            bgRect.anchorMax = Vector2.one;
            bgRect.offsetMin = new Vector2(1.2f, 1.2f);
            bgRect.offsetMax = new Vector2(-1.2f, -1.2f);
            slot.BgImage = bgGo.AddComponent<Image>();
            slot.BgImage.sprite = _capsuleSprite;
            slot.BgImage.type = Image.Type.Sliced;
            slot.BgImage.color = CapsuleBgColor;
            slot.BgImage.raycastTarget = false;

            // Focus flame icon (game native sprite or procedural flame)
            var flameGo = new GameObject("FocusFlame");
            flameGo.transform.SetParent(slot.BubbleRect, false);
            slot.FlameRect = flameGo.AddComponent<RectTransform>();
            slot.FlameRect.anchorMin = new Vector2(0f, 0.5f);
            slot.FlameRect.anchorMax = new Vector2(0f, 0.5f);
            slot.FlameRect.pivot = new Vector2(0f, 0.5f);
            slot.FlameRect.sizeDelta = new Vector2(FlameSize, FlameSize);
            slot.FlameImage = flameGo.AddComponent<Image>();
            slot.FlameImage.preserveAspect = true;
            slot.FlameImage.raycastTarget = false;
            flameGo.SetActive(false);

            // Top row: MyMission text (bright, larger — matches game nameplate)
            var missionGo = new GameObject("Mission");
            missionGo.transform.SetParent(slot.BubbleRect, false);
            var missionRect = missionGo.AddComponent<RectTransform>();
            missionRect.anchorMin = new Vector2(0f, 1f);
            missionRect.anchorMax = new Vector2(1f, 1f);
            missionRect.pivot = new Vector2(0.5f, 1f);
            slot.MissionText = missionGo.AddComponent<TextMeshProUGUI>();
            if (font != null) slot.MissionText.font = font;
            slot.MissionText.fontSize = MissionFontSize;
            slot.MissionText.fontStyle = FontStyles.Normal;
            slot.MissionText.alignment = TextAlignmentOptions.Center;
            slot.MissionText.enableWordWrapping = true;
            slot.MissionText.overflowMode = TextOverflowModes.Ellipsis;
            slot.MissionText.richText = false;
            slot.MissionText.raycastTarget = false;
            slot.MissionText.color = MissionTextColor;

            // Bottom row: Nickname text (smaller, softer gray — matches game nameplate)
            var nameGo = new GameObject("Name");
            nameGo.transform.SetParent(slot.BubbleRect, false);
            var nameRect = nameGo.AddComponent<RectTransform>();
            nameRect.anchorMin = new Vector2(0f, 1f);
            nameRect.anchorMax = new Vector2(1f, 1f);
            nameRect.pivot = new Vector2(0.5f, 1f);
            slot.NameText = nameGo.AddComponent<TextMeshProUGUI>();
            if (font != null) slot.NameText.font = font;
            slot.NameText.fontSize = NameFontSizeWithMission;
            slot.NameText.fontStyle = FontStyles.Normal;
            slot.NameText.alignment = TextAlignmentOptions.Center;
            slot.NameText.enableWordWrapping = false;
            slot.NameText.overflowMode = TextOverflowModes.Ellipsis;
            slot.NameText.richText = false;
            slot.NameText.raycastTarget = false;
            slot.NameText.color = NameTextSubColor;

            _slots[id] = slot;
            return slot;
        }

        private void UpdateSlotContent(PlateSlot slot, string name, string mission, bool isFocus, bool isSelf)
        {
            name ??= "";
            mission ??= "";

            if (slot.NameText.font == null)
            {
                var font = GoghPetChatMod.EnsureGameFont();
                if (font != null)
                {
                    slot.NameText.font = font;
                    slot.MissionText.font = font;
                }
            }

            Sprite targetFlame = GoghPetChatMod.CachedFocusFlameSprite != null
                ? GoghPetChatMod.CachedFocusFlameSprite
                : _fallbackFlameSprite;

            if (slot.LastName == name && slot.LastMission == mission && slot.LastFocus == isFocus &&
                slot.LastIsSelf == isSelf && slot.LastFlameSprite == targetFlame && slot.MeasuredLocalSize.x > 0f)
                return;

            slot.LastName = name;
            slot.LastMission = mission;
            slot.LastFocus = isFocus;
            slot.LastIsSelf = isSelf;
            slot.LastFlameSprite = targetFlame;

            bool hasMission = !string.IsNullOrEmpty(mission);
            bool hasName = !string.IsNullOrEmpty(name);

            slot.MissionText.gameObject.SetActive(hasMission);
            slot.NameText.gameObject.SetActive(hasName);
            slot.FlameRect.gameObject.SetActive(isFocus);

            if (isFocus)
            {
                slot.FlameImage.sprite = targetFlame;
                slot.FlameImage.color = GoghPetChatMod.CachedFocusFlameSprite != null
                    ? GoghPetChatMod.CachedFocusFlameColor
                    : Color.white;
            }

            slot.NameText.fontSize = hasMission ? NameFontSizeWithMission : NameFontSizeAlone;
            slot.NameText.color = hasMission ? NameTextSubColor : NameTextAloneColor;

            float flameExtra = isFocus ? (FlameSize + FlameGap) : 0f;
            float maxBubbleW = isSelf ? SelfMaxBubbleWidth : OtherMaxBubbleWidth;
            float maxTextW = maxBubbleW - PadH * 2f - flameExtra;
            float missionW = 0f, missionH = 0f;
            float nameW = 0f, nameH = 0f;

            if (hasMission)
            {
                slot.MissionText.text = mission;
                Vector2 pref = slot.MissionText.GetPreferredValues(mission, maxTextW, 76f);
                missionW = Mathf.Min(pref.x, maxTextW);
                missionH = Mathf.Min(64f, Mathf.Max(16f, Mathf.Ceil(pref.y)));
            }

            if (hasName)
            {
                slot.NameText.text = name;
                Vector2 pref = slot.NameText.GetPreferredValues(name, maxTextW, 22f);
                nameW = Mathf.Min(pref.x, maxTextW);
                nameH = Mathf.Max(13f, Mathf.Ceil(pref.y));
            }

            float contentW = Mathf.Max(missionW, nameW);
            float bubbleW = Mathf.Clamp(Mathf.Ceil(contentW + flameExtra) + PadH * 2f, MinBubbleWidth, maxBubbleW);
            float textStackH = (hasMission ? missionH : 0f) + (hasName ? nameH : 0f) + (hasMission && hasName ? LineGap : 0f);
            float bubbleH = Mathf.Max(24f, PadV * 2f + Mathf.Max(textStackH, isFocus ? FlameSize : 0f));

            slot.BubbleRect.sizeDelta = new Vector2(bubbleW, bubbleH);
            slot.RootRect.sizeDelta = new Vector2(bubbleW, bubbleH);
            slot.MeasuredLocalSize = new Vector2(bubbleW, bubbleH);

            // True stadium/capsule corner radius matching bubble height
            float ppuMul = 64f / Mathf.Max(18f, bubbleH);
            slot.BorderImage.pixelsPerUnitMultiplier = ppuMul;
            slot.BgImage.pixelsPerUnitMultiplier = 64f / Mathf.Max(16f, bubbleH - 2.4f);

            float textLeft = PadH + flameExtra;
            float textRight = PadH;

            if (isFocus)
            {
                slot.FlameRect.anchoredPosition = new Vector2(PadH - 2f, 0f);
            }

            // Vertically center the 1-row or 2-row text stack inside the capsule (Mission on TOP, Name on BOTTOM)
            float topOffset = -(bubbleH - textStackH) * 0.5f;
            float cursorY = topOffset;

            if (hasMission)
            {
                var mr = slot.MissionText.rectTransform;
                mr.offsetMin = new Vector2(textLeft, cursorY - missionH);
                mr.offsetMax = new Vector2(-textRight, cursorY);
                cursorY -= missionH + (hasName ? LineGap : 0f);
            }

            if (hasName)
            {
                var nr = slot.NameText.rectTransform;
                nr.offsetMin = new Vector2(textLeft, cursorY - nameH);
                nr.offsetMax = new Vector2(-textRight, cursorY);
            }
        }

        internal static Sprite CreateRoundedRectSprite(int w, int h, int radius)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            var pixels = new Color32[w * h];
            float r = radius;

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = 0f;
                    if (x < r) dx = r - x - 0.5f;
                    else if (x >= w - r) dx = x - (w - r) + 0.5f;

                    float dy = 0f;
                    if (y < r) dy = r - y - 0.5f;
                    else if (y >= h - r) dy = y - (h - r) + 0.5f;

                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(r - dist + 0.5f);
                    pixels[y * w + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
        }

        private static Sprite CreateFlameSprite(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            var pixels = new Color32[w * h];

            for (int y = 0; y < h; y++)
            {
                float ny = (y + 0.5f) / h; // 0 bottom .. 1 top
                for (int x = 0; x < w; x++)
                {
                    float nx = ((x + 0.5f) / w) * 2f - 1f; // -1 .. 1

                    // Teardrop / flame outer silhouette with slight top sway
                    float sway = Mathf.Sin(ny * Mathf.PI) * 0.12f * (ny - 0.3f);
                    float lx = nx - sway;
                    float widthAtY = ny < 0.35f
                        ? Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow((0.35f - ny) / 0.35f, 2f))) * 0.68f
                        : Mathf.Pow(Mathf.Max(0f, (1f - ny) / 0.65f), 0.72f) * 0.68f;

                    // Subtle side tongue notch on upper-left
                    float outerDist = Mathf.Abs(lx) - widthAtY;
                    float outerAlpha = (ny >= 0.04f && ny <= 0.96f) ? Mathf.Clamp01((-outerDist) * w * 0.45f) : 0f;
                    if (outerAlpha <= 0.01f)
                    {
                        pixels[y * w + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    // Inner hot yellow core
                    float innerW = widthAtY * 0.52f;
                    float innerT = Mathf.Clamp01(1f - Mathf.Sqrt(Mathf.Pow(lx / Mathf.Max(0.05f, innerW), 2f) + Mathf.Pow((ny - 0.30f) / 0.34f, 2f)));

                    Color outerCol = Color.Lerp(new Color(1.0f, 0.36f, 0.12f, 1f), new Color(1.0f, 0.68f, 0.16f, 1f), ny);
                    Color coreCol = new Color(1.0f, 0.95f, 0.55f, 1f);
                    Color c = Color.Lerp(outerCol, coreCol, innerT * 0.85f);

                    pixels[y * w + x] = new Color32(
                        (byte)Mathf.RoundToInt(c.r * 255f),
                        (byte)Mathf.RoundToInt(c.g * 255f),
                        (byte)Mathf.RoundToInt(c.b * 255f),
                        (byte)Mathf.RoundToInt(outerAlpha * 255f));
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _slots.Clear();
            if (_containerGo != null)
                UnityEngine.Object.Destroy(_containerGo);
            if (_hitLayerGo != null)
                UnityEngine.Object.Destroy(_hitLayerGo);
        }
    }
}
