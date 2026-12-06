using System.Collections.Generic;
using Client.Envir;
using Shared.Rendering;
using System;
using System.Drawing;
using System.Text.RegularExpressions;

namespace Client.Extensions
{
    public class DXButtonIndex
    {
        public CharacterRange Range;
        public DXButtonType Type;
    };

    public class ButtonInfo
    {
        public Rectangle Region;
        public int Index;
        public int Length;
    }

    public enum DXButtonType
    {
        Button,
        Label
    };

    public partial class DrawTextExtensions
    {
        [GeneratedRegex("\\<(?<Text>.*?):(?<Default>.+?)\\>", RegexOptions.Compiled)]
        public static partial Regex ValueRegex();

        [GeneratedRegex("\\{(?<Text>.*?):(?<Colour>.+?)\\}", RegexOptions.Compiled)]
        public static partial Regex ColourRegex();

        [GeneratedRegex("\\[(?<Text>.*?):(?<ID>.+?)\\]", RegexOptions.Compiled)]
        public static partial Regex ButtonRegex();

        public static List<ButtonInfo> GetWordRegionsNew(string text, Font font, TextFormatFlags flags, int width, int index, int length)
        {
            List<ButtonInfo> regions = new List<ButtonInfo>();
            if (string.IsNullOrEmpty(text) || length <= 0 || index < 0 || index >= text.Length)
                return regions;

            float rasterScale = Math.Max(1F, CEnvir.Target?.TextRasterScale ?? 1F);
            using Font rasterFont = RenderingPipelineManager.CreatePixelFont(font, rasterScale);
            int proposedWidth = Math.Max(1, (int)Math.Ceiling(width * rasterScale));
            int proposedHeight = Math.Max(1, (int)Math.Ceiling(9999 * rasterScale));
            Size measureBounds = new Size(proposedWidth, proposedHeight);

            Size Measure(string value) => RenderingPipelineManager.MeasureText(value, rasterFont, measureBounds, flags);
            int ToLogicalPosition(int value) => (int)Math.Round(value / rasterScale, MidpointRounding.AwayFromZero);
            int ToLogicalLength(int value) => (int)Math.Ceiling(value / rasterScale);

            Size tSize = Measure("A");
            int physicalLineHeight = SkiaTextRenderer.GetLineHeight(rasterFont);
            int h = ToLogicalLength(physicalLineHeight);
            int leading = Math.Max(0, tSize.Width - (Measure("AA").Width - tSize.Width));

            float overhangPadding = flags.HasFlag(TextFormatFlags.NoPadding) ? 0F : Math.Max(2F, rasterFont.SizeInPixels * 0.2F);
            float wrapWidth = Math.Max(1F, proposedWidth - overhangPadding);
            List<SkiaTextRenderer.WrappedLineInfo> wrappedLines = SkiaTextRenderer.LayoutLines(
                text,
                rasterFont,
                wrapWidth,
                flags | TextFormatFlags.NoPrefix);

            int targetEnd = Math.Min(text.Length, index + length);
            for (int lineIdx = 0; lineIdx < wrappedLines.Count; lineIdx++)
            {
                SkiaTextRenderer.WrappedLineInfo line = wrappedLines[lineIdx];
                if (line.Text.Length == 0)
                    continue;

                int lineEnd = Math.Min(text.Length, line.StartIndex + line.Text.Length);
                if (lineEnd <= index)
                    continue;
                if (line.StartIndex >= targetEnd)
                    break;

                int segStart = Math.Max(line.StartIndex, index);
                int segEnd = Math.Min(lineEnd, targetEnd);
                if (segEnd <= segStart)
                    continue;

                int physicalX = 0;
                if (segStart > line.StartIndex)
                {
                    int measuredPrefix = Measure(text.Substring(line.StartIndex, segStart - line.StartIndex)).Width;
                    physicalX = Math.Max(0, measuredPrefix - leading);
                }

                Rectangle region = new Rectangle
                {
                    X = ToLogicalPosition(physicalX),
                    Y = ToLogicalPosition(lineIdx * physicalLineHeight),
                    Width = ToLogicalLength(Measure(text.Substring(segStart, segEnd - segStart)).Width),
                    Height = h,
                };

                regions.Add(new ButtonInfo
                {
                    Region = region,
                    Index = segStart,
                    Length = segEnd - segStart
                });
            }

            return regions;
        }

    }
}
