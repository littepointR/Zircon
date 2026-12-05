using Client.Envir;
using System;
using System.Drawing;

namespace Client.Controls
{
    public class DXLabel : DXControl
    {
        #region Static
        public static Size GetSize(string text, Font font, bool outline, int paddingBottom = 0)
        {
            if (string.IsNullOrEmpty(text))
            {
                return Size.Empty;
            }

            Size tempSize = RenderingPipelineManager.MeasureText(text, font);

            // Measure the same pixel font used by the scaled label texture so
            // fractional-DPI hinting cannot clip an automatically sized label.
            float scale = CEnvir.Target?.TextRasterScale ?? 1F;
            if (scale > 1F)
            {
                using Font rasterFont = RenderingPipelineManager.CreatePixelFont(font, scale);
                Size rasterSize = RenderingPipelineManager.MeasureText(text, rasterFont);
                tempSize.Width = Math.Max(tempSize.Width, (int)Math.Ceiling(rasterSize.Width / scale));
                tempSize.Height = Math.Max(tempSize.Height, (int)Math.Ceiling(rasterSize.Height / scale));
            }

            if (outline && tempSize.Width > 0 && tempSize.Height > 0)
            {
                tempSize.Width += 2;
                tempSize.Height += 2;
            }

            tempSize.Height += paddingBottom;

            return tempSize;
        }
        public static Size GetHeight(DXLabel label, int width)
        {
            Size tempSize = RenderingPipelineManager.MeasureText(label.Text, label.Font, new Size(width, 2000), label.DrawFormat);
            float scale = CEnvir.Target?.TextRasterScale ?? 1F;
            if (scale > 1F)
            {
                using Font rasterFont = RenderingPipelineManager.CreatePixelFont(label.Font, scale);
                Size rasterSize = RenderingPipelineManager.MeasureText(label.Text, rasterFont,
                    new Size(Math.Max(1, (int)Math.Ceiling(width * scale)),
                        Math.Max(1, (int)Math.Ceiling(2000 * scale))), label.DrawFormat);
                // Wrapping must follow the font actually drawn; the logical font can
                // wrap earlier and incorrectly reserve an empty extra line.
                tempSize = new Size((int)Math.Ceiling(rasterSize.Width / scale),
                    (int)Math.Ceiling(rasterSize.Height / scale));
            }

            if (label.Outline && tempSize.Width > 0 && tempSize.Height > 0)
            {
                tempSize.Width += 2;
                tempSize.Height += 2;
            }

            return tempSize;
        }
        #endregion

        #region Properties

        // Text runs in a scrolling block must snap relative to that block, so
        // rounding the scroll offset cannot change the spacing between runs.
        public DXControl TextAlignmentRoot
        {
            get => _TextAlignmentRoot;
            set
            {
                if (_TextAlignmentRoot == value) return;
                _TextAlignmentRoot = value;
                InvalidateParentChildCache();
            }
        }
        private DXControl _TextAlignmentRoot;

        #region AutoSize

        public bool AutoSize
        {
            get => _AutoSize;
            set
            {
                if (_AutoSize == value) return;

                bool oldValue = _AutoSize;
                _AutoSize = value;

                OnAutoSizeChanged(oldValue, value);
            }
        }
        private bool _AutoSize;
        public event EventHandler<EventArgs> AutoSizeChanged;
        public virtual void OnAutoSizeChanged(bool oValue, bool nValue)
        {
            TextureValid = false;
            CreateSize();

            AutoSizeChanged?.Invoke(this, EventArgs.Empty);
        }

        #endregion

        #region DrawFormat

        public TextFormatFlags DrawFormat
        {
            get => _DrawFormat;
            set
            {
                if (_DrawFormat == value) return;

                TextFormatFlags oldValue = _DrawFormat;
                _DrawFormat = value;

                OnDrawFormatChanged(oldValue, value);
            }
        }
        private TextFormatFlags _DrawFormat;
        public event EventHandler<EventArgs> DrawFormatChanged;
        public virtual void OnDrawFormatChanged(TextFormatFlags oValue, TextFormatFlags nValue)
        {
            TextureValid = false;

            DrawFormatChanged?.Invoke(this, EventArgs.Empty);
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

            TextureValid = false;
            CreateSize();
        }

        #endregion

        #region Outline

        public bool Outline
        {
            get => _Outline;
            set
            {
                if (_Outline == value) return;

                bool oldValue = _Outline;
                _Outline = value;

                OnOutlineChanged(oldValue, value);
            }
        }
        private bool _Outline;
        public event EventHandler<EventArgs> OutlineChanged;
        public virtual void OnOutlineChanged(bool oValue, bool nValue)
        {
            TextureValid = false;
            CreateSize();

            OutlineChanged?.Invoke(this, EventArgs.Empty);
        }

        #endregion

        #region DropShadow

        public bool DropShadow
        {
            get => _DropShadow;
            set
            {
                if (_DropShadow == value) return;

                bool oldValue = _DropShadow;
                _DropShadow = value;

                OnDropShadowChanged(oldValue, value);
            }
        }
        private bool _DropShadow;
        public event EventHandler<EventArgs> DropShadowChanged;
        public virtual void OnDropShadowChanged(bool oValue, bool nValue)
        {
            TextureValid = false;
            CreateSize();

            DropShadowChanged?.Invoke(this, EventArgs.Empty);
        }

        #endregion

        #region Gradient

        public bool Gradient
        {
            get => _Gradient;
            set
            {
                if (_Gradient == value) return;

                bool oldValue = _Gradient;
                _Gradient = value;

                OnGradientChanged(oldValue, value);
            }
        }
        private bool _Gradient;
        public event EventHandler<EventArgs> GradientChanged;
        public virtual void OnGradientChanged(bool oValue, bool nValue)
        {
            TextureValid = false;

            GradientChanged?.Invoke(this, EventArgs.Empty);
        }

        public Color GradientTopColour
        {
            get => _GradientTopColour;
            set
            {
                if (_GradientTopColour == value) return;

                Color oldValue = _GradientTopColour;
                _GradientTopColour = value;

                OnGradientTopColourChanged(oldValue, value);
            }
        }
        private Color _GradientTopColour;
        public event EventHandler<EventArgs> GradientTopColourChanged;
        public virtual void OnGradientTopColourChanged(Color oValue, Color nValue)
        {
            TextureValid = false;

            GradientTopColourChanged?.Invoke(this, EventArgs.Empty);
        }

        public Color GradientBottomColour
        {
            get => _GradientBottomColour;
            set
            {
                if (_GradientBottomColour == value) return;

                Color oldValue = _GradientBottomColour;
                _GradientBottomColour = value;

                OnGradientBottomColourChanged(oldValue, value);
            }
        }
        private Color _GradientBottomColour;
        public event EventHandler<EventArgs> GradientBottomColourChanged;
        public virtual void OnGradientBottomColourChanged(Color oValue, Color nValue)
        {
            TextureValid = false;

            GradientBottomColourChanged?.Invoke(this, EventArgs.Empty);
        }

        #endregion

        #region AlignRight

        public bool AlignRight
        {
            get => _AlignRight;
            set
            {
                if (_AlignRight == value) return;

                _AlignRight = value;
                TextureValid = false;
            }
        }
        private bool _AlignRight;

        #endregion

        #region SeparateBackground

        public bool SeparateBackground
        {
            get => _SeparateBackground;
            set
            {
                if (_SeparateBackground == value) return;

                bool oldValue = _SeparateBackground;
                _SeparateBackground = value;

                OnSeparateBackgroundChanged(oldValue, value);
            }
        }
        private bool _SeparateBackground;
        public event EventHandler<EventArgs> SeparateBackgroundChanged;
        public virtual void OnSeparateBackgroundChanged(bool oValue, bool nValue)
        {
            TextureValid = false;

            SeparateBackgroundChanged?.Invoke(this, EventArgs.Empty);
        }

        #endregion

        #region LabelStyle

        public DXLabelStyle LabelStyle
        {
            get => _LabelStyle;
            set
            {
                if (_LabelStyle == value) return;

                DXLabelStyle oldValue = _LabelStyle;
                _LabelStyle = value;

                OnLabelStyleChanged(oldValue, value);
            }
        }
        private DXLabelStyle _LabelStyle;
        public event EventHandler<EventArgs> LabelStyleChanged;
        public virtual void OnLabelStyleChanged(DXLabelStyle oValue, DXLabelStyle nValue)
        {
            UpdateLabelStyle();

            LabelStyleChanged?.Invoke(this, EventArgs.Empty);
        }

        #endregion

        #region OutlineColour

        public Color OutlineColour
        {
            get => _OutlineColour;
            set
            {
                if (_OutlineColour == value) return;

                Color oldValue = _OutlineColour;
                _OutlineColour = value;

                OnOutlineColourChanged(oldValue, value);
            }
        }
        private Color _OutlineColour;
        public event EventHandler<EventArgs> OutlineColourChanged;
        public virtual void OnOutlineColourChanged(Color oValue, Color nValue)
        {
            TextureValid = false;

            OutlineColourChanged?.Invoke(this, EventArgs.Empty);
        }

        #endregion


        #region PaddingBottom

        public int PaddingBottom
        {
            get => _PaddingBottom;
            set
            {
                if (_PaddingBottom == value) return;

                int oldValue = _PaddingBottom;
                _PaddingBottom = value;

                OnPaddingBottomChanged(oldValue, value);
            }
        }
        private int _PaddingBottom;
        public event EventHandler<EventArgs> PaddingBottomChanged;
        public virtual void OnPaddingBottomChanged(int oValue, int nValue)
        {
            TextureValid = false;
            CreateSize();

            PaddingBottomChanged?.Invoke(this, EventArgs.Empty);
        }

        #endregion


        public override void OnTextChanged(string oValue, string nValue)
        {
            base.OnTextChanged(oValue, nValue);

            TextureValid = false;
            CreateSize();
        }
        public override void OnForeColourChanged(Color oValue, Color nValue)
        {
            base.OnForeColourChanged(oValue, nValue);

            TextureValid = false;
        }
        #endregion

        public DXLabel()
        {
            BackColour = Color.Empty;
            DrawTexture = true;
            AutoSize = true;
            Font = new Font(Config.FontName, CEnvir.FontSize(8F));
            DrawFormat = TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix;

            Outline = true;
            ForeColour = Constants.PrimaryColour;
            OutlineColour = Color.Black;
            GradientTopColour = Color.Empty;
            GradientBottomColour = Color.Empty;
        }

        #region Methods
        private void CreateSize()
        {
            if (!AutoSize) return;

            Size = GetSize(Text, Font, Outline, PaddingBottom);
        }

        private void UpdateLabelStyle()
        {
            switch (LabelStyle)
            {
                case DXLabelStyle.GoldTitle:
                    Outline = true;
                    OutlineColour = Color.Black;
                    Gradient = true;
                    GradientTopColour = Color.FromArgb(255, 226, 113);
                    GradientBottomColour = Color.FromArgb(226, 171, 55);
                    break;
                case DXLabelStyle.BlueTitle:
                    Outline = true;
                    OutlineColour = Color.Black;
                    Gradient = true;
                    GradientTopColour = Color.FromArgb(245, 248, 255);
                    GradientBottomColour = Color.FromArgb(151, 184, 255);
                    break;
                default:
                    Gradient = false;
                    GradientTopColour = Color.Empty;
                    GradientBottomColour = Color.Empty;
                    break;
            }
        }

        private RenderTexture _labelTextureHandle;
        private float _rasterScale;
        private float RasterScale => CEnvir.Target?.TextRasterScale ?? 1F;

        protected override void CreateTexture()
        {
            float textureScale = RasterScale;

            // Auto-sized bounds must be measured for the same raster scale as the texture.
            // Reusing bounds measured at another fractional scale can clip hinted glyphs.
            if (_rasterScale != textureScale && AutoSize)
                CreateSize();

            _rasterScale = textureScale;
            using Font rasterFont = RenderingPipelineManager.CreatePixelFont(Font, textureScale);
            int width = Math.Max(1, (int)Math.Ceiling(DisplayArea.Width * textureScale));
            int height = Math.Max(1, (int)Math.Ceiling(DisplayArea.Height * textureScale));
            Size requiredTextureSize = new Size(width, height);

            if (!ControlTexture.IsValid || requiredTextureSize != TextureSize)
            {
                DisposeTexture();
                TextureSize = requiredTextureSize;
                _labelTextureHandle = RenderingPipelineManager.CreateTexture(TextureSize, RenderTextureFormat.A8R8G8B8, RenderTextureUsage.None, RenderTexturePool.Managed);

                ControlTexture = _labelTextureHandle;
                RenderingPipelineManager.RegisterControlCache(this);
            }

            using (TextureLock textureLock = RenderingPipelineManager.LockTexture(_labelTextureHandle, TextureLockMode.Discard))
            {
                int outlineOffset = Math.Max(1, (int)Math.Floor(textureScale));
                Color effectiveBackColour = SeparateBackground ? Color.Transparent : BackColour;

                SkiaTextRenderer.RenderLabel(
                    textureLock,
                    width,
                    height,
                    Text,
                    rasterFont,
                    DrawFormat,
                    ForeColour,
                    OutlineColour,
                    effectiveBackColour,
                    Outline,
                    Gradient,
                    GradientTopColour,
                    GradientBottomColour,
                    AlignRight,
                    outlineOffset);
            }
            TextureValid = true;
            ExpireTime = CEnvir.Now + Config.CacheDuration;
        }

        public override void DisposeTexture()
        {
            if (_labelTextureHandle.IsValid)
            {
                RenderingPipelineManager.ReleaseTexture(_labelTextureHandle);
                _labelTextureHandle = default;
            }

            base.DisposeTexture();
        }
        protected override void DrawControl()
        {
            if (!DrawTexture)
            {
                return;
            }

            if (!TextureValid || _rasterScale != RasterScale)
            {
                CreateTexture();
            }

            float oldOpacity = RenderingPipelineManager.GetOpacity();

            RenderingPipelineManager.SetOpacity(Opacity);

            Rectangle clippedArea = Rectangle.Intersect(ClipArea, DisplayArea);
            if (clippedArea.Width > 0 && clippedArea.Height > 0)
            {
                Color colour = IsEnabled ? Color.White : Color.FromArgb(75, 75, 75);

                if (SeparateBackground && BackColour.A > 0)
                {
                    Color background = Color.FromArgb(
                        BackColour.A,
                        BackColour.R * colour.R / 255,
                        BackColour.G * colour.G / 255,
                        BackColour.B * colour.B / 255);

                    RenderingPipelineManager.FillRectangle(clippedArea, background, alignToBorder: Border);
                }

                // Use the same nearest physical-pixel boundary as the destination alignment.
                // Mixing floor/ceiling here with a rounded destination shifts the first
                // partially clipped line by one source pixel at fractional DPI scales.
                int sourceLeft = (int)Math.Round((clippedArea.Left - DisplayArea.Left) * _rasterScale);
                int sourceTop = (int)Math.Round((clippedArea.Top - DisplayArea.Top) * _rasterScale);
                int sourceRight = (int)Math.Round((clippedArea.Right - DisplayArea.Left) * _rasterScale);
                int sourceBottom = (int)Math.Round((clippedArea.Bottom - DisplayArea.Top) * _rasterScale);
                Rectangle source = Rectangle.FromLTRB(sourceLeft, sourceTop, Math.Min(TextureSize.Width, sourceRight), Math.Min(TextureSize.Height, sourceBottom));

                // Keep every label in a movable UI subtree on the same physical-pixel grid.
                DXControl alignmentRoot = TextAlignmentRoot;
                if (alignmentRoot == null)
                {
                    alignmentRoot = this;
                    while (alignmentRoot.Parent != null && alignmentRoot.Parent != ActiveScene)
                        alignmentRoot = alignmentRoot.Parent;
                }

                Point alignmentOrigin = alignmentRoot.DisplayArea.Location;
                RenderingPipelineManager.DrawDpiText(ControlTexture, source, clippedArea, alignmentOrigin, AlignRight,
                    colour);
            }

            RenderingPipelineManager.SetOpacity(oldOpacity);

            ExpireTime = CEnvir.Now + Config.CacheDuration;
        }

        internal void DrawTextureTo(RectangleF destination)
        {
            if (!DrawTexture) return;

            if (!TextureValid)
                CreateTexture();

            if (!ControlTexture.IsValid || TextureSize.Width <= 0 || TextureSize.Height <= 0)
                return;

            RenderingPipelineManager.DrawTexture(ControlTexture, new Rectangle(Point.Empty, TextureSize), destination, IsEnabled ? Color.White : Color.FromArgb(75, 75, 75));

            ExpireTime = CEnvir.Now + Config.CacheDuration;
        }
        #endregion

        #region IDisposable
        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);

            if (disposing)
            {
                _AutoSize = false;
                _DrawFormat = TextFormatFlags.Default;
                _Font?.Dispose();
                _Font = null;
                _Outline = false;
                _AlignRight = false;
                _TextAlignmentRoot = null;
                _SeparateBackground = false;
                _Gradient = false;
                _LabelStyle = DXLabelStyle.None;
                _GradientTopColour = Color.Empty;
                _GradientBottomColour = Color.Empty;
                _OutlineColour = Color.Empty;

                AutoSizeChanged = null;
                DrawFormatChanged = null;
                FontChanged = null;
                OutlineChanged = null;
                SeparateBackgroundChanged = null;
                GradientChanged = null;
                LabelStyleChanged = null;
                GradientTopColourChanged = null;
                GradientBottomColourChanged = null;
                OutlineColourChanged = null;
            }
        }
        #endregion
    }

    public enum DXLabelStyle
    {
        None,
        GoldTitle,
        BlueTitle
    }
}
