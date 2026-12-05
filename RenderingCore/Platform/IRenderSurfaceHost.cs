using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using Silk.NET.Core.Contexts;

namespace Shared.Rendering
{
    public interface IRenderSurfaceHost : IDisposable
    {
        IntPtr NativeWin32Handle { get; }
        IVkSurface VkSurface { get; }

        Size ClientSize { get; set; }
        Size FramebufferSize { get; }
        Point Position { get; set; }
        Rectangle Bounds { get; set; }

        string Title { get; set; }
        bool ShowInTaskbar { get; set; }
        bool IsVisible { get; set; }
        bool IsBorderless { get; set; }
        bool IsFullScreen { get; set; }
        bool TopMost { get; set; }
        bool IsFocused { get; }
        bool IsDisposed { get; }
        float ContentScale { get; }
        MirCursor Cursor { get; set; }

        void EnsureCreated();
        void Show();
        void Close();
        void PumpEvents();
        void RunLoop(Action onShown, Action onTick);
        void RecreateNativeWindow();
        void SetWindowIcon(string filePath);
        void SetCursorClipped(bool clipped);
        string GetClipboardText();
        void SetClipboardText(string text);
        IReadOnlyList<DisplayMonitorInfo> GetMonitors();

        event EventHandler Activated;
        event EventHandler Deactivated;
        event EventHandler<CancelEventArgs> Closing;
        event EventHandler<Size> Resized;
        event EventHandler<float> DpiChanged;
        event EventHandler<MouseEventArgs> MouseMove;
        event EventHandler<MouseEventArgs> MouseDown;
        event EventHandler<MouseEventArgs> MouseUp;
        event EventHandler<MouseEventArgs> MouseClick;
        event EventHandler<MouseEventArgs> MouseDoubleClick;
        event EventHandler<MouseEventArgs> MouseWheel;
        event EventHandler<KeyEventArgs> KeyDown;
        event EventHandler<KeyEventArgs> KeyUp;
        event EventHandler<KeyPressEventArgs> KeyPress;
    }
}
