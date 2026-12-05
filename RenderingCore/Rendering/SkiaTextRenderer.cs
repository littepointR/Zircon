using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using SkiaSharp;

namespace Shared.Rendering
{
    public static class SkiaTextRenderer
    {
        private static readonly string[] PreferredFallbackLanguages = { "zh-CN", "zh-Hans", "en" };
        private static readonly ConcurrentDictionary<(string Family, FontStyle Style), SKTypeface> TypefaceCache = new();
        private static readonly ConcurrentDictionary<(string Family, FontStyle Style, int Codepoint), SKTypeface> FallbackTypefaceCache = new();

        public readonly record struct WrappedLineInfo(int StartIndex, int Length, string Text);

        private readonly record struct TextSegment(string Text, SKTypeface Typeface, float Width);

        public static SKTypeface GetTypeface(string familyName, FontStyle style)
        {
            string normalizedFamily = string.IsNullOrWhiteSpace(familyName) ? "Tahoma" : familyName;
            FontStyle normalizedStyle = style & (FontStyle.Bold | FontStyle.Italic);

            return TypefaceCache.GetOrAdd((normalizedFamily, normalizedStyle), static key =>
            {
                SKFontStyleWeight weight = (key.Style & FontStyle.Bold) != 0
                    ? SKFontStyleWeight.Bold
                    : SKFontStyleWeight.Normal;
                SKFontStyleSlant slant = (key.Style & FontStyle.Italic) != 0
                    ? SKFontStyleSlant.Italic
                    : SKFontStyleSlant.Upright;

                SKTypeface tf = SKTypeface.FromFamilyName(key.Family, weight, SKFontStyleWidth.Normal, slant);
                return tf ?? SKTypeface.Default;
            });
        }

        private static SKTypeface ResolveTypefaceForCodepoint(string familyName, FontStyle style, SKTypeface primary, int codepoint)
        {
            if (codepoint <= 0x1F)
                return primary;

            using (SKFont probe = new(primary, 12F))
            {
                if (probe.ContainsGlyph(codepoint))
                    return primary;
            }

            return FallbackTypefaceCache.GetOrAdd((familyName ?? string.Empty, style, codepoint), static key =>
            {
                SKFontStyleWeight weight = (key.Style & FontStyle.Bold) != 0
                    ? SKFontStyleWeight.Bold
                    : SKFontStyleWeight.Normal;
                SKFontStyleSlant slant = (key.Style & FontStyle.Italic) != 0
                    ? SKFontStyleSlant.Italic
                    : SKFontStyleSlant.Upright;

                SKTypeface matched = SKFontManager.Default.MatchCharacter(
                    key.Family,
                    weight,
                    SKFontStyleWidth.Normal,
                    slant,
                    PreferredFallbackLanguages,
                    key.Codepoint);

                return matched ?? GetTypeface(key.Family, key.Style);
            });
        }

        private static SKFont CreateSkFont(SKTypeface typeface, float pixelSize)
        {
            return new SKFont(typeface, Math.Max(1F, pixelSize))
            {
                Edging = SKFontEdging.Antialias,
                Hinting = SKFontHinting.Slight,
                Subpixel = true
            };
        }

        public static int GetLineHeight(Font font)
        {
            if (font == null)
                return 14;

            SKTypeface typeface = GetTypeface(font.Name, font.Style);
            using SKFont skFont = CreateSkFont(typeface, font.SizeInPixels);
            skFont.GetFontMetrics(out SKFontMetrics metrics);
            float rawHeight = -metrics.Ascent + metrics.Descent + Math.Max(0F, metrics.Leading);
            return Math.Max(1, (int)Math.Ceiling(rawHeight));
        }

        private static string PrepareText(string text, TextFormatFlags flags)
        {
            if (string.IsNullOrEmpty(text))
                return string.Empty;

            if (!flags.HasFlag(TextFormatFlags.NoPrefix) && text.IndexOf('&') >= 0)
            {
                StringBuilder sb = new(text.Length);
                for (int i = 0; i < text.Length; i++)
                {
                    if (text[i] == '&')
                    {
                        if (i + 1 < text.Length && text[i + 1] == '&')
                        {
                            sb.Append('&');
                            i++;
                        }
                        continue;
                    }

                    sb.Append(text[i]);
                }

                text = sb.ToString();
            }

            if (flags.HasFlag(TextFormatFlags.ExpandTabs) && text.IndexOf('\t') >= 0)
                text = text.Replace("\t", "    ");

            return text;
        }

        private static float MeasureRunWidth(string run, Font font, SKTypeface primary)
        {
            if (string.IsNullOrEmpty(run))
                return 0F;

            float pixelSize = font.SizeInPixels;
            using (SKFont primaryFont = CreateSkFont(primary, pixelSize))
            {
                if (primaryFont.ContainsGlyphs(run))
                    return primaryFont.MeasureText(run);
            }

            float width = 0F;
            foreach (TextSegment seg in SegmentByTypeface(run, font, primary))
                width += seg.Width;
            return width;
        }

        private static List<TextSegment> SegmentByTypeface(string line, Font font, SKTypeface primary)
        {
            List<TextSegment> segments = new();
            if (string.IsNullOrEmpty(line))
                return segments;

            float pixelSize = font.SizeInPixels;
            using (SKFont primaryFont = CreateSkFont(primary, pixelSize))
            {
                if (primaryFont.ContainsGlyphs(line))
                {
                    segments.Add(new TextSegment(line, primary, primaryFont.MeasureText(line)));
                    return segments;
                }
            }

            SKTypeface currentTf = null;
            int runStart = 0;
            int index = 0;

            while (index < line.Length)
            {
                int charLen = char.IsHighSurrogate(line[index]) && index + 1 < line.Length && char.IsLowSurrogate(line[index + 1]) ? 2 : 1;
                int codepoint = charLen == 2 ? char.ConvertToUtf32(line, index) : line[index];
                SKTypeface tf = ResolveTypefaceForCodepoint(font.Name, font.Style, primary, codepoint);

                if (currentTf == null)
                {
                    currentTf = tf;
                }
                else if (!ReferenceEquals(tf, currentTf))
                {
                    string chunk = line.Substring(runStart, index - runStart);
                    using SKFont skFont = CreateSkFont(currentTf, pixelSize);
                    segments.Add(new TextSegment(chunk, currentTf, skFont.MeasureText(chunk)));
                    runStart = index;
                    currentTf = tf;
                }

                index += charLen;
            }

            if (runStart < line.Length && currentTf != null)
            {
                string tail = line.Substring(runStart);
                using SKFont skFont = CreateSkFont(currentTf, pixelSize);
                segments.Add(new TextSegment(tail, currentTf, skFont.MeasureText(tail)));
            }

            return segments;
        }

        public static List<WrappedLineInfo> LayoutLines(string text, Font font, float maxWidth, TextFormatFlags flags)
        {
            List<WrappedLineInfo> lines = new();
            if (text == null)
                return lines;

            if (text.Length == 0)
            {
                lines.Add(new WrappedLineInfo(0, 0, string.Empty));
                return lines;
            }

            SKTypeface primary = GetTypeface(font.Name, font.Style);
            bool singleLine = flags.HasFlag(TextFormatFlags.SingleLine);
            bool wordBreak = !singleLine && flags.HasFlag(TextFormatFlags.WordBreak) && maxWidth > 0 && maxWidth < 1000000F;

            int pos = 0;
            while (pos <= text.Length)
            {
                int newline = text.IndexOf('\n', pos);
                int rawEnd = newline >= 0 ? newline : text.Length;
                int cleanEnd = rawEnd;
                if (cleanEnd > pos && text[cleanEnd - 1] == '\r')
                    cleanEnd--;

                int paraLen = cleanEnd - pos;
                if (!wordBreak || paraLen == 0)
                {
                    lines.Add(new WrappedLineInfo(pos, paraLen, text.Substring(pos, paraLen)));
                }
                else
                {
                    WrapParagraph(text, pos, cleanEnd, font, primary, maxWidth, lines);
                }

                if (newline < 0)
                    break;

                pos = newline + 1;
                if (pos == text.Length)
                {
                    lines.Add(new WrappedLineInfo(pos, 0, string.Empty));
                    break;
                }
            }

            return lines;
        }

        private static void WrapParagraph(string source, int start, int end, Font font, SKTypeface primary, float maxWidth, List<WrappedLineInfo> output)
        {
            int lineStart = start;
            while (lineStart < end)
            {
                float fullWidth = MeasureRunWidth(source.Substring(lineStart, end - lineStart), font, primary);
                if (fullWidth <= maxWidth)
                {
                    output.Add(new WrappedLineInfo(lineStart, end - lineStart, source.Substring(lineStart, end - lineStart)));
                    break;
                }

                // Binary search the longest prefix that fits within maxWidth.
                int low = lineStart + 1;
                int high = end;
                int bestFit = lineStart + 1;

                while (low <= high)
                {
                    int mid = low + (high - low) / 2;
                    if (mid > lineStart + 1 && mid < end && char.IsLowSurrogate(source[mid]))
                        mid--;

                    float w = MeasureRunWidth(source.Substring(lineStart, mid - lineStart), font, primary);
                    if (w <= maxWidth)
                    {
                        bestFit = mid;
                        low = mid + 1;
                    }
                    else
                    {
                        high = mid - 1;
                    }
                }

                int breakAt = bestFit;
                if (breakAt < end)
                {
                    // Prefer breaking at whitespace or after CJK punctuation/ideograph boundaries.
                    int lastBreak = -1;
                    for (int i = breakAt; i > lineStart; i--)
                    {
                        char c = source[i - 1];
                        if (char.IsWhiteSpace(c))
                        {
                            lastBreak = i;
                            break;
                        }

                        if (IsCjkOrIdeograph(c) && i < end)
                        {
                            lastBreak = i;
                            break;
                        }
                    }

                    if (lastBreak > lineStart)
                        breakAt = lastBreak;
                }

                if (breakAt <= lineStart)
                    breakAt = Math.Min(end, lineStart + 1);

                int visibleLen = breakAt - lineStart;
                // Trim single breaking space at wrap edge visually while keeping indices contiguous.
                string lineText = source.Substring(lineStart, visibleLen).TrimEnd(' ');
                output.Add(new WrappedLineInfo(lineStart, visibleLen, lineText));
                lineStart = breakAt;
                while (lineStart < end && source[lineStart] == ' ' && lineStart == breakAt)
                {
                    // Consume leading space left over after wrapping on whitespace.
                    lineStart++;
                    break;
                }
            }
        }

        private static bool IsCjkOrIdeograph(char ch) =>
            ch >= 0x2E80 && (ch <= 0x9FFF || (ch >= 0xF900 && ch <= 0xFAFF) || (ch >= 0xFE30 && ch <= 0xFE4F) || (ch >= 0xFF00 && ch <= 0xFFEF));

        public static Size MeasureText(string text, Font font) =>
            MeasureText(text, font, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.Default);

        public static Size MeasureText(string text, Font font, Size proposedSize, TextFormatFlags flags)
        {
            if (string.IsNullOrEmpty(text) || font == null)
                return Size.Empty;

            string prepared = PrepareText(text, flags);
            if (prepared.Length == 0)
                return Size.Empty;

            SKTypeface primary = GetTypeface(font.Name, font.Style);
            float lineHeight = GetLineHeight(font);
            float maxWidth = proposedSize.Width > 0 ? proposedSize.Width : float.MaxValue;
            float overhangPadding = flags.HasFlag(TextFormatFlags.NoPadding) ? 0F : Math.Max(2F, font.SizeInPixels * 0.2F);
            float wrapWidth = maxWidth < 1000000F ? Math.Max(1F, maxWidth - overhangPadding) : float.MaxValue;

            List<WrappedLineInfo> lines = LayoutLines(prepared, font, wrapWidth, flags);
            if (lines.Count == 0)
                return Size.Empty;

            float widest = 0F;
            foreach (WrappedLineInfo line in lines)
            {
                float w = MeasureRunWidth(line.Text, font, primary);
                if (w > widest)
                    widest = w;
            }

            int totalWidth = widest > 0F || prepared.Length > 0
                ? (int)Math.Ceiling(widest + (widest > 0F ? overhangPadding : 0F))
                : 0;
            int totalHeight = (int)Math.Ceiling(lines.Count * lineHeight);

            if (proposedSize.Width > 0 && proposedSize.Width < int.MaxValue && flags.HasFlag(TextFormatFlags.WordBreak))
                totalWidth = Math.Min(totalWidth, proposedSize.Width);

            return new Size(Math.Max(0, totalWidth), Math.Max(0, totalHeight));
        }

        public static void RenderLabel(
            TextureLock textureLock,
            int width,
            int height,
            string text,
            Font font,
            TextFormatFlags flags,
            Color foreColour,
            Color outlineColour,
            Color backColour,
            bool outline,
            bool gradient,
            Color gradientTopColour,
            Color gradientBottomColour,
            bool alignRight,
            int outlineOffset)
        {
            if (width <= 0 || height <= 0 || textureLock.DataPointer == IntPtr.Zero)
                return;

            using SKBitmap bitmap = new(width, height, SKColorType.Bgra8888, SKAlphaType.Premul);
            using SKCanvas canvas = new(bitmap);

            canvas.Clear(ToSkColor(backColour));

            if (!string.IsNullOrEmpty(text) && font != null)
            {
                TextFormatFlags drawFlags = alignRight
                    ? (flags & ~(TextFormatFlags.WordBreak | TextFormatFlags.WordEllipsis | TextFormatFlags.HorizontalCenter)) |
                      TextFormatFlags.Right | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding
                    : flags;

                string prepared = PrepareText(text, drawFlags);
                SKTypeface primary = GetTypeface(font.Name, font.Style);
                using SKFont metricFont = CreateSkFont(primary, font.SizeInPixels);
                metricFont.GetFontMetrics(out SKFontMetrics metrics);

                float lineHeight = Math.Max(1F, MathF.Ceiling(-metrics.Ascent + metrics.Descent + Math.Max(0F, metrics.Leading)));
                float baselineOffset = -metrics.Ascent;
                float overhangPadding = drawFlags.HasFlag(TextFormatFlags.NoPadding) ? 0F : Math.Max(1F, font.SizeInPixels * 0.1F);

                int farOffset = outlineOffset * 2;

                Rectangle layoutRect;
                if (outline)
                {
                    layoutRect = alignRight
                        ? new Rectangle(0, outlineOffset, Math.Max(1, width - outlineOffset), height)
                        : new Rectangle(outlineOffset, outlineOffset, Math.Max(1, width - outlineOffset), height);
                }
                else
                {
                    layoutRect = alignRight
                        ? new Rectangle(0, 0, width, height)
                        : new Rectangle(outlineOffset, 0, Math.Max(1, width - outlineOffset), height);
                }

                float wrapWidth = Math.Max(1F, layoutRect.Width - overhangPadding * 2F);
                List<WrappedLineInfo> lines = LayoutLines(prepared, font, wrapWidth, drawFlags);

                void DrawLinesAt(int dx, int dy, Color color, SKShader shader)
                {
                    using SKPaint paint = new()
                    {
                        IsAntialias = true,
                        Color = ToSkColor(color),
                        Shader = shader
                    };

                    float blockHeight = lines.Count * lineHeight;
                    float startY = layoutRect.Top + dy;
                    if (drawFlags.HasFlag(TextFormatFlags.VerticalCenter))
                        startY += Math.Max(0F, (layoutRect.Height - blockHeight) / 2F);
                    else if (drawFlags.HasFlag(TextFormatFlags.Bottom))
                        startY += Math.Max(0F, layoutRect.Height - blockHeight);

                    for (int i = 0; i < lines.Count; i++)
                    {
                        string line = lines[i].Text;
                        if (string.IsNullOrEmpty(line))
                            continue;

                        List<TextSegment> segments = SegmentByTypeface(line, font, primary);
                        float lineWidth = 0F;
                        foreach (TextSegment seg in segments)
                            lineWidth += seg.Width;

                        float x = layoutRect.Left + dx;
                        if (drawFlags.HasFlag(TextFormatFlags.Right))
                            x = layoutRect.Right + dx - lineWidth;
                        else if (drawFlags.HasFlag(TextFormatFlags.HorizontalCenter))
                            x = layoutRect.Left + dx + (layoutRect.Width - lineWidth) / 2F;
                        else
                            x += overhangPadding * 0.5F;

                        float y = startY + i * lineHeight + baselineOffset;

                        foreach (TextSegment seg in segments)
                        {
                            using SKFont segFont = CreateSkFont(seg.Typeface, font.SizeInPixels);
                            canvas.DrawText(seg.Text, x, y, SKTextAlign.Left, segFont, paint);
                            DrawDecorations(canvas, font, paint, x, y, seg.Width, metrics);
                            x += seg.Width;
                        }
                    }
                }

                if (gradient)
                {
                    Color topColour = gradientTopColour.IsEmpty ? foreColour : gradientTopColour;
                    Color bottomColour = gradientBottomColour.IsEmpty ? foreColour : gradientBottomColour;

                    if (outline)
                    {
                        DrawLinesAt(0, -outlineOffset, outlineColour, null);
                        DrawLinesAt(-outlineOffset, 0, outlineColour, null);
                        DrawLinesAt(outlineOffset, 0, outlineColour, null);
                        DrawLinesAt(0, outlineOffset, outlineColour, null);
                    }

                    using SKShader shader = SKShader.CreateLinearGradient(
                        new SKPoint(0F, 0F),
                        new SKPoint(0F, Math.Max(1F, height - 1F)),
                        new[] { ToSkColor(topColour), ToSkColor(bottomColour) },
                        SKShaderTileMode.Clamp);
                    DrawLinesAt(0, 0, Color.White, shader);
                }
                else if (outline)
                {
                    if (alignRight)
                    {
                        DrawLinesAt(0, -outlineOffset, outlineColour, null);
                        DrawLinesAt(-outlineOffset, 0, outlineColour, null);
                        DrawLinesAt(outlineOffset, 0, outlineColour, null);
                        DrawLinesAt(0, outlineOffset, outlineColour, null);
                        DrawLinesAt(0, 0, foreColour, null);
                    }
                    else
                    {
                        DrawLinesAt(0, -outlineOffset, outlineColour, null);
                        DrawLinesAt(-outlineOffset, 0, outlineColour, null);
                        DrawLinesAt(outlineOffset, 0, outlineColour, null);
                        DrawLinesAt(0, outlineOffset, outlineColour, null);
                        DrawLinesAt(0, 0, foreColour, null);
                    }
                }
                else
                {
                    DrawLinesAt(0, 0, foreColour, null);
                }
            }

            CopyPremulBitmapToStraightBgra(bitmap, textureLock, width, height);
        }

        public static void RenderTextBox(
            TextureLock textureLock,
            int width,
            int height,
            string displayText,
            Font font,
            Color foreColour,
            Color backColour,
            int selectionStart,
            int selectionLength,
            int caretIndex,
            bool showCaret,
            bool multiline,
            int firstVisibleLine,
            int horizontalScrollPx,
            string suggestionText)
        {
            if (width <= 0 || height <= 0 || textureLock.DataPointer == IntPtr.Zero)
                return;

            using SKBitmap bitmap = new(width, height, SKColorType.Bgra8888, SKAlphaType.Premul);
            using SKCanvas canvas = new(bitmap);

            canvas.Clear(ToSkColor(backColour));

            if (font != null)
            {
                displayText ??= string.Empty;
                SKTypeface primary = GetTypeface(font.Name, font.Style);
                using SKFont metricFont = CreateSkFont(primary, font.SizeInPixels);
                metricFont.GetFontMetrics(out SKFontMetrics metrics);

                float lineHeight = Math.Max(1F, MathF.Ceiling(-metrics.Ascent + metrics.Descent + Math.Max(0F, metrics.Leading)));
                float baselineOffset = -metrics.Ascent;
                float paddingX = 2F;
                float wrapWidth = multiline ? Math.Max(1F, width - paddingX * 2F) : float.MaxValue;

                List<WrappedLineInfo> lines = LayoutLines(displayText, font, wrapWidth,
                    multiline ? TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix : TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
                if (lines.Count == 0)
                    lines.Add(new WrappedLineInfo(0, 0, string.Empty));

                int startLine = Math.Clamp(firstVisibleLine, 0, Math.Max(0, lines.Count - 1));
                float scrollX = multiline ? 0F : Math.Max(0, horizontalScrollPx);

                int selStart = Math.Clamp(selectionStart, 0, displayText.Length);
                int selEnd = Math.Clamp(selStart + Math.Max(0, selectionLength), 0, displayText.Length);

                using SKPaint textPaint = new() { IsAntialias = true, Color = ToSkColor(foreColour) };
                using SKPaint selPaint = new() { Color = new SKColor(51, 153, 255, 255), Style = SKPaintStyle.Fill };
                using SKPaint suggestionPaint = new() { IsAntialias = true, Color = SKColors.Gray };

                float caretDrawX = paddingX - scrollX;
                float caretDrawY = 1F;

                for (int lineIdx = startLine; lineIdx < lines.Count; lineIdx++)
                {
                    float topY = 1F + (lineIdx - startLine) * lineHeight;
                    if (topY >= height)
                        break;

                    WrappedLineInfo info = lines[lineIdx];
                    int lineEnd = info.StartIndex + info.Length;

                    if (selEnd > selStart && selStart < lineEnd && selEnd > info.StartIndex)
                    {
                        int localSelStart = Math.Clamp(selStart - info.StartIndex, 0, info.Text.Length);
                        int localSelEnd = Math.Clamp(selEnd - info.StartIndex, 0, info.Text.Length);
                        float x1 = paddingX - scrollX + MeasureRunWidth(info.Text.Substring(0, localSelStart), font, primary);
                        float x2 = paddingX - scrollX + MeasureRunWidth(info.Text.Substring(0, localSelEnd), font, primary);
                        canvas.DrawRect(new SKRect(x1, topY, Math.Max(x1 + 2F, x2), topY + lineHeight), selPaint);
                    }

                    if (!string.IsNullOrEmpty(info.Text))
                    {
                        float x = paddingX - scrollX;
                        float baselineY = topY + baselineOffset;
                        foreach (TextSegment seg in SegmentByTypeface(info.Text, font, primary))
                        {
                            using SKFont segFont = CreateSkFont(seg.Typeface, font.SizeInPixels);
                            canvas.DrawText(seg.Text, x, baselineY, SKTextAlign.Left, segFont, textPaint);
                            x += seg.Width;
                        }
                    }

                    if (lineIdx == lines.Count - 1 && !string.IsNullOrEmpty(suggestionText) &&
                        selectionLength == 0 && caretIndex == displayText.Length)
                    {
                        float textEndX = paddingX - scrollX + MeasureRunWidth(info.Text, font, primary) + 1F;
                        float baselineY = topY + baselineOffset;
                        foreach (TextSegment seg in SegmentByTypeface(suggestionText, font, primary))
                        {
                            using SKFont segFont = CreateSkFont(seg.Typeface, font.SizeInPixels);
                            canvas.DrawText(seg.Text, textEndX, baselineY, SKTextAlign.Left, segFont, suggestionPaint);
                            textEndX += seg.Width;
                        }
                    }

                    if (caretIndex >= info.StartIndex && (caretIndex <= lineEnd || lineIdx == lines.Count - 1))
                    {
                        int localCaret = Math.Clamp(caretIndex - info.StartIndex, 0, info.Text.Length);
                        caretDrawX = paddingX - scrollX + MeasureRunWidth(info.Text.Substring(0, localCaret), font, primary);
                        caretDrawY = topY;
                    }
                }

                if (showCaret)
                {
                    using SKPaint caretPaint = new() { Color = ToSkColor(foreColour), StrokeWidth = 1F };
                    float clampedX = Math.Clamp(caretDrawX, 1F, Math.Max(1F, width - 2F));
                    canvas.DrawLine(clampedX, caretDrawY + 1F, clampedX, Math.Min(height - 1F, caretDrawY + lineHeight - 1F), caretPaint);
                }
            }

            CopyPremulBitmapToStraightBgra(bitmap, textureLock, width, height);
        }

        public static float MeasureWidth(string text, Font font)
        {
            if (string.IsNullOrEmpty(text) || font == null)
                return 0F;

            SKTypeface primary = GetTypeface(font.Name, font.Style);
            return MeasureRunWidth(text, font, primary);
        }

        public static int HitTestIndex(string displayText, Font font, int width, bool multiline, int firstVisibleLine, int horizontalScrollPx, Point localPoint)
        {
            displayText ??= string.Empty;
            if (displayText.Length == 0 || font == null)
                return 0;

            SKTypeface primary = GetTypeface(font.Name, font.Style);
            float lineHeight = GetLineHeight(font);
            float wrapWidth = multiline ? Math.Max(1F, width - 4F) : float.MaxValue;
            List<WrappedLineInfo> lines = LayoutLines(displayText, font, wrapWidth,
                multiline ? TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix : TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            if (lines.Count == 0)
                return 0;

            int lineIndex = Math.Clamp(firstVisibleLine + Math.Max(0, (int)Math.Floor((localPoint.Y - 1) / lineHeight)), 0, lines.Count - 1);
            WrappedLineInfo line = lines[lineIndex];
            float targetX = localPoint.X - 2F + (multiline ? 0F : horizontalScrollPx);
            if (targetX <= 0F)
                return line.StartIndex;

            float prevX = 0F;
            for (int i = 1; i <= line.Text.Length; i++)
            {
                if (i < line.Text.Length && char.IsLowSurrogate(line.Text[i]))
                    continue;

                float w = MeasureRunWidth(line.Text.Substring(0, i), font, primary);
                if (w >= targetX)
                {
                    int charIdx = (targetX - prevX) < (w - targetX) ? i - 1 : i;
                    return Math.Clamp(line.StartIndex + charIdx, 0, displayText.Length);
                }

                prevX = w;
            }

            return Math.Clamp(line.StartIndex + line.Length, 0, displayText.Length);
        }

        public static byte[] DecodeBgra32(byte[] encodedBytes, out Size size)
        {
            size = Size.Empty;
            if (encodedBytes == null || encodedBytes.Length == 0)
                return Array.Empty<byte>();

            using SKBitmap decoded = SKBitmap.Decode(encodedBytes);
            return ExtractStraightBgra32(decoded, out size);
        }

        public static byte[] DecodeBgra32FromFile(string path, out Size size)
        {
            size = Size.Empty;
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
                return Array.Empty<byte>();

            using SKBitmap decoded = SKBitmap.Decode(path);
            return ExtractStraightBgra32(decoded, out size);
        }

        public static void SaveScreenshotPng(byte[] bgraPixels, Size size, string overlayText, Font overlayFont, string outputPath)
        {
            int width = Math.Max(1, size.Width);
            int height = Math.Max(1, size.Height);

            using SKBitmap bitmap = new(width, height, SKColorType.Bgra8888, SKAlphaType.Premul);
            if (bgraPixels != null && bgraPixels.Length >= width * height * 4)
            {
                IntPtr ptr = bitmap.GetPixels();
                int rowBytes = width * 4;
                int stride = bitmap.RowBytes;
                for (int y = 0; y < height; y++)
                    Marshal.Copy(bgraPixels, y * rowBytes, IntPtr.Add(ptr, y * stride), rowBytes);
            }
            else
            {
                using SKCanvas clearCanvas = new(bitmap);
                clearCanvas.Clear(SKColors.Black);
            }

            if (!string.IsNullOrEmpty(overlayText) && overlayFont != null)
            {
                using SKCanvas canvas = new(bitmap);
                SKTypeface primary = GetTypeface(overlayFont.Name, overlayFont.Style);
                using SKFont skFont = CreateSkFont(primary, overlayFont.SizeInPixels);
                skFont.GetFontMetrics(out SKFontMetrics metrics);
                float lineHeight = Math.Max(1F, -metrics.Ascent + metrics.Descent + Math.Max(0F, metrics.Leading));
                float baseline = -metrics.Ascent;

                string[] lines = overlayText.Replace("\r\n", "\n").Split('\n');
                using SKPaint blackPaint = new() { IsAntialias = true, Color = SKColors.Black };
                using SKPaint whitePaint = new() { IsAntialias = true, Color = SKColors.White };

                for (int i = 0; i < lines.Length; i++)
                {
                    if (string.IsNullOrEmpty(lines[i]))
                        continue;

                    float x = 4F;
                    float y = 33F + i * lineHeight + baseline;
                    canvas.DrawText(lines[i], x - 1, y, SKTextAlign.Left, skFont, blackPaint);
                    canvas.DrawText(lines[i], x, y - 1, SKTextAlign.Left, skFont, blackPaint);
                    canvas.DrawText(lines[i], x + 1, y, SKTextAlign.Left, skFont, blackPaint);
                    canvas.DrawText(lines[i], x, y + 1, SKTextAlign.Left, skFont, blackPaint);
                    canvas.DrawText(lines[i], x, y, SKTextAlign.Left, skFont, whitePaint);
                }
            }

            string dir = Path.GetDirectoryName(outputPath);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);

            using SKImage image = SKImage.FromBitmap(bitmap);
            using SKData data = image.Encode(SKEncodedImageFormat.Png, 100);
            using FileStream fs = File.Create(outputPath);
            data.SaveTo(fs);
        }

        private static byte[] ExtractStraightBgra32(SKBitmap decoded, out Size size)
        {
            size = Size.Empty;
            if (decoded == null || decoded.Width <= 0 || decoded.Height <= 0)
                return Array.Empty<byte>();

            size = new Size(decoded.Width, decoded.Height);
            byte[] pixels = new byte[decoded.Width * decoded.Height * 4];

            if (decoded.ColorType == SKColorType.Bgra8888 && decoded.AlphaType != SKAlphaType.Premul)
            {
                CopyBitmapRows(decoded, pixels);
                return pixels;
            }

            using SKBitmap converted = new(decoded.Width, decoded.Height, SKColorType.Bgra8888, SKAlphaType.Unpremul);
            if (!decoded.CopyTo(converted, SKColorType.Bgra8888))
            {
                using SKCanvas canvas = new(converted);
                using SKImage srcImg = SKImage.FromBitmap(decoded);
                canvas.Clear(SKColors.Transparent);
                canvas.DrawImage(srcImg, 0, 0, SKSamplingOptions.Default);
            }

            CopyBitmapRows(converted, pixels);
            return pixels;
        }

        private static void CopyBitmapRows(SKBitmap bitmap, byte[] destination)
        {
            int rowBytes = bitmap.Width * 4;
            int stride = bitmap.RowBytes;
            ReadOnlySpan<byte> span = bitmap.GetPixelSpan();
            for (int y = 0; y < bitmap.Height; y++)
                span.Slice(y * stride, rowBytes).CopyTo(destination.AsSpan(y * rowBytes, rowBytes));
        }

        private static void DrawDecorations(SKCanvas canvas, Font font, SKPaint paint, float x, float baselineY, float width, SKFontMetrics metrics)
        {
            if (font.Underline)
            {
                float y = baselineY + (metrics.UnderlinePosition ?? 2F);
                canvas.DrawLine(x, y, x + width, y, paint);
            }

            if (font.Strikeout)
            {
                float y = baselineY + (metrics.StrikeoutPosition ?? -font.SizeInPixels * 0.3F);
                canvas.DrawLine(x, y, x + width, y, paint);
            }
        }

        private static void CopyPremulBitmapToStraightBgra(SKBitmap bitmap, TextureLock textureLock, int width, int height)
        {
            ReadOnlySpan<byte> src = bitmap.GetPixelSpan();
            int srcStride = bitmap.RowBytes;
            byte[] rowBuffer = new byte[width * 4];

            for (int y = 0; y < height; y++)
            {
                ReadOnlySpan<byte> srcRow = src.Slice(y * srcStride, width * 4);
                for (int x = 0; x < width * 4; x += 4)
                {
                    byte a = srcRow[x + 3];
                    if (a == 0)
                    {
                        rowBuffer[x] = 0;
                        rowBuffer[x + 1] = 0;
                        rowBuffer[x + 2] = 0;
                        rowBuffer[x + 3] = 0;
                    }
                    else if (a == 255)
                    {
                        rowBuffer[x] = srcRow[x];
                        rowBuffer[x + 1] = srcRow[x + 1];
                        rowBuffer[x + 2] = srcRow[x + 2];
                        rowBuffer[x + 3] = 255;
                    }
                    else
                    {
                        int halfA = a >> 1;
                        rowBuffer[x] = (byte)Math.Min(255, (srcRow[x] * 255 + halfA) / a);
                        rowBuffer[x + 1] = (byte)Math.Min(255, (srcRow[x + 1] * 255 + halfA) / a);
                        rowBuffer[x + 2] = (byte)Math.Min(255, (srcRow[x + 2] * 255 + halfA) / a);
                        rowBuffer[x + 3] = a;
                    }
                }

                Marshal.Copy(rowBuffer, 0, IntPtr.Add(textureLock.DataPointer, y * textureLock.Pitch), rowBuffer.Length);
            }
        }

        private static SKColor ToSkColor(Color c) => c.IsEmpty ? SKColors.Transparent : new SKColor(c.R, c.G, c.B, c.A);
    }
}
