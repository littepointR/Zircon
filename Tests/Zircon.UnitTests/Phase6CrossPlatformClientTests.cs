using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.Json;
using Client.Controls;
using Client.Envir;
using Client.UserModels;
using Shared.Rendering;
using Shared.Rendering.UI;
using Xunit;
using UiFont = Shared.Rendering.UI.Font;
using UiFontStyle = Shared.Rendering.UI.FontStyle;
using UiKeys = Shared.Rendering.UI.Keys;
using UiTextFormatFlags = Shared.Rendering.UI.TextFormatFlags;

namespace Zircon.UnitTests
{
    [Collection("UiHost")]
    public sealed class Phase6CrossPlatformClientTests
    {
        private static string FindRepoRoot()
        {
            string dir = AppContext.BaseDirectory;
            for (int i = 0; i < 8 && dir != null; i++)
            {
                if (File.Exists(Path.Combine(dir, "Zircon Server.sln")))
                    return dir;
                dir = Directory.GetParent(dir)?.FullName;
            }

            throw new DirectoryNotFoundException("Could not locate Zircon Server.sln from test base directory.");
        }

        [Fact]
        public void RenderingCoreAndClientHaveZeroWinFormsOrGdiPlusReferences()
        {
            string root = FindRepoRoot();

            string[] csprojs =
            {
                Path.Combine(root, "RenderingCore", "RenderingCore.csproj"),
                Path.Combine(root, "Client", "Client.csproj"),
                Path.Combine(root, "Tools", "RenderingCacheChecks", "RenderingCacheChecks.csproj"),
                Path.Combine(root, "Tools", "LabelRenderingChecks", "LabelRenderingChecks.csproj")
            };

            foreach (string csproj in csprojs)
            {
                string xml = File.ReadAllText(csproj);
                Assert.Contains("<TargetFramework>net11.0</TargetFramework>", xml);
                Assert.DoesNotContain("UseWindowsForms", xml, StringComparison.OrdinalIgnoreCase);
                Assert.DoesNotContain("ImportWindowsDesktopTargets", xml, StringComparison.OrdinalIgnoreCase);
                Assert.DoesNotContain("Microsoft.AspNetCore.App", xml, StringComparison.OrdinalIgnoreCase);
            }

            (string Label, System.Text.RegularExpressions.Regex Pattern)[] forbiddenPatterns =
            {
                ("System.Windows.Forms", new(@"System\.Windows\.Forms")),
                ("System.Drawing.Imaging", new(@"System\.Drawing\.Imaging")),
                ("System.Drawing.Drawing2D", new(@"System\.Drawing\.Drawing2D")),
                ("System.Drawing.Text", new(@"System\.Drawing\.Text")),
                ("TextRenderer.", new(@"\bTextRenderer\.")),
                ("new Bitmap(", new(@"\bnew\s+Bitmap\(")),
                ("Graphics.FromImage", new(@"\bGraphics\.FromImage\(")),
                ("DrawToBitmap(", new(@"\bDrawToBitmap\("))
            };

            foreach (string folder in new[] { "RenderingCore", "Client" })
            {
                foreach (string file in Directory.EnumerateFiles(Path.Combine(root, folder), "*.cs", SearchOption.AllDirectories))
                {
                    if (file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}") ||
                        file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"))
                        continue;

                    string[] lines = File.ReadAllLines(file);
                    for (int i = 0; i < lines.Length; i++)
                    {
                        string trimmed = lines[i].TrimStart();
                        if (trimmed.StartsWith("//", StringComparison.Ordinal))
                            continue;

                        foreach (var (label, pattern) in forbiddenPatterns)
                        {
                            Assert.False(
                                pattern.IsMatch(trimmed),
                                $"Forbidden WinForms/GDI+ token '{label}' found in {file}:{i + 1}");
                        }
                    }
                }
            }
        }

        [Fact]
        public void SkiaTextRendererMeasuresAndRasterizesAsciiAndChineseWithOutlineAndGradient()
        {
            using UiFont font = new("Tahoma", 10F, UiFontStyle.Bold);

            Size asciiSize = SkiaTextRenderer.MeasureText("Hello Zircon", font);
            Size chineseSize = SkiaTextRenderer.MeasureText("传奇3 跨平台渲染测试 - 沙巴克城堡", font);
            Assert.True(asciiSize.Width > 20 && asciiSize.Height > 8);
            Assert.True(chineseSize.Width > 50 && chineseSize.Height >= asciiSize.Height);

            string sampleParagraph = "Legendary Mir 3 cross-platform SkiaSharp text wrapping across multiple lines.";
            Size wideMeasure = SkiaTextRenderer.MeasureText(sampleParagraph, font, new Size(500, 1000), UiTextFormatFlags.WordBreak | UiTextFormatFlags.NoPrefix);
            Size narrowMeasure = SkiaTextRenderer.MeasureText(sampleParagraph, font, new Size(95, 1000), UiTextFormatFlags.WordBreak | UiTextFormatFlags.NoPrefix);
            Assert.True(narrowMeasure.Height > wideMeasure.Height, $"Expected wrapped height ({narrowMeasure.Height}) > single height ({wideMeasure.Height})");

            // Rasterize normal, outlined Chinese, and gradient text into pinned BGRA32 buffers.
            AssertRasterizedNonEmpty(
                width: 180,
                height: 36,
                backColour: Color.Transparent,
                render: texLock => SkiaTextRenderer.RenderLabel(
                    texLock, 180, 36, "沙巴克 Castle", font,
                    UiTextFormatFlags.WordBreak | UiTextFormatFlags.NoPrefix,
                    Color.White, Color.Black, Color.Transparent,
                    outline: true, gradient: false,
                    Color.Empty, Color.Empty, alignRight: false, outlineOffset: 1),
                expectedCornerPixel: (0, 0, 0, 0));

            AssertRasterizedNonEmpty(
                width: 180,
                height: 36,
                backColour: Color.FromArgb(255, 12, 24, 36),
                render: texLock => SkiaTextRenderer.RenderLabel(
                    texLock, 180, 36, "Gold Title 传奇", font,
                    UiTextFormatFlags.Right | UiTextFormatFlags.SingleLine | UiTextFormatFlags.NoPrefix,
                    Color.White, Color.Black, Color.FromArgb(255, 12, 24, 36),
                    outline: true, gradient: true,
                    Color.FromArgb(255, 226, 113), Color.FromArgb(226, 171, 55),
                    alignRight: true, outlineOffset: 1),
                expectedCornerPixel: (36, 24, 12, 255));
        }

        private static void AssertRasterizedNonEmpty(
            int width,
            int height,
            Color backColour,
            Action<TextureLock> render,
            (byte B, byte G, byte R, byte A) expectedCornerPixel)
        {
            byte[] pixels = new byte[width * height * 4];
            GCHandle handle = GCHandle.Alloc(pixels, GCHandleType.Pinned);
            try
            {
                using (TextureLock texLock = TextureLock.From(handle.AddrOfPinnedObject(), width * 4, () => { }))
                    render(texLock);
            }
            finally
            {
                handle.Free();
            }

            Assert.Equal(expectedCornerPixel.B, pixels[0]);
            Assert.Equal(expectedCornerPixel.G, pixels[1]);
            Assert.Equal(expectedCornerPixel.R, pixels[2]);
            Assert.Equal(expectedCornerPixel.A, pixels[3]);

            bool hasForeground = false;
            for (int i = 0; i < pixels.Length; i += 4)
            {
                if (pixels[i] != backColour.B || pixels[i + 1] != backColour.G ||
                    pixels[i + 2] != backColour.R || pixels[i + 3] != backColour.A)
                {
                    hasForeground = true;
                    break;
                }
            }

            Assert.True(hasForeground, "Expected rendered text/outline pixels to differ from background.");
        }

        [Fact]
        public void LightGeneratorAndColourPaletteProduceValidBgraWithoutGdiPlus()
        {
            byte[] light = LightGenerator.CreateLightData(128, 128);
            Assert.Equal(128 * 128 * 4, light.Length);

            int cornerOffset = 0;
            Assert.Equal(0, light[cornerOffset + 3]);

            int centerOffset = ((64 * 128) + 64) * 4;
            Assert.True(light[centerOffset + 3] >= 245, $"Center alpha expected >= 245, got {light[centerOffset + 3]}");
            Assert.True(light[centerOffset + 2] >= 190, $"Center luminance expected >= 190, got {light[centerOffset + 2]}");

            byte[] palette = ColourPaletteHelper.CreatePaletteData();
            Assert.Equal(ColourPaletteHelper.PaletteWidth * ColourPaletteHelper.PaletteHeight * 4, palette.Length);

            string tempPng = Path.Combine(Path.GetTempPath(), $"zircon-phase6-pal-{Guid.NewGuid():N}.png");
            try
            {
                SkiaTextRenderer.SaveScreenshotPng(
                    palette,
                    new Size(ColourPaletteHelper.PaletteWidth, ColourPaletteHelper.PaletteHeight),
                    overlayText: null,
                    overlayFont: null,
                    outputPath: tempPng);

                byte[] decoded = SkiaTextRenderer.DecodeBgra32(File.ReadAllBytes(tempPng), out Size decodedSize);
                Assert.Equal(new Size(ColourPaletteHelper.PaletteWidth, ColourPaletteHelper.PaletteHeight), decodedSize);
                Assert.Equal(palette, decoded);
            }
            finally
            {
                if (File.Exists(tempPng))
                    File.Delete(tempPng);
            }
        }

        [Fact]
        public void MirTextBoxPureManagedEditingSupportsUnicodeSelectionPasswordMultilineAndClipboard()
        {
            using DXTextBox.MirTextBox box = new(null)
            {
                Font = new UiFont("Tahoma", 10F),
                Size = new Size(160, 60),
                MaxLength = 20
            };

            box.HandleKeyPress(new KeyPressEventArgs('H'));
            box.HandleKeyPress(new KeyPressEventArgs('i'));
            box.HandleKeyPress(new KeyPressEventArgs('测'));
            box.HandleKeyPress(new KeyPressEventArgs('试'));
            Assert.Equal("Hi测试", box.Text);

            box.HandleKeyDown(new KeyEventArgs(UiKeys.Back));
            Assert.Equal("Hi测", box.Text);

            box.SelectAll();
            Assert.Equal(0, box.SelectionStart);
            Assert.Equal(3, box.SelectionLength);
            Assert.Equal("Hi测", box.SelectedText);

            box.HandleKeyDown(new KeyEventArgs(UiKeys.Control | UiKeys.C));
            box.HandleKeyDown(new KeyEventArgs(UiKeys.End));
            box.HandleKeyDown(new KeyEventArgs(UiKeys.Control | UiKeys.V));
            Assert.Equal("Hi测Hi测", box.Text);

            // MaxLength caps further appends.
            box.MaxLength = 5;
            Assert.Equal("Hi测Hi", box.Text);

            // Password masking hides displayed glyphs and blocks Ctrl+C clipboard leakage.
            Clipboard.SetText("safe");
            box.UseSystemPasswordChar = true;
            box.SelectAll();
            box.HandleKeyDown(new KeyEventArgs(UiKeys.Control | UiKeys.C));
            Assert.Equal("safe", Clipboard.GetText());

            // Multiline newline insertion, line index calculation, and scrolling.
            using DXTextBox.MirTextBox multi = new(null)
            {
                Font = new UiFont("Tahoma", 10F),
                Size = new Size(140, 22),
                Multiline = true,
                AcceptsReturn = true
            };
            multi.Text = "Line0\r\nLine1\r\nLine2\r\nLine3\r\nLine4";
            Assert.True(multi.GetLineFromCharIndex(multi.TextLength) >= 4);
            multi.ScrollLines(2);
            Assert.True(multi.FirstVisibleLine >= 1);

            multi.SetSuggestion(" [AutoComplete]");
            Assert.Contains("Line4", multi.Lines);
        }

        [Fact]
        public void KeysEnumMatchesWinFormsVirtualKeyCodesForSettingsCompatibility()
        {
            Assert.Equal(13, (int)UiKeys.Return);
            Assert.Equal(13, (int)UiKeys.Enter);
            Assert.Equal(27, (int)UiKeys.Escape);
            Assert.Equal(32, (int)UiKeys.Space);
            Assert.Equal(48, (int)UiKeys.D0);
            Assert.Equal(65, (int)UiKeys.A);
            Assert.Equal(90, (int)UiKeys.Z);
            Assert.Equal(112, (int)UiKeys.F1);
            Assert.Equal(123, (int)UiKeys.F12);
            Assert.Equal(192, (int)UiKeys.Oemtilde);
            Assert.Equal(0x10000, (int)UiKeys.Shift);
            Assert.Equal(0x20000, (int)UiKeys.Control);
            Assert.Equal(0x40000, (int)UiKeys.Alt);

            ClientSettingsDocument doc = new();
            doc.KeyBinds.Add(new KeyBindDto
            {
                Category = "General",
                Action = KeyBindAction.InventoryWindow,
                Control1 = true,
                Key1 = UiKeys.I
            });

            string json = JsonSerializer.Serialize(doc);
            ClientSettingsDocument roundTripped = JsonSerializer.Deserialize<ClientSettingsDocument>(json);
            Assert.NotNull(roundTripped);
            Assert.Single(roundTripped.KeyBinds);
            Assert.Equal(UiKeys.I, roundTripped.KeyBinds[0].Key1);
        }
    }
}
