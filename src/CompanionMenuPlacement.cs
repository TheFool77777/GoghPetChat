using System;
using System.Runtime.InteropServices;
using System.Text;
using Il2CppProject.HomeScene.RoomScene.DesktopCompanionScene;
using Il2CppProject.HomeScene.RoomScene.DesktopCompanionScene.DesktopCompanionAvatarFrameObject;
using UnityEngine;

namespace GoghPetChat
{
    // Vanilla always puts the hover toolbar under the avatar, so when the avatar stands on the screen bottom / taskbar the
    // toolbar ends up off-screen or behind the taskbar. Flip it above the head (above our self bubble too) when it doesn't fit.
    internal sealed class CompanionMenuPlacement : IDisposable
    {
        private const float GapAbove = 8f;
        private const float BottomMargin = 6f;
        private const float UnflipHysteresis = 14f;
        private const float BottomQueryInterval = 0.5f;

        private readonly DesktopCompanionAvatarFrameObjectView _frameView;
        private RectTransform _menu;
        private Vector2 _homeAnchored;
        private Vector2 _lastApplied;
        private bool _flipped;
        private bool _adjusted;
        private bool _registered;
        private bool _disposed;
        private static float _nextVisibleQueryTime;
        private static Rect _visibleRect;

        public bool IsFlipped => _flipped;

        public CompanionMenuPlacement(DesktopCompanionAvatarFrameObjectView frameView)
        {
            _frameView = frameView;
        }

        public void Tick(float selfTopScreenY)
        {
            if (_disposed || _frameView == null)
                return;

            var canvas = _frameView._canvas;
            if (canvas == null)
                return;

            var menu = ResolveMenu();
            if (menu == null)
                return;

            if (_menu == null || _menu.Pointer != menu.Pointer)
            {
                _menu = menu;
                _flipped = false;
                _adjusted = false;
                _registered = false;
            }

            if (!_registered)
            {
                // Keep the companion's hover area covering the toolbar wherever we move it
                GoghPetChatMod.RegisterSurroundingUI(_frameView, menu);
                _registered = true;
            }

            // Track the game's own placement: if it moved the toolbar since our last write, that is the new home
            Vector2 cur = menu.anchoredPosition;
            if (!_adjusted || (cur - _lastApplied).sqrMagnitude > 0.01f)
                _homeAnchored = cur;

            // Overlay canvas: world space == screen pixels, the same space our bubbles and head positions use
            Rect curRect = GetWorldRect(menu);
            if (curRect.height <= 0.5f || curRect.width <= 0.5f)
                return;

            Transform parent = menu.parent;
            Vector2 homeLocalDelta = _homeAnchored - cur;
            Vector3 homeWorldDelta = parent != null
                ? parent.TransformVector(new Vector3(homeLocalDelta.x, homeLocalDelta.y, 0f))
                : new Vector3(homeLocalDelta.x, homeLocalDelta.y, 0f);
            Rect homeRect = new Rect(curRect.x + homeWorldDelta.x, curRect.y + homeWorldDelta.y, curRect.width, curRect.height);

            float canvasScale = Mathf.Max(0.01f, canvas.scaleFactor);
            float uiScale = Mathf.Clamp(_frameView._uiScale > 0.01f ? _frameView._uiScale : 1f, 0.5f, 2f);
            float eff = canvasScale * uiScale;
            float margin = BottomMargin * eff;
            Rect vis = GetVisibleRect();

            // Vertical: flip above the head when the toolbar would sink below the screen bottom / taskbar
            float dy = 0f;
            float limit = vis.yMin + margin;
            bool wantFlip = _flipped
                ? homeRect.yMin < limit + UnflipHysteresis * eff
                : homeRect.yMin < limit;
            bool flippedNow = false;
            if (wantFlip && TryGetAboveBase(selfTopScreenY, out float baseY))
            {
                float targetYMin = baseY + GapAbove * eff;
                targetYMin = Mathf.Min(targetYMin, vis.yMax - margin - homeRect.height);
                if (targetYMin > homeRect.yMin)
                {
                    dy = targetYMin - homeRect.yMin;
                    flippedNow = true;
                }
            }

            // Horizontal: when the avatar sits at (or peeks over) the left/right edge, slide the toolbar back on screen
            float dx = 0f;
            float minX = vis.xMin + margin;
            float maxX = vis.xMax - margin;
            if (homeRect.width <= maxX - minX)
            {
                if (homeRect.xMin < minX) dx = minX - homeRect.xMin;
                else if (homeRect.xMax > maxX) dx = maxX - homeRect.xMax;
            }
            else
            {
                dx = (minX + maxX) * 0.5f - homeRect.center.x;
            }
            if (Mathf.Abs(dx) < 0.5f) dx = 0f;

            if (dx != 0f || dy != 0f)
            {
                Vector3 localShift = parent != null
                    ? parent.InverseTransformVector(new Vector3(dx, dy, 0f))
                    : new Vector3(dx, dy, 0f);
                Vector2 target = _homeAnchored + new Vector2(localShift.x, localShift.y);
                if ((cur - target).sqrMagnitude > 0.01f)
                    menu.anchoredPosition = target;
                _lastApplied = target;
                _adjusted = true;
                _flipped = flippedNow;
                return;
            }

            if (_adjusted)
            {
                menu.anchoredPosition = _homeAnchored;
                _adjusted = false;
            }
            _flipped = false;
        }

        private bool TryGetAboveBase(float selfTopScreenY, out float baseY)
        {
            if (!float.IsNaN(selfTopScreenY))
            {
                baseY = selfTopScreenY;
                return true;
            }
            if (_frameView.TryGetHeadTopScreenPosition(new Il2CppSystem.Nullable<DesktopCompanionSubAvatarKey>(), out Vector2 head))
            {
                baseY = head.y;
                return true;
            }
            if (_frameView.TryGetMainFrameScreenRects(out Rect frame, out _))
            {
                baseY = frame.yMax;
                return true;
            }
            baseY = 0f;
            return false;
        }

        private static readonly Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<Vector3> CornersBuffer = new(4);

        internal static Rect GetWorldRect(RectTransform rt)
        {
            if (rt == null)
                return default;
            try
            {
                rt.GetWorldCorners(CornersBuffer);
                float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
                for (int i = 0; i < 4; i++)
                {
                    Vector3 c = CornersBuffer[i];
                    if (c.x < minX) minX = c.x;
                    if (c.y < minY) minY = c.y;
                    if (c.x > maxX) maxX = c.x;
                    if (c.y > maxY) maxY = c.y;
                }
                return Rect.MinMaxRect(minX, minY, maxX, maxY);
            }
            catch { return default; }
        }

        private static RectTransform ResolveMenu()
        {
            Transform t = null;
            if (GoghPetChatMod.ActiveSettingsButtonView != null)
                t = GoghPetChatMod.ActiveSettingsButtonView.transform.parent;
            else if (GoghPetChatMod.ActiveEmoteButtonView != null)
                t = GoghPetChatMod.ActiveEmoteButtonView.transform.parent;
            return t != null ? t.GetComponent<RectTransform>() : null;
        }

        internal static void InvalidateVisibleRect() => _nextVisibleQueryTime = 0f;

        // Game window's client area in desktop pixels (top-left origin)
        internal static bool TryGetClientScreenRect(out RectInt rect)
        {
            rect = default;
            try
            {
                IntPtr hwnd = GetUnityWindow();
                if (hwnd == IntPtr.Zero || !GetClientRect(hwnd, out RECT client))
                    return false;
                var origin = new POINT();
                if (!ClientToScreen(hwnd, ref origin))
                    return false;
                rect = new RectInt(origin.X, origin.Y, client.Right - client.Left, client.Bottom - client.Top);
                return rect.width > 0 && rect.height > 0;
            }
            catch { return false; }
        }

        // Visible part of the Unity screen (bottom-left origin): screen ∩ monitor work area, minus a bottom taskbar
        internal static Rect GetVisibleRect()
        {
            if (Time.unscaledTime < _nextVisibleQueryTime)
                return _visibleRect;
            _nextVisibleQueryTime = Time.unscaledTime + BottomQueryInterval;

            float bottom = 0f;
            float left = 0f;
            float right = Screen.width;
            try
            {
                IntPtr hwnd = GetUnityWindow();
                if (hwnd != IntPtr.Zero && GetClientRect(hwnd, out RECT client))
                {
                    var origin = new POINT();
                    ClientToScreen(hwnd, ref origin);
                    int clientW = client.Right - client.Left;
                    int clientH = client.Bottom - client.Top;
                    if (clientH > 0 && clientW > 0)
                    {
                        float pxScaleX = Screen.width / (float)clientW;
                        float pxScale = Screen.height / (float)clientH;
                        float ToUnityY(int winY) => (origin.Y + clientH - winY) * pxScale;

                        IntPtr mon = MonitorFromWindow(hwnd, MONITOR_DEFAULTTONEAREST);
                        var mi = new MONITORINFO { cbSize = Marshal.SizeOf<MONITORINFO>() };
                        if (mon != IntPtr.Zero && GetMonitorInfo(mon, ref mi))
                        {
                            bottom = Mathf.Max(bottom, ToUnityY(mi.rcWork.Bottom));
                            left = Mathf.Max(left, (mi.rcWork.Left - origin.X) * pxScaleX);
                            right = Mathf.Min(right, (mi.rcWork.Right - origin.X) * pxScaleX);

                            // Work area ignores auto-hide / overlapping taskbars, so also check the taskbar windows themselves
                            CheckTaskbar(FindWindowW("Shell_TrayWnd", null), mi.rcMonitor, ref bottom, ToUnityY);
                            IntPtr sec = IntPtr.Zero;
                            for (int guard = 0; guard < 8; guard++)
                            {
                                sec = FindWindowExW(IntPtr.Zero, sec, "Shell_SecondaryTrayWnd", null);
                                if (sec == IntPtr.Zero) break;
                                CheckTaskbar(sec, mi.rcMonitor, ref bottom, ToUnityY);
                            }
                        }
                    }
                }
            }
            catch { }

            bottom = Mathf.Clamp(bottom, 0f, Screen.height * 0.4f);
            if (right - left < Screen.width * 0.5f)
            {
                left = 0f;
                right = Screen.width;
            }
            _visibleRect = Rect.MinMaxRect(left, bottom, right, Screen.height);
            return _visibleRect;
        }

        // ---- Global pointer (works even where the transparent window lets clicks pass through to the desktop) ----

        public static bool IsLeftButtonDownGlobal()
        {
            try
            {
                int vk = GetSystemMetrics(SM_SWAPBUTTON) != 0 ? VK_RBUTTON : VK_LBUTTON;
                return (GetAsyncKeyState(vk) & 0x8000) != 0;
            }
            catch { return false; }
        }

        public static bool TryGetCursorUnityPosition(out Vector2 pos)
        {
            pos = default;
            try
            {
                IntPtr hwnd = GetUnityWindow();
                if (hwnd == IntPtr.Zero || !GetClientRect(hwnd, out RECT client) || !GetCursorPos(out POINT pt))
                    return false;
                var origin = new POINT();
                ClientToScreen(hwnd, ref origin);
                int clientW = client.Right - client.Left;
                int clientH = client.Bottom - client.Top;
                if (clientW <= 0 || clientH <= 0)
                    return false;
                pos = new Vector2(
                    (pt.X - origin.X) * (Screen.width / (float)clientW),
                    (origin.Y + clientH - pt.Y) * (Screen.height / (float)clientH));
                return true;
            }
            catch { return false; }
        }

        private static void CheckTaskbar(IntPtr tray, RECT monitor, ref float bottom, Func<int, float> toUnityY)
        {
            if (tray == IntPtr.Zero || !IsWindowVisible(tray) || !GetWindowRect(tray, out RECT tr))
                return;

            int monW = monitor.Right - monitor.Left;
            int monH = monitor.Bottom - monitor.Top;
            bool onThisMonitor = tr.Left < monitor.Right && tr.Right > monitor.Left && tr.Top < monitor.Bottom && tr.Bottom > monitor.Top;
            bool docksBottom = tr.Bottom >= monitor.Bottom - 2 && tr.Top > monitor.Top + monH / 2 && (tr.Right - tr.Left) > monW / 2;
            if (onThisMonitor && docksBottom)
                bottom = Mathf.Max(bottom, toUnityY(tr.Top));
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            try
            {
                if (_adjusted && _menu != null)
                    _menu.anchoredPosition = _homeAnchored;
            }
            catch { }
            _flipped = false;
            _adjusted = false;
            _menu = null;
        }

        // ---- Win32 ----

        private static IntPtr _unityHwnd;
        private static EnumWindowsProc _enumProc;
        private static uint _enumPid;

        private static IntPtr GetUnityWindow()
        {
            if (_unityHwnd != IntPtr.Zero && IsWindow(_unityHwnd))
                return _unityHwnd;

            _unityHwnd = IntPtr.Zero;
            _enumPid = (uint)Environment.ProcessId;
            _enumProc ??= (h, l) =>
            {
                GetWindowThreadProcessId(h, out uint pid);
                if (pid != _enumPid)
                    return true;
                var sb = new StringBuilder(64);
                GetClassNameW(h, sb, sb.Capacity);
                if (sb.ToString() == "UnityWndClass")
                {
                    _unityHwnd = h;
                    return false;
                }
                return true;
            };
            EnumWindows(_enumProc, IntPtr.Zero);
            return _unityHwnd;
        }

        private const uint MONITOR_DEFAULTTONEAREST = 2;
        private const int VK_LBUTTON = 0x01;
        private const int VK_RBUTTON = 0x02;
        private const int SM_SWAPBUTTON = 23;

        [DllImport("user32.dll")] private static extern short GetAsyncKeyState(int vKey);
        [DllImport("user32.dll")] private static extern int GetSystemMetrics(int index);
        [DllImport("user32.dll")] private static extern bool GetCursorPos(out POINT point);

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT { public int Left, Top, Right, Bottom; }

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT { public int X, Y; }

        [StructLayout(LayoutKind.Sequential)]
        private struct MONITORINFO
        {
            public int cbSize;
            public RECT rcMonitor;
            public RECT rcWork;
            public uint dwFlags;
        }

        private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [DllImport("user32.dll")] private static extern bool EnumWindows(EnumWindowsProc cb, IntPtr lParam);
        [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetClassNameW(IntPtr hWnd, StringBuilder name, int maxCount);
        [DllImport("user32.dll")] private static extern bool IsWindow(IntPtr hWnd);
        [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr hWnd);
        [DllImport("user32.dll")] private static extern bool GetClientRect(IntPtr hWnd, out RECT rect);
        [DllImport("user32.dll")] private static extern bool ClientToScreen(IntPtr hWnd, ref POINT point);
        [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr hWnd, out RECT rect);
        [DllImport("user32.dll")] private static extern IntPtr MonitorFromWindow(IntPtr hWnd, uint flags);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern bool GetMonitorInfoW(IntPtr hMonitor, ref MONITORINFO info);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr FindWindowW(string className, string windowName);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr FindWindowExW(IntPtr parent, IntPtr childAfter, string className, string windowName);

        private static bool GetMonitorInfo(IntPtr hMonitor, ref MONITORINFO info) => GetMonitorInfoW(hMonitor, ref info);
    }
}
