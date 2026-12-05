using System;
using System.Drawing;

namespace Shared.Rendering.UI
{
    [Flags]
    public enum FontStyle
    {
        Regular = 0,
        Bold = 1,
        Italic = 2,
        Underline = 4,
        Strikeout = 8
    }

    public enum GraphicsUnit
    {
        World = 0,
        Display = 1,
        Pixel = 2,
        Point = 3,
        Inch = 4,
        Document = 5,
        Millimeter = 6
    }

    public sealed class FontFamily : IEquatable<FontFamily>
    {
        public FontFamily(string name)
        {
            Name = string.IsNullOrWhiteSpace(name) ? "Tahoma" : name;
        }

        public string Name { get; }

        public bool Equals(FontFamily other) =>
            other != null && string.Equals(Name, other.Name, StringComparison.OrdinalIgnoreCase);

        public override bool Equals(object obj) => Equals(obj as FontFamily);

        public override int GetHashCode() => StringComparer.OrdinalIgnoreCase.GetHashCode(Name);

        public override string ToString() => Name;
    }

    public sealed class Font : IDisposable, IEquatable<Font>
    {
        public Font(string familyName, float emSize)
            : this(familyName, emSize, FontStyle.Regular, GraphicsUnit.Point)
        {
        }

        public Font(string familyName, float emSize, FontStyle style)
            : this(familyName, emSize, style, GraphicsUnit.Point)
        {
        }

        public Font(string familyName, float emSize, GraphicsUnit unit)
            : this(familyName, emSize, FontStyle.Regular, unit)
        {
        }

        public Font(string familyName, float emSize, FontStyle style, GraphicsUnit unit)
        {
            string resolvedName = string.IsNullOrWhiteSpace(familyName) ? "Tahoma" : familyName;
            FontFamily = new FontFamily(resolvedName);
            Name = resolvedName;
            Size = float.IsFinite(emSize) && emSize > 0F ? emSize : 8F;
            Style = style;
            Unit = unit;
        }

        public Font(FontFamily family, float emSize)
            : this(family?.Name, emSize, FontStyle.Regular, GraphicsUnit.Point)
        {
        }

        public Font(FontFamily family, float emSize, FontStyle style)
            : this(family?.Name, emSize, style, GraphicsUnit.Point)
        {
        }

        public Font(FontFamily family, float emSize, FontStyle style, GraphicsUnit unit, byte gdiCharSet = 1, bool gdiVerticalFont = false)
            : this(family?.Name, emSize, style, unit)
        {
        }

        public Font(Font prototype, FontStyle newStyle)
            : this(prototype?.Name, prototype?.Size ?? 8F, newStyle, prototype?.Unit ?? GraphicsUnit.Point)
        {
        }

        public FontFamily FontFamily { get; }
        public string Name { get; }
        public float Size { get; }
        public FontStyle Style { get; }
        public GraphicsUnit Unit { get; }

        public bool Bold => (Style & FontStyle.Bold) != 0;
        public bool Italic => (Style & FontStyle.Italic) != 0;
        public bool Underline => (Style & FontStyle.Underline) != 0;
        public bool Strikeout => (Style & FontStyle.Strikeout) != 0;

        public float SizeInPoints => Unit == GraphicsUnit.Pixel ? Size * 72F / 96F : Size;
        public float SizeInPixels => Unit == GraphicsUnit.Pixel ? Size : Size * 96F / 72F;

        public int Height => Math.Max(1, SkiaTextRenderer.GetLineHeight(this));

        public void Dispose()
        {
        }

        public bool Equals(Font other)
        {
            if (other is null)
                return false;
            if (ReferenceEquals(this, other))
                return true;

            return string.Equals(Name, other.Name, StringComparison.OrdinalIgnoreCase) &&
                   Math.Abs(Size - other.Size) < 0.0001F &&
                   Style == other.Style &&
                   Unit == other.Unit;
        }

        public override bool Equals(object obj) => Equals(obj as Font);

        public override int GetHashCode() =>
            HashCode.Combine(StringComparer.OrdinalIgnoreCase.GetHashCode(Name), Size, Style, Unit);

        public static bool operator ==(Font left, Font right) => Equals(left, right);
        public static bool operator !=(Font left, Font right) => !Equals(left, right);
    }

    [Flags]
    public enum TextFormatFlags
    {
        Default = 0,
        Top = 0,
        Left = 0,
        GlyphOverhangPadding = 0,
        HorizontalCenter = 1,
        Right = 2,
        VerticalCenter = 4,
        Bottom = 8,
        WordBreak = 16,
        SingleLine = 32,
        ExpandTabs = 64,
        NoClipping = 256,
        ExternalLeading = 512,
        NoPrefix = 2048,
        Internal = 4096,
        TextBoxControl = 8192,
        PathEllipsis = 16384,
        EndEllipsis = 32768,
        ModifyString = 65536,
        RightToLeft = 131072,
        WordEllipsis = 262144,
        NoFullWidthCharacterBreak = 524288,
        HidePrefix = 1048576,
        PrefixOnly = 2097152,
        PreserveGraphicsClipping = 16777216,
        PreserveGraphicsTranslateTransform = 33554432,
        NoPadding = 268435456,
        LeftAndRightPadding = 536870912
    }

    public struct CharacterRange : IEquatable<CharacterRange>
    {
        public int First;
        public int Length;

        public CharacterRange(int first, int length)
        {
            First = first;
            Length = length;
        }

        public bool Equals(CharacterRange other) => First == other.First && Length == other.Length;
        public override bool Equals(object obj) => obj is CharacterRange other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(First, Length);
        public static bool operator ==(CharacterRange left, CharacterRange right) => left.Equals(right);
        public static bool operator !=(CharacterRange left, CharacterRange right) => !left.Equals(right);
    }

    public enum BorderStyle
    {
        None = 0,
        FixedSingle = 1,
        Fixed3D = 2
    }

    public enum ScrollBars
    {
        None = 0,
        Horizontal = 1,
        Vertical = 2,
        Both = 3
    }

    [Flags]
    public enum MouseButtons
    {
        None = 0,
        Left = 0x00100000,
        Right = 0x00200000,
        Middle = 0x00400000,
        XButton1 = 0x00800000,
        XButton2 = 0x01000000
    }

    /// <summary>
    /// Platform-independent key codes matching System.Windows.Forms.Keys integer values
    /// so persisted KeyBindInfo records in ClientSettings.json / Users.db stay identical.
    /// </summary>
    [Flags]
    public enum Keys
    {
        Modifiers = -65536,
        None = 0,
        LButton = 1,
        RButton = 2,
        Cancel = 3,
        MButton = 4,
        XButton1 = 5,
        XButton2 = 6,
        Back = 8,
        Tab = 9,
        LineFeed = 10,
        Clear = 12,
        Return = 13,
        Enter = 13,
        ShiftKey = 16,
        ControlKey = 17,
        Menu = 18,
        Pause = 19,
        Capital = 20,
        CapsLock = 20,
        KanaMode = 21,
        HanguelMode = 21,
        HangulMode = 21,
        JunjaMode = 23,
        FinalMode = 24,
        HanjaMode = 25,
        KanjiMode = 25,
        Escape = 27,
        IMEConvert = 28,
        IMENonconvert = 29,
        IMEAccept = 30,
        IMEAcecept = 30,
        IMEModeChange = 31,
        Space = 32,
        Prior = 33,
        PageUp = 33,
        Next = 34,
        PageDown = 34,
        End = 35,
        Home = 36,
        Left = 37,
        Up = 38,
        Right = 39,
        Down = 40,
        Select = 41,
        Print = 42,
        Execute = 43,
        Snapshot = 44,
        PrintScreen = 44,
        Insert = 45,
        Delete = 46,
        Help = 47,
        D0 = 48,
        D1 = 49,
        D2 = 50,
        D3 = 51,
        D4 = 52,
        D5 = 53,
        D6 = 54,
        D7 = 55,
        D8 = 56,
        D9 = 57,
        A = 65,
        B = 66,
        C = 67,
        D = 68,
        E = 69,
        F = 70,
        G = 71,
        H = 72,
        I = 73,
        J = 74,
        K = 75,
        L = 76,
        M = 77,
        N = 78,
        O = 79,
        P = 80,
        Q = 81,
        R = 82,
        S = 83,
        T = 84,
        U = 85,
        V = 86,
        W = 87,
        X = 88,
        Y = 89,
        Z = 90,
        LWin = 91,
        RWin = 92,
        Apps = 93,
        Sleep = 95,
        NumPad0 = 96,
        NumPad1 = 97,
        NumPad2 = 98,
        NumPad3 = 99,
        NumPad4 = 100,
        NumPad5 = 101,
        NumPad6 = 102,
        NumPad7 = 103,
        NumPad8 = 104,
        NumPad9 = 105,
        Multiply = 106,
        Add = 107,
        Separator = 108,
        Subtract = 109,
        Decimal = 110,
        Divide = 111,
        F1 = 112,
        F2 = 113,
        F3 = 114,
        F4 = 115,
        F5 = 116,
        F6 = 117,
        F7 = 118,
        F8 = 119,
        F9 = 120,
        F10 = 121,
        F11 = 122,
        F12 = 123,
        F13 = 124,
        F14 = 125,
        F15 = 126,
        F16 = 127,
        F17 = 128,
        F18 = 129,
        F19 = 130,
        F20 = 131,
        F21 = 132,
        F22 = 133,
        F23 = 134,
        F24 = 135,
        NumLock = 144,
        Scroll = 145,
        LShiftKey = 160,
        RShiftKey = 161,
        LControlKey = 162,
        RControlKey = 163,
        LMenu = 164,
        RMenu = 165,
        BrowserBack = 166,
        BrowserForward = 167,
        BrowserRefresh = 168,
        BrowserStop = 169,
        BrowserSearch = 170,
        BrowserFavorites = 171,
        BrowserHome = 172,
        VolumeMute = 173,
        VolumeDown = 174,
        VolumeUp = 175,
        MediaNextTrack = 176,
        MediaPreviousTrack = 177,
        MediaStop = 178,
        MediaPlayPause = 179,
        LaunchMail = 180,
        SelectMedia = 181,
        LaunchApplication1 = 182,
        LaunchApplication2 = 183,
        OemSemicolon = 186,
        Oem1 = 186,
        Oemplus = 187,
        Oemcomma = 188,
        OemMinus = 189,
        OemPeriod = 190,
        OemQuestion = 191,
        Oem2 = 191,
        Oemtilde = 192,
        Oem3 = 192,
        OemOpenBrackets = 219,
        Oem4 = 219,
        OemPipe = 220,
        Oem5 = 220,
        OemCloseBrackets = 221,
        Oem6 = 221,
        OemQuotes = 222,
        Oem7 = 222,
        Oem8 = 223,
        OemBackslash = 226,
        Oem102 = 226,
        ProcessKey = 229,
        Packet = 231,
        Attn = 246,
        Crsel = 247,
        Exsel = 248,
        EraseEof = 249,
        Play = 250,
        Zoom = 251,
        NoName = 252,
        Pa1 = 253,
        OemClear = 254,
        KeyCode = 0xFFFF,
        Shift = 0x10000,
        Control = 0x20000,
        Alt = 0x40000
    }

    public class MouseEventArgs : EventArgs
    {
        public MouseEventArgs(MouseButtons button, int clicks, int x, int y, int delta)
        {
            Button = button;
            Clicks = clicks;
            X = x;
            Y = y;
            Delta = delta;
        }

        public MouseButtons Button { get; }
        public int Clicks { get; }
        public int X { get; }
        public int Y { get; }
        public int Delta { get; }
        public Point Location => new(X, Y);
    }

    public class KeyEventArgs : EventArgs
    {
        public KeyEventArgs(Keys keyData)
        {
            KeyData = keyData;
        }

        public Keys KeyData { get; }
        public Keys KeyCode => KeyData & Keys.KeyCode;
        public Keys Modifiers => KeyData & Keys.Modifiers;
        public int KeyValue => (int)(KeyData & Keys.KeyCode);
        public virtual bool Alt => (KeyData & Keys.Alt) == Keys.Alt;
        public bool Control => (KeyData & Keys.Control) == Keys.Control;
        public virtual bool Shift => (KeyData & Keys.Shift) == Keys.Shift;
        public bool Handled { get; set; }
        public bool SuppressKeyPress { get; set; }
    }

    public class KeyPressEventArgs : EventArgs
    {
        public KeyPressEventArgs(char keyChar)
        {
            KeyChar = keyChar;
        }

        public char KeyChar { get; set; }
        public bool Handled { get; set; }
    }

    public class PreviewKeyDownEventArgs : EventArgs
    {
        public PreviewKeyDownEventArgs(Keys keyData)
        {
            KeyData = keyData;
        }

        public Keys KeyData { get; }
        public Keys KeyCode => KeyData & Keys.KeyCode;
        public Keys Modifiers => KeyData & Keys.Modifiers;
        public bool Alt => (KeyData & Keys.Alt) == Keys.Alt;
        public bool Control => (KeyData & Keys.Control) == Keys.Control;
        public bool Shift => (KeyData & Keys.Shift) == Keys.Shift;
        public bool IsInputKey { get; set; }
    }

    public enum MirCursor
    {
        Default = 0,
        IBeam = 1,
        SizeNS = 2,
        SizeWE = 3,
        SizeNWSE = 4,
        SizeNESW = 5,
        Hand = 6
    }

    public static class Cursors
    {
        public static MirCursor Default => MirCursor.Default;
        public static MirCursor IBeam => MirCursor.IBeam;
        public static MirCursor SizeNS => MirCursor.SizeNS;
        public static MirCursor SizeWE => MirCursor.SizeWE;
        public static MirCursor SizeNWSE => MirCursor.SizeNWSE;
        public static MirCursor SizeNESW => MirCursor.SizeNESW;
        public static MirCursor Hand => MirCursor.Hand;
    }

    public static class Cursor
    {
        private static MirCursor _current = MirCursor.Default;
        private static Rectangle _clip = Rectangle.Empty;

        internal static Func<MirCursor> GetHostCursor { get; set; }
        internal static Action<MirCursor> SetHostCursor { get; set; }
        internal static Action<bool> SetHostClip { get; set; }

        public static MirCursor Current
        {
            get => GetHostCursor?.Invoke() ?? _current;
            set
            {
                _current = value;
                SetHostCursor?.Invoke(value);
            }
        }

        public static Rectangle Clip
        {
            get => _clip;
            set
            {
                _clip = value;
                SetHostClip?.Invoke(!value.IsEmpty);
            }
        }
    }

    public static class SystemInformation
    {
        public static int MouseWheelScrollDelta => 120;
        public static int DoubleClickTime => 500;
    }

    public static class Clipboard
    {
        private static string _fallbackText = string.Empty;

        internal static Func<string> HostGetter { get; set; }
        internal static Action<string> HostSetter { get; set; }

        public static bool ContainsText() => !string.IsNullOrEmpty(GetText());

        public static string GetText()
        {
            if (HostGetter != null)
            {
                try
                {
                    return HostGetter() ?? string.Empty;
                }
                catch
                {
                }
            }

            return _fallbackText;
        }

        public static void SetText(string text)
        {
            _fallbackText = text ?? string.Empty;

            if (HostSetter != null)
            {
                try
                {
                    HostSetter(_fallbackText);
                }
                catch
                {
                }
            }
        }
    }
}
