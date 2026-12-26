using Il2CppProject.HomeScene.RoomScene.DesktopCompanionScene.DesktopCompanionAvatarFrameObject;
using UnityEngine;

namespace GoghPetChat
{
    // The game measures the taskbar height for the roommate row only once, while its window is still the small normal one.
    // That value is relative to the window bottom, so it goes negative and, once the window grows to the whole monitor,
    // the row and its six-dot handle stay below the screen for the rest of the session.
    internal sealed class CompanionStripRescue
    {
        private const float HandleMargin = 4f;

        private readonly DesktopCompanionAvatarFrameObjectView _frameView;
        private RectInt _measuredWindow;
        private bool _hasMeasuredWindow;
        private bool _loggedRescue;

        public CompanionStripRescue(DesktopCompanionAvatarFrameObjectView frameView)
        {
            _frameView = frameView;
        }

        public void Tick()
        {
            if (_frameView == null || !_frameView._isPlaced)
                return;

            RemeasureHomeWhenWindowChanges();
            KeepHandleReachable();
        }

        // Clearing the flag makes the game redo its own measurement on its next Update. Only done when the window itself
        // moved or resized, so an auto-hiding taskbar still does not make the row jump up and down.
        private void RemeasureHomeWhenWindowChanges()
        {
            if (!CompanionMenuPlacement.TryGetClientScreenRect(out RectInt window))
                return;
            if (_hasMeasuredWindow && window.Equals(_measuredWindow))
                return;

            _measuredWindow = window;
            _hasMeasuredWindow = true;
            CompanionMenuPlacement.InvalidateVisibleRect();
            _frameView._isStripHomeEdgesFixed = false;
            GoghPetChatMod.Log.Msg($"Roommate row: window is now {window.width}x{window.height} at ({window.x},{window.y}), re-measuring the taskbar.");
        }

        // Safety net for every other way the row can sink (e.g. dragged too low): the handle must stay above the taskbar
        private void KeepHandleReachable()
        {
            var area = _frameView._subAvatarArea;
            var handle = _frameView._subAvatarHandle;
            if (area == null || handle == null || _frameView._isMovingSubAvatarArea || area.sizeDelta.x <= 0f)
                return;

            Rect handleRect = CompanionMenuPlacement.GetWorldRect(handle.rectTransform);
            if (handleRect.height <= 0.5f)
                return;

            float dy = CompanionMenuPlacement.GetVisibleRect().yMin + HandleMargin - handleRect.yMin;
            if (dy < 0.5f)
                return;

            Vector3 pos = area.position;
            pos.y += dy;
            area.position = pos;

            if (!_loggedRescue)
            {
                _loggedRescue = true;
                GoghPetChatMod.Log.Msg($"Roommate row: handle was below the visible screen, raised by {dy:F0}px.");
            }
        }
    }
}
