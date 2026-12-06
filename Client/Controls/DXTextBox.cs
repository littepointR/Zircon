using Client.Envir;
using Shared.Rendering;
using System;
using System.Collections.Generic;
using System.Drawing;

//Cleaned
namespace Client.Controls
{
    public class DXTextBox : DXControl
    {
        #region Static

        public static DXTextBox ActiveTextBox
        {
            get => _ActiveTextBox;
            set
            {
                if (_ActiveTextBox == value) return;

                var oldValue = _ActiveTextBox;
                _ActiveTextBox = value;

                oldValue?.OnDeactivated();
                _ActiveTextBox?.OnActivated();
            }
        }
        private static DXTextBox _ActiveTextBox;

        #endregion

        #region Properties

        public override Size Size
        {
            get => base.Size;
            set
            {
                if (TextBox != null && !TextBox.Multiline)
                    value.Height = Math.Max(1, (int)Math.Ceiling(TextBox.PreferredHeight / (CEnvir.Target?.TextRasterScale ?? 1F)));
                base.Size = value;
            }
        }

        #region Editable

        public bool Editable
        {
            get => _Editable;
            set
            {
                if (_Editable == value) return;

                bool oldValue = _Editable;
                _Editable = value;

                OnEditableChanged(oldValue, value);
            }
        }
        private bool _Editable;
        public event EventHandler<EventArgs> EditableChanged;
        public virtual void OnEditableChanged(bool oValue, bool nValue)
        {
            EditableChanged?.Invoke(this, EventArgs.Empty);

            CheckFocus();
        }

        #endregion

        #region Font

        public Font Font
        {
            get => _Font;
            set
            {
                if (_Font == value) return;

                Font oldValue = _Font;
                _Font = value;

                OnFontChanged(oldValue, value);
            }
        }
        private Font _Font;
        public event EventHandler<EventArgs> FontChanged;
        public virtual void OnFontChanged(Font oValue, Font nValue)
        {
            FontChanged?.Invoke(this, EventArgs.Empty);

            UpdateNativeFont();
            Size = Size;
        }

        #endregion

        #region KeepFocus

        public bool KeepFocus
        {
            get => _KeepFocus;
            set
            {
                if (_KeepFocus == value) return;

                bool oldValue = _KeepFocus;
                _KeepFocus = value;

                OnKeepFocusChanged(oldValue, value);
            }
        }
        private bool _KeepFocus;
        public event EventHandler<EventArgs> KeepFocusChanged;
        public virtual void OnKeepFocusChanged(bool oValue, bool nValue)
        {
            KeepFocusChanged?.Invoke(this, EventArgs.Empty);
        }

        #endregion

        #region MaxLength

        public int MaxLength
        {
            get => _MaxLength;
            set
            {
                if (_MaxLength == value) return;

                int oldValue = _MaxLength;
                _MaxLength = value;

                OnMaxLengthChanged(oldValue, value);
            }
        }
        private int _MaxLength;
        public event EventHandler<EventArgs> MaxLengthChanged;
        public virtual void OnMaxLengthChanged(int oValue, int nValue)
        {
            MaxLengthChanged?.Invoke(this, EventArgs.Empty);

            TextBox.MaxLength = MaxLength;
        }

        #endregion

        #region Password

        public bool Password
        {
            get => _Password;
            set
            {
                if (_Password == value) return;

                bool oldValue = _Password;
                _Password = value;

                OnPasswordChanged(oldValue, value);
            }
        }
        private bool _Password;
        public event EventHandler<EventArgs> PasswordChanged;
        public virtual void OnPasswordChanged(bool oValue, bool nValue)
        {
            PasswordChanged?.Invoke(this, EventArgs.Empty);

            TextBox.UseSystemPasswordChar = Password;
        }

        #endregion

        #region ReadOnly

        public bool ReadOnly
        {
            get => _ReadOnly;
            set
            {
                if (_ReadOnly == value) return;

                bool oldValue = _ReadOnly;
                _ReadOnly = value;

                OnReadOnlyChanged(oldValue, value);
            }
        }
        private bool _ReadOnly;
        public event EventHandler<EventArgs> ReadOnlyChanged;
        public virtual void OnReadOnlyChanged(bool oValue, bool nValue)
        {
            ReadOnlyChanged?.Invoke(this, EventArgs.Empty);
            TextBox.ReadOnly = ReadOnly;
        }

        #endregion

        #region TextBox

        public MirTextBox TextBox
        {
            get => _TextBox;
            private set
            {
                if (_TextBox == value) return;

                MirTextBox oldValue = _TextBox;
                _TextBox = value;

                OnTextBoxChanged(oldValue, value);
            }
        }
        private MirTextBox _TextBox;
        public event EventHandler<EventArgs> TextBoxChanged;
        public virtual void OnTextBoxChanged(MirTextBox oValue, MirTextBox nValue)
        {
            TextBoxChanged?.Invoke(this, EventArgs.Empty);
        }

        #endregion

        public override void OnBackColourChanged(Color oValue, Color nValue)
        {
            base.OnBackColourChanged(oValue, nValue);

            if (TextBox != null)
                TextBox.BackColor = BackColour;
        }
        public override void OnForeColourChanged(Color oValue, Color nValue)
        {
            base.OnForeColourChanged(oValue, nValue);

            if (TextBox == null) return;

            TextBox.ForeColor = ForeColour;
        }
        public override void OnDisplayAreaChanged(Rectangle oValue, Rectangle nValue)
        {
            base.OnDisplayAreaChanged(oValue, nValue);

            if (TextBox == null) return;

            SynchronizeNativeBounds();
        }
        public override void OnSizeChanged(Size oValue, Size nValue)
        {
            base.OnSizeChanged(oValue, nValue);

            if (TextBox == null) return;

            SynchronizeNativeBounds();
        }
        public override void OnIsVisibleChanged(bool oValue, bool nValue)
        {
            base.OnIsVisibleChanged(oValue, nValue);

            CheckFocus();
        }
        public override void OnIsEnabledChanged(bool oValue, bool nValue)
        {
            base.OnIsEnabledChanged(oValue, nValue);

            CheckFocus();
        }

        public MouseButtons Button;
        public DateTime ClickTime;

        public bool NeedFocus;
        #endregion

        public DXTextBox()
        {
            DrawTexture = true;

            TextBox = new MirTextBox(this)
            {
                Visible = false,
                BorderStyle = BorderStyle.None,
                AutoSize = false,
                Parent = CEnvir.Target,
                BackColor = Color.Black,
                ForeColor = Color.White,
            };

            Border = true;
            BorderColour = Constants.PrimaryColour;

            Font = new Font(Config.FontName, CEnvir.FontSize(10F));
            Editable = true;
        }

        #region Methods

        private RenderTexture _textBoxTextureHandle;
        private Font _nativeFont;
        private Font _nativeSourceFont;
        private float _nativeFontScale;
        private DateTime _lastBlinkUtc = DateTime.UtcNow;
        private bool _caretBlinkOn = true;
        private bool _isDraggingSelection;

        private void UpdateNativeFont()
        {
            if (TextBox == null || Font == null) return;
            float scale = CEnvir.Target?.TextRasterScale ?? 1F;
            if (_nativeSourceFont == Font && _nativeFontScale == scale) return;
            Font previous = _nativeFont;
            _nativeFont = RenderingPipelineManager.CreatePixelFont(Font, scale);
            _nativeSourceFont = Font;
            _nativeFontScale = scale;
            TextBox.Font = _nativeFont;
            previous?.Dispose();
        }

        private void SynchronizeNativeBounds()
        {
            if (TextBox == null) return;

            UpdateNativeFont();

            Size logicalSize = SceneLayoutSize;
            Size clientSize = CEnvir.Target?.ClientSize ?? logicalSize;

            float scaleX = logicalSize.Width > 0 && clientSize.Width > 0 ? clientSize.Width / (float)logicalSize.Width : 1F;
            float scaleY = logicalSize.Height > 0 && clientSize.Height > 0 ? clientSize.Height / (float)logicalSize.Height : 1F;

            int borderInset = Border ? Math.Max(1, (int)Math.Ceiling(BorderSize)) : 0;
            int left = (int)Math.Round(DisplayArea.Left * scaleX) + borderInset;
            int top = (int)Math.Round(DisplayArea.Top * scaleY) + borderInset;
            int right = (int)Math.Round(DisplayArea.Right * scaleX) - borderInset;
            int bottom = (int)Math.Round(DisplayArea.Bottom * scaleY) - borderInset;

            Rectangle bounds = Rectangle.FromLTRB(
                left,
                top,
                Math.Max(left + 1, right),
                Math.Max(top + 1, bottom));

            if (TextBox.Bounds != bounds)
                TextBox.Bounds = bounds;
        }

        private Point ToTextBoxLocalPoint(MouseEventArgs e)
        {
            Size logicalSize = SceneLayoutSize;
            Size clientSize = CEnvir.Target?.ClientSize ?? logicalSize;
            float scaleX = logicalSize.Width > 0 && clientSize.Width > 0 ? clientSize.Width / (float)logicalSize.Width : 1F;
            float scaleY = logicalSize.Height > 0 && clientSize.Height > 0 ? clientSize.Height / (float)logicalSize.Height : 1F;

            int x = (int)Math.Round(e.X * scaleX) - TextBox.Left;
            int y = (int)Math.Round(e.Y * scaleY) - TextBox.Top;
            return new Point(x, y);
        }

        protected override void CreateTexture()
        {
            SynchronizeNativeBounds();
            Size targetSize = new(Math.Max(1, TextBox.Width), Math.Max(1, TextBox.Height));

            if (!ControlTexture.IsValid || targetSize != TextureSize)
            {
                DisposeTexture();
                TextureSize = targetSize;
                _textBoxTextureHandle = RenderingPipelineManager.CreateTexture(TextureSize, RenderTextureFormat.A8R8G8B8, RenderTextureUsage.None, RenderTexturePool.Managed);

                ControlTexture = _textBoxTextureHandle;
                RenderingPipelineManager.RegisterControlCache(this);
            }

            bool showCaret = ActiveTextBox == this && Editable && !ReadOnly && _caretBlinkOn;
            using (TextureLock textureLock = RenderingPipelineManager.LockTexture(_textBoxTextureHandle, TextureLockMode.Discard))
            {
                SkiaTextRenderer.RenderTextBox(
                    textureLock,
                    TextureSize.Width,
                    TextureSize.Height,
                    TextBox.GetDisplayText(),
                    TextBox.Font ?? Font,
                    TextBox.ForeColor,
                    TextBox.BackColor,
                    TextBox.SelectionStart,
                    TextBox.SelectionLength,
                    TextBox.CaretIndex,
                    showCaret,
                    TextBox.Multiline,
                    TextBox.FirstVisibleLine,
                    TextBox.HorizontalScrollPx,
                    TextBox.SuggestionText);
            }

            TextureValid = true;
            ExpireTime = CEnvir.Now + Config.CacheDuration;
        }

        public override void DisposeTexture()
        {
            if (_textBoxTextureHandle.IsValid)
            {
                RenderingPipelineManager.ReleaseTexture(_textBoxTextureHandle);
                _textBoxTextureHandle = default;
            }

            base.DisposeTexture();
        }

        public virtual void OnActivated()
        {
            TextBox.Visible = Editable;
            _caretBlinkOn = true;
            _lastBlinkUtc = DateTime.UtcNow;
            SynchronizeNativeBounds();

            if (CEnvir.Target != null && TextBox.Visible)
                CEnvir.Target.ActiveControl = TextBox;

            TextBox.RaiseGotFocus();
            TextureValid = false;
            InvalidateParentChildCache();
        }

        public virtual void OnDeactivated()
        {
            TextBox.Visible = false;
            _caretBlinkOn = false;
            SynchronizeNativeBounds();

            if (CEnvir.Target != null && ReferenceEquals(CEnvir.Target.ActiveControl, TextBox))
                CEnvir.Target.ActiveControl = null;

            TextBox.RaiseLostFocus();
            TextureValid = false;
            InvalidateParentChildCache();
        }

        public override void OnMouseEnter()
        {
            base.OnMouseEnter();

            if (CEnvir.Target != null && IsEnabled && Editable)
                SetHoverCursor(Cursors.IBeam);
        }

        public override void OnMouseLeave()
        {
            base.OnMouseLeave();

            if (!IsResolvingHoverCursor && CEnvir.Target != null)
                CEnvir.Target.Cursor = Cursors.Default;
        }

        protected internal override void UpdateDisplayArea()
        {
            Rectangle area = new Rectangle(Location, Size);

            if (Parent != null)
                area.Offset(Parent.DisplayArea.Location);

            DisplayArea = area;
        }

        public override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);

            if (CanFocus() && ActiveTextBox != this)
                ActiveTextBox = this;

            Point local = ToTextBoxLocalPoint(e);
            if (e.Button == MouseButtons.Left)
                _isDraggingSelection = true;

            TextBox.HandleMouseDown(e, local);
            ResetCaretBlink();
        }

        public override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);

            Point local = ToTextBoxLocalPoint(e);
            TextBox.HandleMouseMove(e, local, _isDraggingSelection && e.Button.HasFlag(MouseButtons.Left));
        }

        public override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);

            if (e.Button == MouseButtons.Left)
                _isDraggingSelection = false;

            Point local = ToTextBoxLocalPoint(e);
            TextBox.HandleMouseUp(e, local);
        }

        public override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            TextBox.HandleMouseWheel(e);
        }

        public void ResetCaretBlink()
        {
            _caretBlinkOn = true;
            _lastBlinkUtc = DateTime.UtcNow;
            TextureValid = false;
            InvalidateParentChildCache();
        }

        public bool CanFocus()
        {
            return IsVisible && Editable && IsEnabled;
        }

        public void SetFocus()
        {
            if (!CanFocus())
                NeedFocus = true;
            else
            {
                ActiveTextBox = this;
                TextBox.SelectAll();
                ResetCaretBlink();
            }
        }

        public void CheckFocus()
        {
            if (TextBox == null) return;

            if (CanFocus())
            {
                if (!NeedFocus) return;

                NeedFocus = false;
                SetFocus();
            }
            else if (ActiveTextBox == this)
                ActiveTextBox = null;
        }

        protected override void DrawControl()
        {
            SynchronizeNativeBounds();
            if (!DrawTexture)
                return;

            if (ActiveTextBox == this && Editable && !ReadOnly)
            {
                DateTime utcNow = DateTime.UtcNow;
                if ((utcNow - _lastBlinkUtc).TotalMilliseconds >= 500)
                {
                    _lastBlinkUtc = utcNow;
                    _caretBlinkOn = !_caretBlinkOn;
                    TextureValid = false;
                }
            }

            if (!TextureValid)
                CreateTexture();

            float oldOpacity = RenderingPipelineManager.GetOpacity();
            float effectiveOpacity = ActiveTextBox == this ? Math.Max(Opacity, 0.95F) : Opacity;
            RenderingPipelineManager.SetOpacity(effectiveOpacity);

            Rectangle clipped = Rectangle.Intersect(DisplayArea, ClipArea);
            if (clipped.Width > 0 && clipped.Height > 0 && DisplayArea.Width > 0 && DisplayArea.Height > 0)
            {
                float sx = TextureSize.Width / (float)DisplayArea.Width;
                float sy = TextureSize.Height / (float)DisplayArea.Height;
                Rectangle source = Rectangle.FromLTRB(
                    Math.Clamp((int)Math.Round((clipped.Left - DisplayArea.Left) * sx), 0, TextureSize.Width),
                    Math.Clamp((int)Math.Round((clipped.Top - DisplayArea.Top) * sy), 0, TextureSize.Height),
                    Math.Clamp((int)Math.Round((clipped.Right - DisplayArea.Left) * sx), 0, TextureSize.Width),
                    Math.Clamp((int)Math.Round((clipped.Bottom - DisplayArea.Top) * sy), 0, TextureSize.Height));
                RenderingPipelineManager.DrawDpiText(ControlTexture, source, clipped, DisplayArea.Location, false,
                    IsEnabled ? Color.White : Color.FromArgb(75, 75, 75));
            }

            RenderingPipelineManager.SetOpacity(oldOpacity);

            ExpireTime = CEnvir.Now + Config.CacheDuration;
        }
        #endregion

        #region IDisposable
        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);

            if (disposing)
            {
                _Editable = false;
                _Font?.Dispose();
                _Font = null;
                _KeepFocus = false;
                _MaxLength = 0;
                _Password = false;
                _ReadOnly = false;

                if (_TextBox != null)
                {
                    if (!_TextBox.IsDisposed)
                        _TextBox.Dispose();
                    _TextBox = null;
                }
                _nativeFont?.Dispose();
                _nativeFont = null;
                _nativeSourceFont = null;

                Button = MouseButtons.None;
                ClickTime = DateTime.MinValue;
                NeedFocus = false;

                EditableChanged = null;
                FontChanged = null;
                KeepFocusChanged = null;
                MaxLengthChanged = null;
                PasswordChanged = null;
                ReadOnlyChanged = null;
                TextBoxChanged = null;
            }

            if (_ActiveTextBox == this) _ActiveTextBox = null;
        }
        #endregion

        public class MirTextBox : IDisposable
        {
            #region Properties
            public DXTextBox Owner;
            private string _suggestionText = string.Empty;
            private string _text = string.Empty;
            private int _selectionAnchor;
            private int _caretIndex;
            private int _firstVisibleLine;
            private int _horizontalScrollPx;
            private int _maxLength;
            private bool _multiline;
            private bool _readOnly;
            private bool _useSystemPasswordChar;
            private char _passwordChar;
            private Rectangle _bounds = new(0, 0, 100, 16);
            private Font _font;
            private Color _backColor = Color.Black;
            private Color _foreColor = Color.White;
            private bool _visible;
            #endregion

            public MirTextBox(DXTextBox owner)
            {
                Owner = owner;
            }

            public IntPtr Handle => IntPtr.Zero;
            public object Parent { get; set; }
            public BorderStyle BorderStyle { get; set; }
            public bool AutoSize { get; set; }
            public bool AcceptsReturn { get; set; }
            public bool AcceptsTab { get; set; }
            public bool WordWrap { get; set; } = true;
            public bool IsDisposed { get; private set; }

            internal string SuggestionText => _suggestionText;
            internal int CaretIndex => _caretIndex;
            public int FirstVisibleLine => _firstVisibleLine;
            internal int HorizontalScrollPx => _horizontalScrollPx;

            public bool Visible
            {
                get => _visible;
                set => _visible = value;
            }

            public Color BackColor
            {
                get => _backColor;
                set
                {
                    if (_backColor == value) return;
                    _backColor = value;
                    Invalidate();
                }
            }

            public Color ForeColor
            {
                get => _foreColor;
                set
                {
                    if (_foreColor == value) return;
                    _foreColor = value;
                    Invalidate();
                }
            }

            public Font Font
            {
                get => _font ?? Owner?.Font;
                set
                {
                    if (_font == value) return;
                    _font = value;
                    Invalidate();
                }
            }

            public Rectangle Bounds
            {
                get => _bounds;
                set
                {
                    if (_bounds == value) return;
                    bool sizeChanged = _bounds.Size != value.Size;
                    _bounds = value;
                    if (sizeChanged)
                    {
                        SizeChanged?.Invoke(this, EventArgs.Empty);
                        if (Owner != null)
                            Owner.TextureValid = false;
                    }
                }
            }

            public Point Location
            {
                get => _bounds.Location;
                set => Bounds = new Rectangle(value, _bounds.Size);
            }

            public Size Size
            {
                get => _bounds.Size;
                set => Bounds = new Rectangle(_bounds.Location, value);
            }

            public int Left => _bounds.Left;
            public int Top => _bounds.Top;
            public int Width => _bounds.Width;
            public int Height => _bounds.Height;

            public int PreferredHeight
            {
                get
                {
                    Font effective = Font ?? Owner?.Font;
                    int lineH = SkiaTextRenderer.GetLineHeight(effective);
                    return Math.Max(14, lineH + 4);
                }
            }

            public int MaxLength
            {
                get => _maxLength;
                set
                {
                    _maxLength = Math.Max(0, value);
                    if (_maxLength > 0 && _text.Length > _maxLength)
                        SetTextCore(_text.Substring(0, _maxLength), Math.Min(_caretIndex, _maxLength), Math.Min(_caretIndex, _maxLength));
                }
            }

            public bool Multiline
            {
                get => _multiline;
                set
                {
                    if (_multiline == value) return;
                    _multiline = value;
                    Invalidate();
                }
            }

            public bool ReadOnly
            {
                get => _readOnly;
                set
                {
                    if (_readOnly == value) return;
                    _readOnly = value;
                    Invalidate();
                }
            }

            public bool UseSystemPasswordChar
            {
                get => _useSystemPasswordChar;
                set
                {
                    if (_useSystemPasswordChar == value) return;
                    _useSystemPasswordChar = value;
                    Invalidate();
                }
            }

            public char PasswordChar
            {
                get => _passwordChar;
                set
                {
                    if (_passwordChar == value) return;
                    _passwordChar = value;
                    Invalidate();
                }
            }

            public string Text
            {
                get => _text;
                set
                {
                    string normalized = value ?? string.Empty;
                    if (_maxLength > 0 && normalized.Length > _maxLength)
                        normalized = normalized.Substring(0, _maxLength);

                    if (_text == normalized)
                        return;

                    int endPos = normalized.Length;
                    SetTextCore(normalized, endPos, endPos);
                }
            }

            public int TextLength => _text.Length;

            public int SelectionStart
            {
                get => Math.Min(_selectionAnchor, _caretIndex);
                set
                {
                    int clamped = Math.Clamp(value, 0, _text.Length);
                    _selectionAnchor = clamped;
                    _caretIndex = clamped;
                    EnsureCaretVisible();
                    Invalidate();
                }
            }

            public int SelectionLength
            {
                get => Math.Abs(_caretIndex - _selectionAnchor);
                set
                {
                    int start = SelectionStart;
                    int len = Math.Clamp(value, 0, _text.Length - start);
                    _selectionAnchor = start;
                    _caretIndex = start + len;
                    EnsureCaretVisible();
                    Invalidate();
                }
            }

            public string SelectedText => SelectionLength > 0 ? _text.Substring(SelectionStart, SelectionLength) : string.Empty;

            public string[] Lines => _text.Replace("\r\n", "\n").Split('\n');

            public event EventHandler TextChanged;
            public event EventHandler<KeyEventArgs> KeyDown;
            public event EventHandler<KeyEventArgs> KeyUp;
            public event EventHandler<KeyPressEventArgs> KeyPress;
            public event EventHandler<PreviewKeyDownEventArgs> PreviewKeyDown;
            public event EventHandler<MouseEventArgs> MouseDown;
            public event EventHandler<MouseEventArgs> MouseMove;
            public event EventHandler<MouseEventArgs> MouseUp;
            public event EventHandler<MouseEventArgs> MouseClick;
            public event EventHandler<MouseEventArgs> MouseWheel;
            public event EventHandler GotFocus;
            public event EventHandler LostFocus;
            public event EventHandler SizeChanged;

            #region Methods

            internal void RaiseGotFocus() => GotFocus?.Invoke(this, EventArgs.Empty);
            internal void RaiseLostFocus() => LostFocus?.Invoke(this, EventArgs.Empty);

            internal string GetDisplayText()
            {
                if (_useSystemPasswordChar || _passwordChar != '\0')
                {
                    char mask = _passwordChar != '\0' ? _passwordChar : '●';
                    return new string(mask, _text.Length);
                }

                return _text;
            }

            public void Invalidate()
            {
                if (Owner == null) return;
                Owner.TextureValid = false;
                Owner.InvalidateParentChildCache();
            }

            public void SetSuggestion(string value)
            {
                value ??= string.Empty;
                if (_suggestionText == value) return;

                _suggestionText = value;
                Invalidate();
            }

            public void Focus()
            {
                if (Owner != null)
                    Owner.SetFocus();
            }

            public void SelectAll()
            {
                _selectionAnchor = 0;
                _caretIndex = _text.Length;
                EnsureCaretVisible();
                Invalidate();
            }

            public void Select(int start, int length)
            {
                int clampedStart = Math.Clamp(start, 0, _text.Length);
                int clampedLen = Math.Clamp(length, 0, _text.Length - clampedStart);
                _selectionAnchor = clampedStart;
                _caretIndex = clampedStart + clampedLen;
                EnsureCaretVisible();
                Invalidate();
            }

            public void Clear() => Text = string.Empty;

            public void AppendText(string value)
            {
                if (string.IsNullOrEmpty(value))
                    return;

                string next = _text + value;
                if (_maxLength > 0 && next.Length > _maxLength)
                    next = next.Substring(0, _maxLength);
                SetTextCore(next, next.Length, next.Length);
            }

            public int GetLineFromCharIndex(int index)
            {
                string display = GetDisplayText();
                int clamped = Math.Clamp(index, 0, display.Length);
                Font effective = Font ?? Owner?.Font;
                float wrapWidth = _multiline ? Math.Max(1F, Width - 4F) : float.MaxValue;
                List<SkiaTextRenderer.WrappedLineInfo> lines = SkiaTextRenderer.LayoutLines(
                    display,
                    effective,
                    wrapWidth,
                    _multiline ? TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix : TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);

                for (int i = 0; i < lines.Count; i++)
                {
                    SkiaTextRenderer.WrappedLineInfo info = lines[i];
                    if (clamped <= info.StartIndex + info.Length)
                        return i;
                }

                return Math.Max(0, lines.Count - 1);
            }

            public void ScrollLines(int deltaLines)
            {
                if (!_multiline)
                    return;

                int totalLines = GetTotalLineCount();
                int visibleLines = Math.Max(1, Height / Math.Max(1, SkiaTextRenderer.GetLineHeight(Font ?? Owner?.Font)));
                int maxFirst = Math.Max(0, totalLines - visibleLines);
                int next = Math.Clamp(_firstVisibleLine + deltaLines, 0, maxFirst);
                if (next == _firstVisibleLine)
                    return;

                _firstVisibleLine = next;
                Invalidate();
            }

            public void NextTextBox()
            {
                if (Owner?.Parent == null) return;

                DXTextBox next = null;
                bool found = false;

                foreach (DXControl control in Owner.Parent.Controls)
                {
                    if (control is not DXTextBox tb) continue;

                    if (!found)
                    {
                        if (control == Owner)
                            found = true;
                        else if (next == null && tb.CanFocus())
                            next = tb;

                        continue;
                    }

                    if (tb.CanFocus())
                    {
                        next = tb;
                        break;
                    }
                }

                next?.SetFocus();
            }

            public void PreviousTextBox()
            {
                if (Owner?.Parent == null) return;

                DXTextBox previous = null;
                bool found = false;

                for (int i = Owner.Parent.Controls.Count - 1; i >= 0; i--)
                {
                    DXControl control = Owner.Parent.Controls[i];
                    if (control is not DXTextBox tb) continue;

                    if (!found)
                    {
                        if (control == Owner)
                            found = true;
                        else if (previous == null && tb.CanFocus())
                            previous = tb;

                        continue;
                    }

                    if (tb.CanFocus())
                    {
                        previous = tb;
                        break;
                    }
                }

                previous?.SetFocus();
            }

            public void HandleMouseDown(MouseEventArgs e, Point localPoint)
            {
                MouseDown?.Invoke(this, e);

                if (e.Button == MouseButtons.Left)
                {
                    int hit = SkiaTextRenderer.HitTestIndex(GetDisplayText(), Font ?? Owner?.Font, Width, _multiline, _firstVisibleLine, _horizontalScrollPx, localPoint);
                    if (CEnvir.Shift)
                    {
                        _caretIndex = hit;
                    }
                    else
                    {
                        _selectionAnchor = hit;
                        _caretIndex = hit;
                    }

                    EnsureCaretVisible();
                    Invalidate();
                }
            }

            public void HandleMouseMove(MouseEventArgs e, Point localPoint, bool draggingSelection)
            {
                MouseMove?.Invoke(this, e);

                if (draggingSelection)
                {
                    int hit = SkiaTextRenderer.HitTestIndex(GetDisplayText(), Font ?? Owner?.Font, Width, _multiline, _firstVisibleLine, _horizontalScrollPx, localPoint);
                    if (hit != _caretIndex)
                    {
                        _caretIndex = hit;
                        EnsureCaretVisible();
                        Invalidate();
                    }
                }
            }

            public void HandleMouseUp(MouseEventArgs e, Point localPoint)
            {
                MouseUp?.Invoke(this, e);
                MouseClick?.Invoke(this, e);

                if (Owner == null) return;

                if (e.Button == Owner.Button && Owner.ClickTime.AddMilliseconds(SystemInformation.DoubleClickTime) >= CEnvir.Now)
                {
                    SelectAll();
                }
                else
                {
                    Owner.Button = e.Button;
                    Owner.ClickTime = CEnvir.Now;
                }
            }

            public void HandleMouseWheel(MouseEventArgs e)
            {
                MouseWheel?.Invoke(this, e);
            }

            public void HandleKeyDown(KeyEventArgs e)
            {
                PreviewKeyDownEventArgs previewArgs = new(e.KeyData);
                if (e.KeyCode == Keys.Tab && AcceptsTab)
                    previewArgs.IsInputKey = true;

                PreviewKeyDown?.Invoke(this, previewArgs);

                if (e.KeyCode == Keys.Tab && !AcceptsTab && !previewArgs.IsInputKey && Owner?.Parent != null)
                {
                    if (e.Shift)
                        PreviousTextBox();
                    else
                        NextTextBox();

                    e.Handled = true;
                    return;
                }

                KeyDown?.Invoke(this, e);
                if (e.Handled)
                    return;

                bool handled = ProcessNavigationAndShortcut(e);
                if (handled)
                    e.Handled = true;

                if (Owner == null) return;

                switch (e.KeyCode)
                {
                    case Keys.F1:
                    case Keys.F2:
                    case Keys.F3:
                    case Keys.F4:
                    case Keys.F5:
                    case Keys.F6:
                    case Keys.F7:
                    case Keys.F8:
                    case Keys.F9:
                    case Keys.F10:
                    case Keys.F11:
                    case Keys.F12:
                    case Keys.Tab:
                    case Keys.Escape:
                        ActiveScene?.OnKeyDown(e);
                        break;
                }
            }

            public void HandleKeyUp(KeyEventArgs e)
            {
                KeyUp?.Invoke(this, e);

                if (Owner == null) return;

                if (!string.IsNullOrEmpty(_suggestionText))
                    Invalidate();

                switch (e.KeyCode)
                {
                    case Keys.F1:
                    case Keys.F2:
                    case Keys.F3:
                    case Keys.F4:
                    case Keys.F5:
                    case Keys.F6:
                    case Keys.F7:
                    case Keys.F8:
                    case Keys.F9:
                    case Keys.F10:
                    case Keys.F11:
                    case Keys.F12:
                    case Keys.Tab:
                    case Keys.Escape:
                        ActiveScene?.OnKeyUp(e);
                        break;
                }
            }

            public void HandleKeyPress(KeyPressEventArgs e)
            {
                KeyPress?.Invoke(this, e);
                if (e.Handled || _readOnly)
                {
                    e.Handled = true;
                    return;
                }

                if (e.KeyChar == '\r' || e.KeyChar == '\n')
                {
                    if (_multiline && AcceptsReturn)
                        ReplaceSelection("\r\n");

                    e.Handled = true;
                    return;
                }

                if (e.KeyChar == '\t')
                {
                    if (AcceptsTab)
                        ReplaceSelection("\t");

                    e.Handled = true;
                    return;
                }

                if (e.KeyChar == '\b' || char.IsControl(e.KeyChar))
                {
                    e.Handled = true;
                    return;
                }

                ReplaceSelection(e.KeyChar.ToString());
                e.Handled = true;
            }

            private bool ProcessNavigationAndShortcut(KeyEventArgs e)
            {
                if (e.Control && !e.Alt)
                {
                    switch (e.KeyCode)
                    {
                        case Keys.A:
                            SelectAll();
                            return true;
                        case Keys.C:
                            if (!_useSystemPasswordChar && _passwordChar == '\0' && SelectionLength > 0)
                                Clipboard.SetText(SelectedText);
                            return true;
                        case Keys.X:
                            if (!_useSystemPasswordChar && _passwordChar == '\0' && !_readOnly && SelectionLength > 0)
                            {
                                Clipboard.SetText(SelectedText);
                                ReplaceSelection(string.Empty);
                            }
                            return true;
                        case Keys.V:
                            if (!_readOnly)
                            {
                                string paste = Clipboard.GetText();
                                if (!string.IsNullOrEmpty(paste))
                                {
                                    if (!_multiline)
                                        paste = paste.Replace("\r", string.Empty).Replace("\n", string.Empty);

                                    ReplaceSelection(paste);
                                }
                            }
                            return true;
                    }
                }

                switch (e.KeyCode)
                {
                    case Keys.Left:
                        MoveCaret(e.Control ? FindWordBoundaryLeft(_caretIndex) : Math.Max(0, _caretIndex - 1), e.Shift);
                        return true;
                    case Keys.Right:
                        MoveCaret(e.Control ? FindWordBoundaryRight(_caretIndex) : Math.Min(_text.Length, _caretIndex + 1), e.Shift);
                        return true;
                    case Keys.Home:
                        MoveCaret(e.Control ? 0 : FindLineStart(_caretIndex), e.Shift);
                        return true;
                    case Keys.End:
                        MoveCaret(e.Control ? _text.Length : FindLineEnd(_caretIndex), e.Shift);
                        return true;
                    case Keys.Up when _multiline:
                        MoveCaretVertical(-1, e.Shift);
                        return true;
                    case Keys.Down when _multiline:
                        MoveCaretVertical(1, e.Shift);
                        return true;
                    case Keys.Back:
                        if (!_readOnly)
                        {
                            if (SelectionLength > 0)
                                ReplaceSelection(string.Empty);
                            else if (_caretIndex > 0)
                            {
                                int removeStart = _caretIndex > 1 && _text[_caretIndex - 1] == '\n' && _text[_caretIndex - 2] == '\r'
                                    ? _caretIndex - 2
                                    : _caretIndex - 1;
                                string next = _text.Remove(removeStart, _caretIndex - removeStart);
                                SetTextCore(next, removeStart, removeStart);
                            }
                        }
                        return true;
                    case Keys.Delete:
                        if (!_readOnly)
                        {
                            if (SelectionLength > 0)
                                ReplaceSelection(string.Empty);
                            else if (_caretIndex < _text.Length)
                            {
                                int delLen = _caretIndex + 1 < _text.Length && _text[_caretIndex] == '\r' && _text[_caretIndex + 1] == '\n'
                                    ? 2
                                    : 1;
                                string next = _text.Remove(_caretIndex, delLen);
                                SetTextCore(next, _caretIndex, _caretIndex);
                            }
                        }
                        return true;
                    case Keys.Return:
                        if (_multiline && AcceptsReturn && !_readOnly)
                        {
                            ReplaceSelection("\r\n");
                            return true;
                        }

                        // Single-line Enter emits KeyPress('\r') for login/chat/search submit handlers.
                        KeyPressEventArgs kp = new('\r');
                        HandleKeyPress(kp);
                        return kp.Handled;
                    case Keys.Tab when AcceptsTab && !_readOnly:
                        ReplaceSelection("\t");
                        return true;
                }

                return false;
            }

            private void MoveCaret(int newIndex, bool extendSelection)
            {
                _caretIndex = Math.Clamp(newIndex, 0, _text.Length);
                if (!extendSelection)
                    _selectionAnchor = _caretIndex;

                EnsureCaretVisible();
                Owner?.ResetCaretBlink();
                Invalidate();
            }

            private void MoveCaretVertical(int lineDelta, bool extendSelection)
            {
                int currentLine = GetLineFromCharIndex(_caretIndex);
                string display = GetDisplayText();
                Font effective = Font ?? Owner?.Font;
                List<SkiaTextRenderer.WrappedLineInfo> lines = SkiaTextRenderer.LayoutLines(
                    display,
                    effective,
                    Math.Max(1F, Width - 4F),
                    TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);

                if (lines.Count == 0)
                    return;

                int targetLine = Math.Clamp(currentLine + lineDelta, 0, lines.Count - 1);
                int col = Math.Max(0, _caretIndex - lines[currentLine].StartIndex);
                int newCaret = Math.Min(lines[targetLine].StartIndex + col, lines[targetLine].StartIndex + lines[targetLine].Length);
                MoveCaret(newCaret, extendSelection);
            }

            private int FindLineStart(int pos)
            {
                int prevNl = pos > 0 ? _text.LastIndexOf('\n', pos - 1) : -1;
                return prevNl >= 0 ? prevNl + 1 : 0;
            }

            private int FindLineEnd(int pos)
            {
                int nextNl = _text.IndexOf('\n', pos);
                if (nextNl < 0)
                    return _text.Length;

                return nextNl > 0 && _text[nextNl - 1] == '\r' ? nextNl - 1 : nextNl;
            }

            private int FindWordBoundaryLeft(int pos)
            {
                int i = Math.Max(0, pos - 1);
                while (i > 0 && char.IsWhiteSpace(_text[i])) i--;
                while (i > 0 && !char.IsWhiteSpace(_text[i - 1])) i--;
                return i;
            }

            private int FindWordBoundaryRight(int pos)
            {
                int i = Math.Min(_text.Length, pos);
                while (i < _text.Length && !char.IsWhiteSpace(_text[i])) i++;
                while (i < _text.Length && char.IsWhiteSpace(_text[i])) i++;
                return i;
            }

            private void ReplaceSelection(string insertion)
            {
                insertion ??= string.Empty;
                int start = SelectionStart;
                int len = SelectionLength;

                if (_maxLength > 0)
                {
                    int available = Math.Max(0, _maxLength - (_text.Length - len));
                    if (insertion.Length > available)
                        insertion = insertion.Substring(0, available);
                }

                string next = _text.Remove(start, len).Insert(start, insertion);
                int newCaret = start + insertion.Length;
                SetTextCore(next, newCaret, newCaret);
            }

            private void SetTextCore(string newText, int newAnchor, int newCaret)
            {
                bool changed = _text != newText;
                _text = newText;
                _selectionAnchor = Math.Clamp(newAnchor, 0, _text.Length);
                _caretIndex = Math.Clamp(newCaret, 0, _text.Length);
                EnsureCaretVisible();

                if (changed)
                    TextChanged?.Invoke(this, EventArgs.Empty);

                Owner?.ResetCaretBlink();
                Invalidate();
            }

            private int GetTotalLineCount()
            {
                string display = GetDisplayText();
                Font effective = Font ?? Owner?.Font;
                float wrapWidth = _multiline ? Math.Max(1F, Width - 4F) : float.MaxValue;
                return Math.Max(1, SkiaTextRenderer.LayoutLines(
                    display,
                    effective,
                    wrapWidth,
                    _multiline ? TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix : TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix).Count);
            }

            private void EnsureCaretVisible()
            {
                Font effective = Font ?? Owner?.Font;
                if (_multiline)
                {
                    int line = GetLineFromCharIndex(_caretIndex);
                    int visibleLines = Math.Max(1, Height / Math.Max(1, SkiaTextRenderer.GetLineHeight(effective)));
                    if (line < _firstVisibleLine)
                        _firstVisibleLine = line;
                    else if (line >= _firstVisibleLine + visibleLines)
                        _firstVisibleLine = line - visibleLines + 1;
                    _horizontalScrollPx = 0;
                    return;
                }

                _firstVisibleLine = 0;
                int visibleWidth = Math.Max(10, Width - 6);
                string display = GetDisplayText();
                int prefixLen = Math.Clamp(_caretIndex, 0, display.Length);
                int caretPx = (int)Math.Ceiling(SkiaTextRenderer.MeasureWidth(display.Substring(0, prefixLen), effective));
                if (caretPx < _horizontalScrollPx)
                    _horizontalScrollPx = Math.Max(0, caretPx - 8);
                else if (caretPx > _horizontalScrollPx + visibleWidth)
                    _horizontalScrollPx = Math.Max(0, caretPx - visibleWidth);
            }

            #endregion

            #region IDisposable

            public void Dispose()
            {
                if (IsDisposed) return;
                IsDisposed = true;
                _suggestionText = null;
                Owner = null;
                TextChanged = null;
                KeyDown = null;
                KeyUp = null;
                KeyPress = null;
                PreviewKeyDown = null;
                MouseDown = null;
                MouseMove = null;
                MouseUp = null;
                MouseClick = null;
                MouseWheel = null;
                GotFocus = null;
                LostFocus = null;
                SizeChanged = null;
            }

            #endregion
        }
    }
}
