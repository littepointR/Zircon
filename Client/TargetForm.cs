using Client.Controls;
using Client.Envir;
using Client.Models;
using Client.Scenes;
using Library;
using Shared.Rendering;
using Silk.NET.Core.Contexts;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.IO;

namespace Client
{
    public sealed class TargetForm : IRenderSurfaceHost
    {
        private readonly SilkWindowHost _host = new();

        public bool Resizing { get; private set; }

        public DXTextBox.MirTextBox ActiveControl { get; set; }

        public float WindowScale
        {
            get
            {
                if (Config.FullScreen || Config.Borderless)
                    return 1F;

                return Config.WindowScalePercent is >= 100 and <= 300
                    ? Config.WindowScalePercent / 100F
                    : Math.Max(1F, _host.ContentScale);
            }
        }

        public float UIScale => DXControl.ActiveScene is GameScene
            ? Math.Clamp(Config.UIScalePercent / 100F, 1F, 3F)
            : 1F;

        public float TextRasterScale => WindowScale * UIScale;

        public string Text
        {
            get => _host.Title;
            set => _host.Title = value;
        }

        public string Title
        {
            get => _host.Title;
            set => _host.Title = value;
        }

        public Size ClientSize
        {
            get => _host.ClientSize;
            set => _host.ClientSize = value;
        }

        public Rectangle DisplayRectangle => new(Point.Empty, ClientSize);

        public Size FramebufferSize => _host.FramebufferSize;

        public Point Position
        {
            get => _host.Position;
            set => _host.Position = value;
        }

        public Rectangle Bounds
        {
            get => _host.Bounds;
            set => _host.Bounds = value;
        }

        public bool ShowInTaskbar
        {
            get => _host.ShowInTaskbar;
            set => _host.ShowInTaskbar = value;
        }

        public bool IsVisible
        {
            get => _host.IsVisible;
            set => _host.IsVisible = value;
        }

        public bool IsBorderless
        {
            get => _host.IsBorderless;
            set => _host.IsBorderless = value;
        }

        public bool IsFullScreen
        {
            get => _host.IsFullScreen;
            set => _host.IsFullScreen = value;
        }

        public bool TopMost
        {
            get => _host.TopMost;
            set => _host.TopMost = value;
        }

        public bool IsFocused => _host.IsFocused;
        public bool IsDisposed => _host.IsDisposed;
        public float ContentScale => _host.ContentScale;
        public IntPtr NativeWin32Handle => _host.NativeWin32Handle;
        public IVkSurface VkSurface => _host.VkSurface;

        public MirCursor Cursor
        {
            get => _host.Cursor;
            set => _host.Cursor = value;
        }

        public event EventHandler Activated
        {
            add => _host.Activated += value;
            remove => _host.Activated -= value;
        }

        public event EventHandler Deactivated
        {
            add => _host.Deactivated += value;
            remove => _host.Deactivated -= value;
        }

        public event EventHandler<CancelEventArgs> Closing
        {
            add => _host.Closing += value;
            remove => _host.Closing -= value;
        }

        public event EventHandler<Size> Resized
        {
            add => _host.Resized += value;
            remove => _host.Resized -= value;
        }

        public event EventHandler<float> DpiChanged
        {
            add => _host.DpiChanged += value;
            remove => _host.DpiChanged -= value;
        }

        public event EventHandler<MouseEventArgs> MouseMove
        {
            add => _host.MouseMove += value;
            remove => _host.MouseMove -= value;
        }

        public event EventHandler<MouseEventArgs> MouseDown
        {
            add => _host.MouseDown += value;
            remove => _host.MouseDown -= value;
        }

        public event EventHandler<MouseEventArgs> MouseUp
        {
            add => _host.MouseUp += value;
            remove => _host.MouseUp -= value;
        }

        public event EventHandler<MouseEventArgs> MouseClick
        {
            add => _host.MouseClick += value;
            remove => _host.MouseClick -= value;
        }

        public event EventHandler<MouseEventArgs> MouseDoubleClick
        {
            add => _host.MouseDoubleClick += value;
            remove => _host.MouseDoubleClick -= value;
        }

        public event EventHandler<MouseEventArgs> MouseWheel
        {
            add => _host.MouseWheel += value;
            remove => _host.MouseWheel -= value;
        }

        public event EventHandler<KeyEventArgs> KeyDown
        {
            add => _host.KeyDown += value;
            remove => _host.KeyDown -= value;
        }

        public event EventHandler<KeyEventArgs> KeyUp
        {
            add => _host.KeyUp += value;
            remove => _host.KeyUp -= value;
        }

        public event EventHandler<KeyPressEventArgs> KeyPress
        {
            add => _host.KeyPress += value;
            remove => _host.KeyPress -= value;
        }

        public TargetForm()
        {
            _host.Title = Globals.ClientName;
            _host.ClientSize = new Size(1024, 768);
            _host.IsBorderless = Config.Borderless;
            _host.IsFullScreen = Config.FullScreen;

            string iconPath = Path.Combine(AppContext.BaseDirectory, "Zircon.ico");
            if (File.Exists(iconPath))
                _host.SetWindowIcon(iconPath);

            _host.Activated += OnHostActivated;
            _host.Deactivated += OnHostDeactivated;
            _host.Closing += OnHostClosing;
            _host.DpiChanged += OnHostDpiChanged;
            _host.MouseMove += OnHostMouseMove;
            _host.MouseDown += OnHostMouseDown;
            _host.MouseUp += OnHostMouseUp;
            _host.MouseClick += OnHostMouseClick;
            _host.MouseDoubleClick += OnHostMouseDoubleClick;
            _host.MouseWheel += OnHostMouseWheel;
            _host.KeyDown += OnHostKeyDown;
            _host.KeyUp += OnHostKeyUp;
            _host.KeyPress += OnHostKeyPress;
        }

        public void EnsureCreated() => _host.EnsureCreated();
        public void Show() => _host.Show();
        public void Close() => _host.Close();
        public void PumpEvents() => _host.PumpEvents();
        public void RunLoop(Action onShown, Action onTick) => _host.RunLoop(onShown, onTick);
        public void SetWindowIcon(string filePath) => _host.SetWindowIcon(filePath);
        public void SetCursorClipped(bool clipped) => _host.SetCursorClipped(clipped);
        public string GetClipboardText() => _host.GetClipboardText();
        public void SetClipboardText(string text) => _host.SetClipboardText(text);
        public IReadOnlyList<DisplayMonitorInfo> GetMonitors() => _host.GetMonitors();
        public void RecreateNativeWindow() => _host.RecreateNativeWindow();

        internal void RecreateRenderTarget() => _host.RecreateNativeWindow();

        public void SuspendLayout()
        {
        }

        public void ResumeLayout()
        {
        }

        public void Invalidate()
        {
        }

        public void SetLogicalClientSize(Size size)
        {
            ClientSize = new Size(
                Math.Max(1, (int)Math.Round(size.Width * WindowScale)),
                Math.Max(1, (int)Math.Round(size.Height * WindowScale)));
        }

        public void ApplyWindowScale()
        {
            Size logicalSize = DXControl.ActiveScene?.Size ?? Config.GameSize;
            RenderingPipelineManager.SetResolution(logicalSize);
            Program.InvalidateUiRenderCaches();
            Invalidate();
        }

        public void ApplyUIScale(float previousScale)
        {
            if (DXControl.ActiveScene is GameScene game)
                game.UIScaleChanged(previousScale);

            Program.InvalidateUiRenderCaches();
            Invalidate();
        }

        public static float GetMonitorScale(DisplayMonitorInfo monitor)
        {
            if (Config.FullScreen || Config.Borderless)
                return 1F;

            if (Config.WindowScalePercent is >= 100 and <= 300)
                return Config.WindowScalePercent / 100F;

            if (monitor == null)
                return 1F;

            TargetForm target = CEnvir.Target;
            if (target != null && monitor.Bounds.Contains(target.Position.X + target.ClientSize.Width / 2, target.Position.Y + target.ClientSize.Height / 2))
            {
                if (target.ContentScale > 0F)
                    return target.ContentScale;
            }

            return PlatformDpi.GetMonitorScale(monitor);
        }

        public void Center()
        {
            RenderingPipelineManager.CenterOnSelectedMonitor();
        }

        private MouseEventArgs ToLogicalMouseEventArgs(MouseEventArgs e)
        {
            Size logicalSize = DXControl.ActiveScene?.Size ?? Config.GameSize;
            Size clientSize = ClientSize;
            float scaleX = clientSize.Width > 0 ? logicalSize.Width / (float)clientSize.Width : 1F / WindowScale;
            float scaleY = clientSize.Height > 0 ? logicalSize.Height / (float)clientSize.Height : 1F / WindowScale;

            return new MouseEventArgs(
                e.Button,
                e.Clicks,
                (int)Math.Floor(e.X * scaleX),
                (int)Math.Floor(e.Y * scaleY),
                e.Delta);
        }

        private void OnHostDpiChanged(object sender, float scale)
        {
            if (!Config.FullScreen && !Config.Borderless)
                SetLogicalClientSize(DXControl.ActiveScene?.Size ?? Config.GameSize);

            Program.InvalidateUiRenderCaches();
        }

        private void OnHostActivated(object sender, EventArgs e)
        {
            DXSoundManager.SetWindowFocused(true);
        }

        private void OnHostDeactivated(object sender, EventArgs e)
        {
            DXSoundManager.SetWindowFocused(false);

            if (DXControl.FocusControl != null && (DXControl.FocusControl.IsMoving || DXControl.FocusControl.IsResizing))
                DXControl.FocusControl = null;

            if (GameScene.Game != null)
                GameScene.Game.MapControl.MapButtons = MouseButtons.None;

            CEnvir.Shift = false;
            CEnvir.Alt = false;
            CEnvir.Ctrl = false;
            _host.Cursor = Cursors.Default;
        }

        private void OnHostMouseMove(object sender, MouseEventArgs e)
        {
            _host.SetCursorClipped(Config.ClipMouse && _host.IsFocused);

            e = ToLogicalMouseEventArgs(e);
            if (DXControl.ActiveScene is GameScene game)
                e = game.ToUIMouseEventArgs(e);
            CEnvir.MouseLocation = e.Location;

            try
            {
                DXControl.ActiveScene?.OnMouseMove(e);
            }
            catch (Exception ex)
            {
                CEnvir.SaveException(ex);
            }
        }

        private void OnHostMouseDown(object sender, MouseEventArgs e)
        {
            if (GameScene.Game != null && e.Button == MouseButtons.Right &&
                (GameScene.Game.SelectedCell != null || GameScene.Game.CurrencyPickedUp != null))
            {
                GameScene.Game.SelectedCell = null;
                GameScene.Game.CurrencyPickedUp = null;
                return;
            }

            try
            {
                e = ToLogicalMouseEventArgs(e);
                if (DXControl.ActiveScene is GameScene game)
                    e = game.ToUIMouseEventArgs(e);
                DXControl.ActiveScene?.OnMouseDown(e);
            }
            catch (Exception ex)
            {
                CEnvir.SaveException(ex);
            }
        }

        private void OnHostMouseUp(object sender, MouseEventArgs e)
        {
            if (GameScene.Game != null)
                GameScene.Game.MapControl.MapButtons &= ~e.Button;

            try
            {
                e = ToLogicalMouseEventArgs(e);
                if (DXControl.ActiveScene is GameScene game)
                    e = game.ToUIMouseEventArgs(e);
                DXControl.ActiveScene?.OnMouseUp(e);
            }
            catch (Exception ex)
            {
                CEnvir.SaveException(ex);
            }
        }

        private void OnHostMouseClick(object sender, MouseEventArgs e)
        {
            try
            {
                e = ToLogicalMouseEventArgs(e);
                if (DXControl.ActiveScene is GameScene game)
                    e = game.ToUIMouseEventArgs(e);
                DXControl.ActiveScene?.OnMouseClick(e);
            }
            catch (Exception ex)
            {
                CEnvir.SaveException(ex);
            }
        }

        private void OnHostMouseDoubleClick(object sender, MouseEventArgs e)
        {
            try
            {
                e = ToLogicalMouseEventArgs(e);
                if (DXControl.ActiveScene is GameScene game)
                    e = game.ToUIMouseEventArgs(e);
                DXControl.ActiveScene?.OnMouseClick(e);
            }
            catch (Exception ex)
            {
                CEnvir.SaveException(ex);
            }
        }

        private void OnHostMouseWheel(object sender, MouseEventArgs e)
        {
            try
            {
                e = ToLogicalMouseEventArgs(e);
                if (DXControl.ActiveScene is GameScene game)
                    e = game.ToUIMouseEventArgs(e);
                DXControl.ActiveScene?.OnMouseWheel(e);
            }
            catch (Exception ex)
            {
                CEnvir.SaveException(ex);
            }
        }

        private void OnHostKeyDown(object sender, KeyEventArgs e)
        {
            CEnvir.Shift = e.Shift;
            CEnvir.Alt = e.Alt;
            CEnvir.Ctrl = e.Control;

            try
            {
                if (e.Alt && e.KeyCode == Keys.Enter)
                {
                    RenderingPipelineManager.ToggleFullScreen();
                    return;
                }

                DXTextBox activeTextBox = DXTextBox.ActiveTextBox;
                if (activeTextBox != null && activeTextBox.CanFocus() && activeTextBox.TextBox != null)
                {
                    activeTextBox.TextBox.HandleKeyDown(e);
                    if (e.Handled)
                        return;
                }

                DXControl.ActiveScene?.OnKeyDown(e);
                e.Handled = true;
            }
            catch (Exception ex)
            {
                CEnvir.SaveException(ex);
            }
        }

        private void OnHostKeyUp(object sender, KeyEventArgs e)
        {
            CEnvir.Shift = e.Shift;
            CEnvir.Alt = e.Alt;
            CEnvir.Ctrl = e.Control;

            if (e.KeyCode == Keys.Pause || e.KeyCode == Keys.PrintScreen)
                CreateScreenShot();

            try
            {
                DXTextBox activeTextBox = DXTextBox.ActiveTextBox;
                if (activeTextBox != null && activeTextBox.CanFocus() && activeTextBox.TextBox != null)
                {
                    activeTextBox.TextBox.HandleKeyUp(e);
                    if (e.Handled)
                        return;
                }

                DXControl.ActiveScene?.OnKeyUp(e);
                e.Handled = true;
            }
            catch (Exception ex)
            {
                CEnvir.SaveException(ex);
            }
        }

        private void OnHostKeyPress(object sender, KeyPressEventArgs e)
        {
            try
            {
                DXTextBox activeTextBox = DXTextBox.ActiveTextBox;
                if (activeTextBox != null && activeTextBox.CanFocus() && activeTextBox.TextBox != null)
                {
                    activeTextBox.TextBox.HandleKeyPress(e);
                    if (e.Handled)
                        return;
                }

                DXControl.ActiveScene?.OnKeyPress(e);
                e.Handled = true;
            }
            catch (Exception ex)
            {
                CEnvir.SaveException(ex);
            }
        }

        private void OnHostClosing(object sender, CancelEventArgs e)
        {
            try
            {
                if (GameScene.Game != null && !GameScene.Game.ExitBox.Exiting)
                {
                    GameScene.Game.ExitBox.Visible = true;
                    e.Cancel = true;
                }
            }
            catch
            {
            }
        }

        public static void CreateScreenShot()
        {
            string text = $"{string.Format(CEnvir.Language.ScreenshotDateFormat, CEnvir.Now.ToShortDateString())}{Environment.NewLine}";
            text += $"{string.Format(CEnvir.Language.ScreenshotTimeFormat, CEnvir.Now.TimeOfDay)}{Environment.NewLine}";
            if (GameScene.Game != null)
                text += $"{string.Format(CEnvir.Language.ScreenshotPlayerFormat, MapObject.User.Name)}{Environment.NewLine}";

            string path = Path.Combine(AppContext.BaseDirectory, "Screenshots");
            Directory.CreateDirectory(path);

            int count = Directory.GetFiles(path, "*.png").Length;
            string fileName = $"Image {count}.png";

            if (!RenderingPipelineManager.TryCaptureBackBuffer(out byte[] pixels, out Size size))
                size = CEnvir.Target?.ClientSize ?? Config.GameSize;

            using Font font = new(Config.FontName, CEnvir.FontSize(8F) * (CEnvir.Target?.TextRasterScale ?? 1F));
            SkiaTextRenderer.SaveScreenshotPng(pixels, size, text, font, Path.Combine(path, fileName));

            if (GameScene.Game != null)
                GameScene.Game.ReceiveChat(string.Format(CEnvir.Language.ScreenshotSaved, fileName), MessageType.System);
        }

        public void Dispose()
        {
            _host.Dispose();
        }
    }
}
