using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Threading;
using Silk.NET.Core;
using Silk.NET.Core.Contexts;
using Silk.NET.Input;
using Silk.NET.Maths;
using Silk.NET.Windowing;
using SkiaSharp;
using Rectangle = System.Drawing.Rectangle;

namespace Shared.Rendering
{
    public sealed class SilkWindowHost : IRenderSurfaceHost
    {
        private IWindow _window;
        private IInputContext _inputContext;
        private IMouse _primaryMouse;
        private IKeyboard _primaryKeyboard;

        private Size _requestedClientSize = new(1024, 768);
        private Point? _requestedPosition;
        private string _title = "Zircon";
        private bool _showInTaskbar = true;
        private bool _isVisible;
        private bool _isBorderless;
        private bool _isFullScreen;
        private bool _topMost;
        private bool _isFocused = true;
        private bool _isDisposed;
        private bool _closeRequested;
        private bool _cursorClipped;
        private string _iconPath;
        private float _contentScale = 1F;
        private MirCursor _cursor = MirCursor.Default;

        private bool _shiftDown;
        private bool _ctrlDown;
        private bool _altDown;
        private MouseButtons _pressedMouseButtons;
        private MouseButton _lastClickButton = MouseButton.Unknown;
        private DateTime _lastClickUtc = DateTime.MinValue;
        private Vector2 _lastClickPos;

        public SilkWindowHost()
        {
            RegisterHostDelegates();
        }

        public IntPtr NativeWin32Handle => _window?.Native?.Win32?.Hwnd ?? IntPtr.Zero;
        public IVkSurface VkSurface => _window?.VkSurface;

        public Size ClientSize
        {
            get
            {
                if (_window != null && _window.IsInitialized)
                    return FramebufferSize;

                return _requestedClientSize;
            }
            set
            {
                Size clamped = new(Math.Max(1, value.Width), Math.Max(1, value.Height));
                _requestedClientSize = clamped;

                if (_window != null && _window.IsInitialized)
                {
                    _window.Size = new Vector2D<int>(clamped.Width, clamped.Height);
                    PumpEvents();
                }
            }
        }

        public Size FramebufferSize
        {
            get
            {
                if (_window == null || !_window.IsInitialized)
                    return _requestedClientSize;

                Vector2D<int> fb = _window.FramebufferSize;
                if (fb.X > 0 && fb.Y > 0)
                    return new Size(fb.X, fb.Y);

                Vector2D<int> sz = _window.Size;
                if (sz.X > 0 && sz.Y > 0)
                    return new Size(sz.X, sz.Y);

                return _requestedClientSize;
            }
        }

        public Point Position
        {
            get
            {
                if (_window != null && _window.IsInitialized)
                {
                    Vector2D<int> pos = _window.Position;
                    return new Point(pos.X, pos.Y);
                }

                return _requestedPosition ?? Point.Empty;
            }
            set
            {
                _requestedPosition = value;
                if (_window != null && _window.IsInitialized)
                    _window.Position = new Vector2D<int>(value.X, value.Y);
            }
        }

        public Rectangle Bounds
        {
            get
            {
                Size sz = ClientSize;
                Point pos = Position;
                return new Rectangle(pos, sz);
            }
            set
            {
                Position = value.Location;
                ClientSize = value.Size;
            }
        }

        public string Title
        {
            get => _title;
            set
            {
                _title = value ?? string.Empty;
                if (_window != null && _window.IsInitialized)
                    _window.Title = _title;
            }
        }

        public bool ShowInTaskbar
        {
            get => _showInTaskbar;
            set => _showInTaskbar = value;
        }

        public bool IsVisible
        {
            get => _isVisible;
            set
            {
                _isVisible = value;
                if (_window != null && _window.IsInitialized)
                {
                    _window.IsVisible = value;
                    if (value)
                        ApplyWindowMode();
                }
            }
        }

        public bool IsBorderless
        {
            get => _isBorderless;
            set
            {
                _isBorderless = value;
                ApplyWindowMode();
            }
        }

        public bool IsFullScreen
        {
            get => _isFullScreen;
            set
            {
                _isFullScreen = value;
                ApplyWindowMode();
            }
        }

        public bool TopMost
        {
            get => _topMost;
            set
            {
                _topMost = value;
                if (_window != null && _window.IsInitialized)
                    _window.TopMost = value;
            }
        }

        public bool IsFocused => _isFocused;
        public bool IsDisposed => _isDisposed;
        public float ContentScale => _contentScale;

        public MirCursor Cursor
        {
            get => _cursor;
            set
            {
                if (_cursor == value)
                    return;

                _cursor = value;
                ApplyCursor();
            }
        }

        public event EventHandler Activated;
        public event EventHandler Deactivated;
        public event EventHandler<CancelEventArgs> Closing;
        public event EventHandler<Size> Resized;
        public event EventHandler<float> DpiChanged;
        public event EventHandler<MouseEventArgs> MouseMove;
        public event EventHandler<MouseEventArgs> MouseDown;
        public event EventHandler<MouseEventArgs> MouseUp;
        public event EventHandler<MouseEventArgs> MouseClick;
        public event EventHandler<MouseEventArgs> MouseDoubleClick;
        public event EventHandler<MouseEventArgs> MouseWheel;
        public event EventHandler<KeyEventArgs> KeyDown;
        public event EventHandler<KeyEventArgs> KeyUp;
        public event EventHandler<KeyPressEventArgs> KeyPress;

        public void EnsureCreated()
        {
            ObjectDisposedException.ThrowIf(_isDisposed, this);

            if (_window == null)
                CreateAndInitializeWindow();
        }

        public void Show()
        {
            _isVisible = true;
            EnsureCreated();
            _window.IsVisible = true;
            ApplyWindowMode();
            PumpEvents();
            RefreshContentScale(raiseEvent: false);
        }

        public void Close()
        {
            _closeRequested = true;
            if (_window != null && _window.IsInitialized)
                _window.Close();
        }

        public void PumpEvents()
        {
            if (_window != null && _window.IsInitialized && !_isDisposed)
                _window.DoEvents();
        }

        public void RunLoop(Action onShown, Action onTick)
        {
            EnsureCreated();
            _closeRequested = false;

            // Size, position, and present the initial frame while hidden so startup never
            // flashes an uninitialized white top-left rectangle or jumps position.
            PumpEvents();
            RefreshContentScale(raiseEvent: false);

            onShown?.Invoke();

            PumpEvents();
            RefreshContentScale(raiseEvent: false);

            if (!_isDisposed && !_closeRequested && _window != null && _window.IsInitialized && !_window.IsClosing)
                onTick?.Invoke();

            if (!_isDisposed && !_closeRequested && _window != null && _window.IsInitialized && !_window.IsClosing)
            {
                _isVisible = true;
                _window.IsVisible = true;
                ApplyWindowMode();
                PumpEvents();
                RefreshContentScale(raiseEvent: false);
            }

            while (!_isDisposed && !_closeRequested)
            {
                IWindow current = _window;
                if (current == null || !current.IsInitialized)
                    break;

                current.DoEvents();

                if (!ReferenceEquals(current, _window))
                {
                    // RecreateNativeWindow swapped _window during event handling; continue with new window.
                    continue;
                }

                if (_closeRequested || current.IsClosing)
                    break;

                onTick?.Invoke();

                if (_window != null && _window.IsClosing && !_closeRequested)
                    break;
            }
        }

        public void RecreateNativeWindow()
        {
            ObjectDisposedException.ThrowIf(_isDisposed, this);

            if (_window == null)
                return;

            Size currentSize = ClientSize;
            Point currentPos = Position;
            bool wasVisible = _isVisible;

            _requestedClientSize = currentSize;
            _requestedPosition = currentPos;

            DestroyWindowCore();
            CreateAndInitializeWindow();

            if (_requestedPosition.HasValue)
                _window.Position = new Vector2D<int>(_requestedPosition.Value.X, _requestedPosition.Value.Y);

            _window.IsVisible = wasVisible;
            if (wasVisible)
                ApplyWindowMode();

            PumpEvents();
        }

        public void SetWindowIcon(string filePath)
        {
            _iconPath = filePath;
            ApplyWindowIcon();
        }

        public void SetCursorClipped(bool clipped)
        {
            _cursorClipped = clipped;
            if (_primaryMouse?.Cursor == null)
                return;

            try
            {
                _primaryMouse.Cursor.IsConfined = clipped;
            }
            catch
            {
            }
        }

        public string GetClipboardText()
        {
            try
            {
                return _primaryKeyboard?.ClipboardText ?? string.Empty;
            }
            catch
            {
                return string.Empty;
            }
        }

        public void SetClipboardText(string text)
        {
            if (_primaryKeyboard == null)
                return;

            try
            {
                _primaryKeyboard.ClipboardText = text ?? string.Empty;
            }
            catch
            {
            }
        }

        public IReadOnlyList<DisplayMonitorInfo> GetMonitors() => PlatformMonitors.GetMonitors(_window);

        private void CreateAndInitializeWindow()
        {
            WindowOptions options = WindowOptions.DefaultVulkan with
            {
                ShouldSwapAutomatically = false,
                IsContextControlDisabled = true,
                VSync = false,
                FramesPerSecond = 0,
                UpdatesPerSecond = 0,
                Size = new Vector2D<int>(_requestedClientSize.Width, _requestedClientSize.Height),
                Title = _title,
                IsVisible = _isVisible,
                TopMost = _topMost,
                WindowBorder = (_isBorderless || _isFullScreen) ? WindowBorder.Hidden : WindowBorder.Fixed,
                WindowState = (_isFullScreen && _isVisible) ? WindowState.Fullscreen : WindowState.Normal
            };

            if (_requestedPosition.HasValue)
                options.Position = new Vector2D<int>(_requestedPosition.Value.X, _requestedPosition.Value.Y);

            _window = Window.Create(options);
            HookWindowEvents(_window);
            _window.Initialize();
            ApplyNativeBlackBackground();

            ApplyWindowIcon();
            AttachInput(_window);
            RefreshContentScale(raiseEvent: false);
            RegisterHostDelegates();
        }

        private void ApplyWindowMode()
        {
            if (_window == null || !_window.IsInitialized)
                return;

            WindowBorder desiredBorder = (_isBorderless || _isFullScreen) ? WindowBorder.Hidden : WindowBorder.Fixed;
            if (_window.WindowBorder != desiredBorder)
                _window.WindowBorder = desiredBorder;

            // Mutating WindowState while hidden triggers glfwRestoreWindow / ShowWindow on Windows.
            if (_isVisible)
            {
                WindowState desiredState = _isFullScreen ? WindowState.Fullscreen : WindowState.Normal;
                if (_window.WindowState != desiredState)
                    _window.WindowState = desiredState;
            }

            if (_window.TopMost != _topMost)
                _window.TopMost = _topMost;
        }

        private void HookWindowEvents(IWindow window)
        {
            window.FocusChanged += OnWindowFocusChanged;
            window.Closing += OnWindowClosing;
            window.Resize += OnWindowResize;
            window.FramebufferResize += OnWindowFramebufferResize;
            window.Move += OnWindowMove;
        }

        private void UnhookWindowEvents(IWindow window)
        {
            if (window == null)
                return;

            window.FocusChanged -= OnWindowFocusChanged;
            window.Closing -= OnWindowClosing;
            window.Resize -= OnWindowResize;
            window.FramebufferResize -= OnWindowFramebufferResize;
            window.Move -= OnWindowMove;
        }

        private void OnWindowFocusChanged(bool focused)
        {
            _isFocused = focused;
            if (focused)
            {
                RegisterHostDelegates();
                Activated?.Invoke(this, EventArgs.Empty);
            }
            else
            {
                _shiftDown = false;
                _ctrlDown = false;
                _altDown = false;
                _pressedMouseButtons = MouseButtons.None;
                SetCursorClipped(false);
                Deactivated?.Invoke(this, EventArgs.Empty);
            }
        }

        private void OnWindowClosing()
        {
            CancelEventArgs args = new(false);
            Closing?.Invoke(this, args);
            if (args.Cancel && _window != null)
            {
                _closeRequested = false;
                _window.IsClosing = false;
            }
            else
            {
                _closeRequested = true;
            }
        }

        private void OnWindowResize(Vector2D<int> _)
        {
            RefreshContentScale(raiseEvent: true);
            Resized?.Invoke(this, ClientSize);
        }

        private void OnWindowFramebufferResize(Vector2D<int> _)
        {
            RefreshContentScale(raiseEvent: true);
            Resized?.Invoke(this, FramebufferSize);
        }

        private void OnWindowMove(Vector2D<int> _)
        {
            RefreshContentScale(raiseEvent: true);
        }

        private void RefreshContentScale(bool raiseEvent)
        {
            float newScale = 1F;

            if (OperatingSystem.IsWindows())
            {
                newScale = PlatformDpi.GetWindowScale(NativeWin32Handle);
            }
            else if (_window != null && _window.IsInitialized && _window.Size.X > 0 && _window.FramebufferSize.X > 0)
            {
                newScale = Math.Max(1F, _window.FramebufferSize.X / (float)_window.Size.X);
            }

            if (Math.Abs(newScale - _contentScale) > 0.001F)
            {
                _contentScale = newScale;
                if (raiseEvent)
                    DpiChanged?.Invoke(this, _contentScale);
            }
            else
            {
                _contentScale = newScale;
            }
        }

        private void AttachInput(IWindow window)
        {
            DetachInput();
            _inputContext = window.CreateInput();

            if (_inputContext.Mice.Count > 0)
            {
                _primaryMouse = _inputContext.Mice[0];
                _primaryMouse.MouseMove += OnSilkMouseMove;
                _primaryMouse.MouseDown += OnSilkMouseDown;
                _primaryMouse.MouseUp += OnSilkMouseUp;
                _primaryMouse.Scroll += OnSilkMouseScroll;
                ApplyCursor();
            }

            if (_inputContext.Keyboards.Count > 0)
            {
                _primaryKeyboard = _inputContext.Keyboards[0];
                _primaryKeyboard.KeyDown += OnSilkKeyDown;
                _primaryKeyboard.KeyUp += OnSilkKeyUp;
                _primaryKeyboard.KeyChar += OnSilkKeyChar;
            }
        }

        private void DetachInput()
        {
            if (_primaryMouse != null)
            {
                _primaryMouse.MouseMove -= OnSilkMouseMove;
                _primaryMouse.MouseDown -= OnSilkMouseDown;
                _primaryMouse.MouseUp -= OnSilkMouseUp;
                _primaryMouse.Scroll -= OnSilkMouseScroll;
                _primaryMouse = null;
            }

            if (_primaryKeyboard != null)
            {
                _primaryKeyboard.KeyDown -= OnSilkKeyDown;
                _primaryKeyboard.KeyUp -= OnSilkKeyUp;
                _primaryKeyboard.KeyChar -= OnSilkKeyChar;
                _primaryKeyboard = null;
            }

            _inputContext?.Dispose();
            _inputContext = null;
        }

        private void OnSilkMouseMove(IMouse mouse, Vector2 position)
        {
            (int px, int py) = ToFramebufferCoords(position);
            MouseButtons buttons = GetPressedButtons(mouse);
            MouseMove?.Invoke(this, new MouseEventArgs(buttons, 0, px, py, 0));
        }

        private void OnSilkMouseDown(IMouse mouse, MouseButton button)
        {
            (int px, int py) = ToFramebufferCoords(mouse.Position);
            MouseButtons winButton = ToMouseButtons(button);
            if (winButton == MouseButtons.None)
                return;

            DispatchMouseDown(winButton, px, py);
        }

        private void OnSilkMouseUp(IMouse mouse, MouseButton button)
        {
            (int px, int py) = ToFramebufferCoords(mouse.Position);
            MouseButtons winButton = ToMouseButtons(button);
            if (winButton == MouseButtons.None)
                return;

            DispatchMouseUp(winButton, button, px, py, mouse.Position);
        }

        internal void DispatchMouseDown(MouseButtons winButton, int px, int py)
        {
            if (winButton == MouseButtons.None)
                return;

            _pressedMouseButtons |= winButton;
            MouseDown?.Invoke(this, new MouseEventArgs(winButton, 1, px, py, 0));
        }

        internal void DispatchMouseUp(MouseButtons winButton, MouseButton button, int px, int py, Vector2 rawPosition)
        {
            if (winButton == MouseButtons.None)
                return;

            bool wasPressed = (_pressedMouseButtons & winButton) != 0;
            _pressedMouseButtons &= ~winButton;

            Size clientSize = ClientSize;
            bool insideClient = px >= 0 && py >= 0 && px < clientSize.Width && py < clientSize.Height;

            if (wasPressed && insideClient)
            {
                DateTime now = DateTime.UtcNow;
                bool isDoubleClick = button == _lastClickButton &&
                                     (now - _lastClickUtc).TotalMilliseconds <= SystemInformation.DoubleClickTime &&
                                     Math.Abs(rawPosition.X - _lastClickPos.X) <= 4F &&
                                     Math.Abs(rawPosition.Y - _lastClickPos.Y) <= 4F;

                if (isDoubleClick)
                {
                    _lastClickUtc = DateTime.MinValue;
                    _lastClickButton = MouseButton.Unknown;
                    MouseDoubleClick?.Invoke(this, new MouseEventArgs(winButton, 2, px, py, 0));
                }
                else
                {
                    _lastClickUtc = now;
                    _lastClickButton = button;
                    _lastClickPos = rawPosition;
                    MouseClick?.Invoke(this, new MouseEventArgs(winButton, 1, px, py, 0));
                }
            }

            // WinForms fires MouseClick/MouseDoubleClick before MouseUp, so controls
            // clearing FocusControl inside OnMouseUp do not swallow the first click.
            MouseUp?.Invoke(this, new MouseEventArgs(winButton, 1, px, py, 0));
        }

        private void OnSilkMouseScroll(IMouse mouse, ScrollWheel wheel)
        {
            (int px, int py) = ToFramebufferCoords(mouse.Position);
            int delta = (int)Math.Round(wheel.Y * SystemInformation.MouseWheelScrollDelta);
            if (delta == 0 && Math.Abs(wheel.Y) > float.Epsilon)
                delta = wheel.Y > 0 ? SystemInformation.MouseWheelScrollDelta : -SystemInformation.MouseWheelScrollDelta;

            MouseWheel?.Invoke(this, new MouseEventArgs(GetPressedButtons(mouse), 0, px, py, delta));
        }

        private (int X, int Y) ToFramebufferCoords(Vector2 windowCoords)
        {
            if (_window == null || !_window.IsInitialized)
                return ((int)Math.Round(windowCoords.X), (int)Math.Round(windowCoords.Y));

            Vector2D<int> winSize = _window.Size;
            Vector2D<int> fbSize = _window.FramebufferSize;
            if (winSize.X > 0 && winSize.Y > 0 && fbSize.X > 0 && fbSize.Y > 0 && winSize != fbSize)
            {
                return (
                    (int)Math.Round(windowCoords.X * fbSize.X / winSize.X),
                    (int)Math.Round(windowCoords.Y * fbSize.Y / winSize.Y));
            }

            return ((int)Math.Round(windowCoords.X), (int)Math.Round(windowCoords.Y));
        }

        private void OnSilkKeyDown(IKeyboard keyboard, Key key, int scancode)
        {
            UpdateModifierState(key, isDown: true);
            Keys keyCode = ToKeys(key);
            if (keyCode == Keys.None)
                return;

            Keys modifiers = GetModifierFlags(keyboard);
            KeyEventArgs args = new(keyCode | modifiers);
            KeyDown?.Invoke(this, args);
        }

        private void OnSilkKeyUp(IKeyboard keyboard, Key key, int scancode)
        {
            UpdateModifierState(key, isDown: false);
            Keys keyCode = ToKeys(key);
            if (keyCode == Keys.None)
                return;

            Keys modifiers = GetModifierFlags(keyboard);
            KeyEventArgs args = new(keyCode | modifiers);
            KeyUp?.Invoke(this, args);
        }

        private void OnSilkKeyChar(IKeyboard keyboard, char ch)
        {
            if (char.IsControl(ch))
                return;

            KeyPress?.Invoke(this, new KeyPressEventArgs(ch));
        }

        private void UpdateModifierState(Key key, bool isDown)
        {
            switch (key)
            {
                case Key.ShiftLeft:
                case Key.ShiftRight:
                    _shiftDown = isDown;
                    break;
                case Key.ControlLeft:
                case Key.ControlRight:
                    _ctrlDown = isDown;
                    break;
                case Key.AltLeft:
                case Key.AltRight:
                    _altDown = isDown;
                    break;
            }
        }

        private Keys GetModifierFlags(IKeyboard keyboard)
        {
            Keys mods = Keys.None;
            bool shift = _shiftDown || keyboard.IsKeyPressed(Key.ShiftLeft) || keyboard.IsKeyPressed(Key.ShiftRight);
            bool ctrl = _ctrlDown || keyboard.IsKeyPressed(Key.ControlLeft) || keyboard.IsKeyPressed(Key.ControlRight);
            bool alt = _altDown || keyboard.IsKeyPressed(Key.AltLeft) || keyboard.IsKeyPressed(Key.AltRight);

            if (shift) mods |= Keys.Shift;
            if (ctrl) mods |= Keys.Control;
            if (alt) mods |= Keys.Alt;
            return mods;
        }

        private void ApplyCursor()
        {
            if (_primaryMouse?.Cursor == null)
                return;

            StandardCursor standard = _cursor switch
            {
                MirCursor.IBeam => StandardCursor.IBeam,
                MirCursor.SizeNS => StandardCursor.VResize,
                MirCursor.SizeWE => StandardCursor.HResize,
                MirCursor.SizeNWSE => StandardCursor.NwseResize,
                MirCursor.SizeNESW => StandardCursor.NeswResize,
                MirCursor.Hand => StandardCursor.Hand,
                _ => StandardCursor.Arrow
            };

            try
            {
                if (_primaryMouse.Cursor.IsSupported(standard))
                    _primaryMouse.Cursor.StandardCursor = standard;
            }
            catch
            {
            }
        }

        private void ApplyWindowIcon()
        {
            if (_window == null || !_window.IsInitialized || string.IsNullOrWhiteSpace(_iconPath) || !File.Exists(_iconPath))
                return;

            try
            {
                if (TryLoadWindowIcon(_iconPath, out RawImage raw))
                    _window.SetWindowIcon(new ReadOnlySpan<RawImage>(ref raw));
            }
            catch
            {
            }
        }

        private static bool TryLoadWindowIcon(string path, out RawImage rawImage)
        {
            rawImage = default;
            byte[] fileBytes = File.ReadAllBytes(path);
            if (fileBytes.Length == 0)
                return false;

            if (TryDecodeRgbaViaSkia(fileBytes, out rawImage))
                return true;

            // .ico containers frequently hold an embedded PNG payload on largest entry.
            if (fileBytes.Length > 22 && fileBytes[0] == 0 && fileBytes[1] == 0 && BitConverter.ToUInt16(fileBytes, 2) == 1)
            {
                ushort count = BitConverter.ToUInt16(fileBytes, 4);
                int bestOffset = -1;
                int bestSize = 0;

                for (int i = 0; i < count; i++)
                {
                    int entryOffset = 6 + i * 16;
                    if (entryOffset + 16 > fileBytes.Length)
                        break;

                    int bytesInRes = BitConverter.ToInt32(fileBytes, entryOffset + 8);
                    int imageOffset = BitConverter.ToInt32(fileBytes, entryOffset + 12);
                    if (bytesInRes <= 8 || imageOffset < 0 || imageOffset + bytesInRes > fileBytes.Length)
                        continue;

                    // PNG magic: 89 50 4E 47
                    if (fileBytes[imageOffset] == 0x89 && fileBytes[imageOffset + 1] == 0x50 &&
                        fileBytes[imageOffset + 2] == 0x4E && fileBytes[imageOffset + 3] == 0x47 &&
                        bytesInRes > bestSize)
                    {
                        bestSize = bytesInRes;
                        bestOffset = imageOffset;
                    }
                }

                if (bestOffset >= 0)
                {
                    byte[] png = new byte[bestSize];
                    Buffer.BlockCopy(fileBytes, bestOffset, png, 0, bestSize);
                    return TryDecodeRgbaViaSkia(png, out rawImage);
                }
            }

            return false;
        }

        private static bool TryDecodeRgbaViaSkia(byte[] encoded, out RawImage rawImage)
        {
            rawImage = default;
            using SKBitmap decoded = SKBitmap.Decode(encoded);
            if (decoded == null || decoded.Width <= 0 || decoded.Height <= 0)
                return false;

            using SKBitmap rgba = new(decoded.Width, decoded.Height, SKColorType.Rgba8888, SKAlphaType.Unpremul);
            if (!decoded.CopyTo(rgba, SKColorType.Rgba8888))
                return false;

            byte[] pixels = new byte[rgba.Width * rgba.Height * 4];
            ReadOnlySpan<byte> span = rgba.GetPixelSpan();
            int rowBytes = rgba.Width * 4;
            int stride = rgba.RowBytes;
            for (int y = 0; y < rgba.Height; y++)
                span.Slice(y * stride, rowBytes).CopyTo(pixels.AsSpan(y * rowBytes, rowBytes));

            rawImage = new RawImage(rgba.Width, rgba.Height, pixels);
            return true;
        }

        private void RegisterHostDelegates()
        {
            RenderingCore.Platform.UiHostBridge.Attach(this);
        }

        private void ApplyNativeBlackBackground()
        {
            if (!OperatingSystem.IsWindows())
                return;

            IntPtr hwnd = NativeWin32Handle;
            if (hwnd == IntPtr.Zero)
                return;

            try
            {
                IntPtr blackBrush = GetStockObject(4); // BLACK_BRUSH
                if (blackBrush == IntPtr.Zero)
                    return;

                if (Environment.Is64BitProcess)
                    SetClassLongPtrW(hwnd, -10, blackBrush); // GCLP_HBRBACKGROUND
                else
                    SetClassLongW(hwnd, -10, blackBrush.ToInt32());
            }
            catch
            {
            }
        }

        [DllImport("gdi32.dll")]
        private static extern IntPtr GetStockObject(int fnObject);

        [DllImport("user32.dll", EntryPoint = "SetClassLongPtrW")]
        private static extern IntPtr SetClassLongPtrW(IntPtr hWnd, int nIndex, IntPtr dwNewLong);

        [DllImport("user32.dll", EntryPoint = "SetClassLongW")]
        private static extern uint SetClassLongW(IntPtr hWnd, int nIndex, int dwNewLong);

        private void DestroyWindowCore()
        {
            _pressedMouseButtons = MouseButtons.None;
            DetachInput();

            if (_window != null)
            {
                UnhookWindowEvents(_window);
                try
                {
                    _window.Reset();
                    _window.Dispose();
                }
                catch
                {
                }

                _window = null;
            }
        }

        public void Dispose()
        {
            if (_isDisposed)
                return;

            _isDisposed = true;
            _closeRequested = true;
            RenderingCore.Platform.UiHostBridge.Detach(this);
            DestroyWindowCore();
        }

        private static MouseButtons GetPressedButtons(IMouse mouse)
        {
            if (mouse == null)
                return MouseButtons.None;

            MouseButtons buttons = MouseButtons.None;
            if (mouse.IsButtonPressed(MouseButton.Left)) buttons |= MouseButtons.Left;
            if (mouse.IsButtonPressed(MouseButton.Right)) buttons |= MouseButtons.Right;
            if (mouse.IsButtonPressed(MouseButton.Middle)) buttons |= MouseButtons.Middle;
            if (mouse.IsButtonPressed(MouseButton.Button4)) buttons |= MouseButtons.XButton1;
            if (mouse.IsButtonPressed(MouseButton.Button5)) buttons |= MouseButtons.XButton2;
            return buttons;
        }

        private static MouseButtons ToMouseButtons(MouseButton button) => button switch
        {
            MouseButton.Left => MouseButtons.Left,
            MouseButton.Right => MouseButtons.Right,
            MouseButton.Middle => MouseButtons.Middle,
            MouseButton.Button4 => MouseButtons.XButton1,
            MouseButton.Button5 => MouseButtons.XButton2,
            _ => MouseButtons.None
        };

        private static Keys ToKeys(Key key) => key switch
        {
            Key.Space => Keys.Space,
            Key.Apostrophe => Keys.OemQuotes,
            Key.Comma => Keys.Oemcomma,
            Key.Minus => Keys.OemMinus,
            Key.Period => Keys.OemPeriod,
            Key.Slash => Keys.OemQuestion,
            Key.Number0 => Keys.D0,
            Key.Number1 => Keys.D1,
            Key.Number2 => Keys.D2,
            Key.Number3 => Keys.D3,
            Key.Number4 => Keys.D4,
            Key.Number5 => Keys.D5,
            Key.Number6 => Keys.D6,
            Key.Number7 => Keys.D7,
            Key.Number8 => Keys.D8,
            Key.Number9 => Keys.D9,
            Key.Semicolon => Keys.OemSemicolon,
            Key.Equal => Keys.Oemplus,
            Key.A => Keys.A,
            Key.B => Keys.B,
            Key.C => Keys.C,
            Key.D => Keys.D,
            Key.E => Keys.E,
            Key.F => Keys.F,
            Key.G => Keys.G,
            Key.H => Keys.H,
            Key.I => Keys.I,
            Key.J => Keys.J,
            Key.K => Keys.K,
            Key.L => Keys.L,
            Key.M => Keys.M,
            Key.N => Keys.N,
            Key.O => Keys.O,
            Key.P => Keys.P,
            Key.Q => Keys.Q,
            Key.R => Keys.R,
            Key.S => Keys.S,
            Key.T => Keys.T,
            Key.U => Keys.U,
            Key.V => Keys.V,
            Key.W => Keys.W,
            Key.X => Keys.X,
            Key.Y => Keys.Y,
            Key.Z => Keys.Z,
            Key.LeftBracket => Keys.OemOpenBrackets,
            Key.BackSlash => Keys.OemPipe,
            Key.RightBracket => Keys.OemCloseBrackets,
            Key.GraveAccent => Keys.Oemtilde,
            Key.Escape => Keys.Escape,
            Key.Enter => Keys.Return,
            Key.Tab => Keys.Tab,
            Key.Backspace => Keys.Back,
            Key.Insert => Keys.Insert,
            Key.Delete => Keys.Delete,
            Key.Right => Keys.Right,
            Key.Left => Keys.Left,
            Key.Down => Keys.Down,
            Key.Up => Keys.Up,
            Key.PageUp => Keys.PageUp,
            Key.PageDown => Keys.PageDown,
            Key.Home => Keys.Home,
            Key.End => Keys.End,
            Key.CapsLock => Keys.CapsLock,
            Key.ScrollLock => Keys.Scroll,
            Key.NumLock => Keys.NumLock,
            Key.PrintScreen => Keys.PrintScreen,
            Key.Pause => Keys.Pause,
            Key.F1 => Keys.F1,
            Key.F2 => Keys.F2,
            Key.F3 => Keys.F3,
            Key.F4 => Keys.F4,
            Key.F5 => Keys.F5,
            Key.F6 => Keys.F6,
            Key.F7 => Keys.F7,
            Key.F8 => Keys.F8,
            Key.F9 => Keys.F9,
            Key.F10 => Keys.F10,
            Key.F11 => Keys.F11,
            Key.F12 => Keys.F12,
            Key.F13 => Keys.F13,
            Key.F14 => Keys.F14,
            Key.F15 => Keys.F15,
            Key.F16 => Keys.F16,
            Key.F17 => Keys.F17,
            Key.F18 => Keys.F18,
            Key.F19 => Keys.F19,
            Key.F20 => Keys.F20,
            Key.F21 => Keys.F21,
            Key.F22 => Keys.F22,
            Key.F23 => Keys.F23,
            Key.F24 => Keys.F24,
            Key.Keypad0 => Keys.NumPad0,
            Key.Keypad1 => Keys.NumPad1,
            Key.Keypad2 => Keys.NumPad2,
            Key.Keypad3 => Keys.NumPad3,
            Key.Keypad4 => Keys.NumPad4,
            Key.Keypad5 => Keys.NumPad5,
            Key.Keypad6 => Keys.NumPad6,
            Key.Keypad7 => Keys.NumPad7,
            Key.Keypad8 => Keys.NumPad8,
            Key.Keypad9 => Keys.NumPad9,
            Key.KeypadDecimal => Keys.Decimal,
            Key.KeypadDivide => Keys.Divide,
            Key.KeypadMultiply => Keys.Multiply,
            Key.KeypadSubtract => Keys.Subtract,
            Key.KeypadAdd => Keys.Add,
            Key.KeypadEnter => Keys.Return,
            Key.ShiftLeft => Keys.ShiftKey,
            Key.ShiftRight => Keys.ShiftKey,
            Key.ControlLeft => Keys.ControlKey,
            Key.ControlRight => Keys.ControlKey,
            Key.AltLeft => Keys.Menu,
            Key.AltRight => Keys.Menu,
            Key.SuperLeft => Keys.LWin,
            Key.SuperRight => Keys.RWin,
            Key.Menu => Keys.Apps,
            _ => Keys.None
        };
    }

    internal static class PlatformMonitors
    {
        public static IReadOnlyList<DisplayMonitorInfo> GetMonitors(IRenderSurfaceHost host)
        {
            if (OperatingSystem.IsWindows())
            {
                List<DisplayMonitorInfo> winMonitors = TryGetWin32Monitors();
                if (winMonitors.Count > 0)
                    return winMonitors;
            }

            if (host is SilkWindowHost)
            {
                IReadOnlyList<DisplayMonitorInfo> silkMonitors = host.GetMonitors();
                if (silkMonitors.Count > 0)
                    return silkMonitors;
            }

            return new[]
            {
                new DisplayMonitorInfo(0, "Primary", true, new Rectangle(0, 0, 1920, 1080))
            };
        }

        internal static IReadOnlyList<DisplayMonitorInfo> GetMonitors(IWindow referenceWindow)
        {
            if (OperatingSystem.IsWindows())
            {
                List<DisplayMonitorInfo> winMonitors = TryGetWin32Monitors();
                if (winMonitors.Count > 0)
                    return winMonitors;
            }

            if (referenceWindow != null && referenceWindow.IsInitialized)
            {
                try
                {
                    List<DisplayMonitorInfo> result = new();
                    foreach (IMonitor monitor in Silk.NET.Windowing.Monitor.GetMonitors(referenceWindow))
                    {
                        Rectangle bounds = new(
                            monitor.Bounds.Origin.X,
                            monitor.Bounds.Origin.Y,
                            Math.Max(1, monitor.Bounds.Size.X),
                            Math.Max(1, monitor.Bounds.Size.Y));
                        string name = string.IsNullOrWhiteSpace(monitor.Name)
                            ? $"Display {monitor.Index + 1}"
                            : monitor.Name;
                        result.Add(new DisplayMonitorInfo(monitor.Index, name, monitor.Index == 0, bounds));
                    }

                    if (result.Count > 0)
                        return result;
                }
                catch
                {
                }
            }

            return new[]
            {
                new DisplayMonitorInfo(0, "Primary", true, new Rectangle(0, 0, 1920, 1080))
            };
        }

        private static List<DisplayMonitorInfo> TryGetWin32Monitors()
        {
            List<DisplayMonitorInfo> monitors = new();
            try
            {
                EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, (IntPtr hMonitor, IntPtr _, ref Rect _, IntPtr _) =>
                {
                    MonitorInfoEx info = new();
                    info.cbSize = Marshal.SizeOf<MonitorInfoEx>();
                    if (GetMonitorInfoW(hMonitor, ref info))
                    {
                        Rectangle bounds = new(
                            info.rcMonitor.Left,
                            info.rcMonitor.Top,
                            info.rcMonitor.Right - info.rcMonitor.Left,
                            info.rcMonitor.Bottom - info.rcMonitor.Top);
                        bool primary = (info.dwFlags & 1) != 0;
                        string device = string.IsNullOrWhiteSpace(info.szDevice)
                            ? $"\\\\.\\DISPLAY{monitors.Count + 1}"
                            : info.szDevice;
                        monitors.Add(new DisplayMonitorInfo(monitors.Count, device, primary, bounds));
                    }

                    return true;
                }, IntPtr.Zero);
            }
            catch
            {
                monitors.Clear();
            }

            return monitors;
        }

        private delegate bool MonitorEnumProc(IntPtr hMonitor, IntPtr hdcMonitor, ref Rect lprcMonitor, IntPtr dwData);

        [DllImport("user32.dll")]
        private static extern bool EnumDisplayMonitors(IntPtr hdc, IntPtr lprcClip, MonitorEnumProc lpfnEnum, IntPtr dwData);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern bool GetMonitorInfoW(IntPtr hMonitor, ref MonitorInfoEx lpmi);

        [StructLayout(LayoutKind.Sequential)]
        private struct Rect
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct MonitorInfoEx
        {
            public int cbSize;
            public Rect rcMonitor;
            public Rect rcWork;
            public uint dwFlags;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
            public string szDevice;
        }
    }
}

namespace RenderingCore.Platform
{
    internal static class UiHostBridge
    {
        private static Shared.Rendering.IRenderSurfaceHost _activeHost;

        public static void Attach(Shared.Rendering.IRenderSurfaceHost host)
        {
            _activeHost = host;
            Cursor.GetHostCursor = () => _activeHost?.Cursor ?? MirCursor.Default;
            Cursor.SetHostCursor = c =>
            {
                if (_activeHost != null)
                    _activeHost.Cursor = c;
            };
            Cursor.SetHostClip = clipped => _activeHost?.SetCursorClipped(clipped);
            Clipboard.HostGetter = () => _activeHost?.GetClipboardText();
            Clipboard.HostSetter = text => _activeHost?.SetClipboardText(text);
        }

        public static void Detach(Shared.Rendering.IRenderSurfaceHost host)
        {
            if (!ReferenceEquals(_activeHost, host))
                return;

            _activeHost = null;
            Cursor.GetHostCursor = null;
            Cursor.SetHostCursor = null;
            Cursor.SetHostClip = null;
            Clipboard.HostGetter = null;
            Clipboard.HostSetter = null;
        }
    }
}
