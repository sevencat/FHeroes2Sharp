using FHeroes2.Assets.Icn;
using FHeroes2.Core.Geometry;
using FHeroes2.Core.Imaging;

namespace FHeroes2.Assets.Fonts;

/// <summary>
/// One line of laid out text, the equivalent of <c>fheroes2::TextLineInfo</c>
/// (fheroes2 <c>src/fheroes2/gui/ui_text.h:102-119</c>).
/// </summary>
public readonly record struct TextLineInfo(int OffsetX, int OffsetY, int LineWidth, int CharacterCount);

/// <summary>
/// Text drawing with the widget fonts, the equivalent of <c>fheroes2::Text</c>
/// (fheroes2 <c>src/fheroes2/gui/ui_text.h:193-279</c>, <c>ui_text.cpp:349-704</c>).
/// </summary>
/// <remarks>
/// <para>
/// Layout follows <c>Text::_getTextLineInfos</c> (ui_text.cpp:566-704): a line breaks at a space
/// or a hyphen when possible, a line separator starts a new line, trailing spaces do not count
/// unless <see cref="_keepLineTrailingSpaces"/> is set, and multi-line text is centered inside
/// <c>maxWidth</c> when drawn. The helpers are the anonymous-namespace functions at
/// ui_text.cpp:162-320 and 239-277.
/// </para>
/// <para>
/// Differences from the original engine: a C# string is UTF-16, drawing iterates over chars;
/// the single-byte engine treats each byte as a character, which is the same for the ASCII and
/// the CP1252 range the original fonts cover.
/// </para>
/// </remarks>
public sealed class DialogText
{
    private const char SpaceChar = ' ';
    private const char LineSeparatorChar = '\n';
    private const char HyphenChar = '-';

    /// <summary><c>truncationSymbol</c> (ui_text.cpp, the "..." literal).</summary>
    private const string TruncationSymbol = "...";

    private readonly IcnAssets? _assets;
    private readonly string _text;
    private readonly FontType _fontType;
    private bool _keepLineTrailingSpaces;
    private bool _isUniformedVerticalAlignment = true;

    public DialogText(IcnAssets? assets, string text, FontType fontType)
    {
        _assets = assets;
        _text = text ?? throw new ArgumentNullException(nameof(text));
        _fontType = fontType;
    }

    public string Text => _text;

    public bool Empty => _text.Length == 0;

    public FontType FontType => _fontType;

    /// <summary><c>keepLineTrailingSpaces()</c> (ui_text.h:263-266).</summary>
    public void KeepLineTrailingSpaces() => _keepLineTrailingSpaces = true;

    /// <summary><c>setUniformVerticalAlignment</c> (ui_text.h:177-180).</summary>
    public void SetUniformVerticalAlignment(bool isUniform) => _isUniformedVerticalAlignment = isUniform;

    /// <summary><c>getFontHeight</c> (ui_text.cpp:326-344).</summary>
    public static int GetFontHeight(FontSize size) => size switch
    {
        FontSize.Small => 8 + 2 + 1,
        FontSize.Normal => 13 + 3 + 1,
        FontSize.Large => 26 + 6 + 1,
        FontSize.ButtonReleased or FontSize.ButtonPressed => 15,
        _ => 0,
    };

    private DialogFont CreateFont() => new(_assets, _fontType);

    /// <summary><c>Text::width()</c> (ui_text.cpp:351-357): single-line width.</summary>
    public int Width()
    {
        DialogFont font = CreateFont();
        return GetLineWidth(font, 0, _text.Length, _keepLineTrailingSpaces);
    }

    /// <summary><c>Text::height()</c> (ui_text.cpp:360-364).</summary>
    public int Height() => GetFontHeight(_fontType.Size);

    /// <summary><c>Text::width( maxWidth )</c> (ui_text.cpp:366-407).</summary>
    public int Width(int maxWidth)
    {
        if (_text.Length == 0)
        {
            return 0;
        }

        int fontHeight = Height();
        List<TextLineInfo> lineInfos = GetLineInfos(maxWidth, fontHeight, false);

        if (lineInfos.Count == 1)
        {
            return lineInfos[0].LineWidth;
        }

        if (!_isUniformedVerticalAlignment)
        {
            int max = 0;
            foreach (TextLineInfo info in lineInfos)
            {
                max = Math.Max(max, info.LineWidth);
            }

            return max;
        }

        // Multi-line: distribute the text evenly over the same number of lines by bisecting the
        // line width (ui_text.cpp:390-406).
        int startWidth = GetMaxWordWidth(_text, 0, _text.Length, CreateFont());
        int endWidth = maxWidth;

        while (startWidth + 1 < endWidth)
        {
            int currentWidth = (endWidth + startWidth) / 2;
            List<TextLineInfo> temp = GetLineInfos(currentWidth, fontHeight, false);

            if (temp.Count > lineInfos.Count)
            {
                startWidth = currentWidth;
                continue;
            }

            endWidth = currentWidth;
        }

        return endWidth;
    }

    /// <summary><c>Text::height( maxWidth )</c> (ui_text.cpp:409-422).</summary>
    public int Height(int maxWidth)
    {
        if (_text.Length == 0)
        {
            return 0;
        }

        int fontHeight = Height();
        List<TextLineInfo> lineInfos = GetLineInfos(maxWidth, fontHeight, false);
        return lineInfos[^1].OffsetY + fontHeight;
    }

    /// <summary><c>Text::rows( maxWidth )</c> (ui_text.cpp:424-435).</summary>
    public int Rows(int maxWidth)
    {
        if (_text.Length == 0)
        {
            return 0;
        }

        return GetLineInfos(maxWidth, Height(), false).Count;
    }

    /// <summary><c>Text::area()</c> (ui_text.cpp:437-447).</summary>
    public Rect Area()
    {
        if (_text.Length == 0)
        {
            return Rect.Empty;
        }

        return GetTextLineArea(CreateFont(), 0, _text.Length);
    }

    /// <summary><c>TextBase::draw( x, y, output )</c> (ui_text.h:148-151): single line.</summary>
    public void Draw(int x, int y, Sprite output) => DrawInRoi(x, y, output, new Rect(0, 0, output.Width, output.Height));

    /// <summary><c>TextBase::draw( x, y, maxWidth, output )</c> (ui_text.h:154-157): centered multi-line.</summary>
    public void Draw(int x, int y, int maxWidth, Sprite output) =>
        DrawInRoi(x, y, maxWidth, output, new Rect(0, 0, output.Width, output.Height));

    /// <summary><c>Text::drawInRoi( x, y, output, imageRoi )</c> (ui_text.cpp:449-460).</summary>
    public void DrawInRoi(int x, int y, Sprite output, Rect imageRoi)
    {
        if (output.Width <= 0 || output.Height <= 0 || _text.Length == 0)
        {
            return;
        }

        RenderSingleLine(CreateFont(), 0, _text.Length, x, y, output, imageRoi);
    }

    /// <summary><c>Text::drawInRoi( x, y, maxWidth, output, imageRoi )</c> (ui_text.cpp:462-493).</summary>
    public void DrawInRoi(int x, int y, int maxWidth, Sprite output, Rect imageRoi)
    {
        if (output.Width <= 0 || output.Height <= 0 || _text.Length == 0)
        {
            return;
        }

        if (maxWidth <= 0)
        {
            DrawInRoi(x, y, output, imageRoi);
            return;
        }

        DialogFont font = CreateFont();
        List<TextLineInfo> lineInfos = GetLineInfos(maxWidth, Height(), false);

        int position = 0;
        foreach (TextLineInfo info in lineInfos)
        {
            if (info.CharacterCount > 0)
            {
                // ui_text.cpp:486: center the line inside maxWidth.
                int offsetX = info.OffsetX + ((maxWidth - info.LineWidth) / 2);
                RenderSingleLine(font, position, info.CharacterCount, x + offsetX, y + info.OffsetY, output, imageRoi);
            }

            position += info.CharacterCount;
        }
    }

    /// <summary><c>Text::fitToOneRow</c> (ui_text.cpp:495-522).</summary>
    public string FitToOneRow(int maxWidth)
    {
        if (maxWidth <= 0 || _text.Length == 0)
        {
            return _text;
        }

        DialogFont font = CreateFont();
        int originalWidth = GetLineWidth(font, 0, _text.Length, _keepLineTrailingSpaces);
        if (originalWidth <= maxWidth)
        {
            return _text;
        }

        int maxCharacterCount = GetMaxCharacterCount(font, 0, _text.Length, maxWidth - GetTruncationSymbolWidth(font));
        return _text[..maxCharacterCount] + "...";
    }

    /// <summary>
    /// <c>Text::fitToArea( maxWidth, maxHeight )</c> (ui_text.cpp:546-586): drops characters from
    /// the end until the wrapped height fits, then appends the truncation symbol and removes one
    /// more character before it while the text is still too tall.
    /// </summary>
    public string FitToArea(int maxWidth, int maxHeight)
    {
        if (maxWidth <= 0 || maxHeight <= 0 || _text.Length == 0)
        {
            return _text;
        }

        if (Height(maxWidth) <= maxHeight)
        {
            return _text;
        }

        int length = _text.Length;
        while (length > 0)
        {
            --length;
            if (HeightOf(_text[..length], maxWidth) <= maxHeight)
            {
                break;
            }
        }

        string result = _text[..length] + TruncationSymbol;
        while (HeightOf(result, maxWidth) > maxHeight)
        {
            // ui_text.cpp:576-585: remove the truncation symbol and one more character before it.
            if (length < 1 + TruncationSymbol.Length)
            {
                break;
            }

            length -= 1 + TruncationSymbol.Length;
            result = _text[..length] + TruncationSymbol;
        }

        return result;
    }

    /// <summary>The height of an arbitrary text with this font type (<c>Text::height( maxWidth )</c>, ui_text.cpp:409-444).</summary>
    private int HeightOf(string text, int maxWidth)
    {
        if (text.Length == 0)
        {
            return 0;
        }

        var tmp = new DialogText(_assets, text, _fontType);
        tmp._keepLineTrailingSpaces = _keepLineTrailingSpaces;
        tmp._isUniformedVerticalAlignment = _isUniformedVerticalAlignment;
        return tmp.Height(maxWidth);
    }

    /// <summary><c>Text::_getTextLineInfos</c> (ui_text.cpp:566-704).</summary>
    private List<TextLineInfo> GetLineInfos(int maxWidth, int rowHeight, bool keepTextTrailingSpaces)
    {
        List<TextLineInfo> textLineInfos = [];
        if (_text.Length == 0)
        {
            return textLineInfos;
        }

        DialogFont charHandler = CreateFont();
        int firstLineOffsetX = textLineInfos.Count == 0 ? 0 : textLineInfos[^1].LineWidth;
        int lineWidth = firstLineOffsetX;
        int offsetY = textLineInfos.Count == 0 ? 0 : textLineInfos[^1].OffsetY;

        if (maxWidth < 1)
        {
            lineWidth += GetLineWidth(charHandler, 0, _text.Length, _keepLineTrailingSpaces || keepTextTrailingSpaces);
            textLineInfos.Add(new TextLineInfo(firstLineOffsetX, offsetY, lineWidth, _text.Length));
            return textLineInfos;
        }

        int offsetX = firstLineOffsetX;
        int lineCharCount = 0;
        int lastWordCharCount = 0;
        int spaceCharCount = 0;

        int data = 0;
        int dataEnd = _text.Length;

        while (data != dataEnd)
        {
            char current = _text[data];
            if (current == LineSeparatorChar)
            {
                if (!_keepLineTrailingSpaces)
                {
                    lineWidth -= spaceCharCount * charHandler.SpaceCharWidth;
                }

                textLineInfos.Add(new TextLineInfo(offsetX, offsetY, lineWidth, lineCharCount + 1));

                spaceCharCount = 0;
                offsetX = 0;
                offsetY += rowHeight;
                lineCharCount = 0;
                lastWordCharCount = 0;
                lineWidth = 0;
                ++data;
            }
            else
            {
                int charWidth = charHandler.GetWidth(current);

                if (lineWidth != 0 && lineWidth + charWidth > maxWidth)
                {
                    if (!_keepLineTrailingSpaces && current == SpaceChar)
                    {
                        // The current space ends the line; it is counted in the line's char count.
                        ++lineCharCount;
                        ++data;
                    }
                    else if (lineCharCount == lastWordCharCount)
                    {
                        // Single word on the line: split at the hyphen if present.
                        int hyphenPos = data - lineCharCount;
                        for (; hyphenPos != data; ++hyphenPos)
                        {
                            if (_text[hyphenPos] == HyphenChar)
                            {
                                break;
                            }
                        }

                        if (hyphenPos != data)
                        {
                            int postHyphenCharCount = data - hyphenPos - 1;
                            if (postHyphenCharCount > 0)
                            {
                                lineCharCount -= postHyphenCharCount;
                                lineWidth -= GetLineWidth(charHandler, data - postHyphenCharCount, postHyphenCharCount, true);

                                data = hyphenPos + 1;
                            }
                        }
                        else if (firstLineOffsetX > 0 && (textLineInfos.Count == 0 || textLineInfos[^1].OffsetY == offsetY))
                        {
                            data -= lastWordCharCount;
                            lineCharCount = 0;
                            lineWidth = firstLineOffsetX;
                        }
                    }
                    else if (lastWordCharCount > 0)
                    {
                        data -= lastWordCharCount;
                        lineCharCount -= lastWordCharCount;
                        lineWidth -= GetLineWidth(charHandler, data, lastWordCharCount, true);
                    }

                    if (!_keepLineTrailingSpaces)
                    {
                        lineWidth -= spaceCharCount * charHandler.SpaceCharWidth;
                    }

                    textLineInfos.Add(new TextLineInfo(offsetX, offsetY, lineWidth, lineCharCount));

                    spaceCharCount = 0;
                    offsetX = 0;
                    offsetY += rowHeight;
                    lineCharCount = 0;
                    lastWordCharCount = 0;
                    lineWidth = 0;
                }
                else
                {
                    if (current == SpaceChar)
                    {
                        lastWordCharCount = 0;
                        ++spaceCharCount;
                    }
                    else
                    {
                        ++lastWordCharCount;
                        spaceCharCount = 0;
                    }

                    ++data;
                    ++lineCharCount;
                    lineWidth += charWidth;
                }
            }
        }

        if (!_keepLineTrailingSpaces && !keepTextTrailingSpaces)
        {
            lineWidth -= spaceCharCount * charHandler.SpaceCharWidth;
        }

        textLineInfos.Add(new TextLineInfo(offsetX, offsetY, lineWidth, lineCharCount));
        return textLineInfos;
    }

    /// <summary><c>getLineWidth</c> (ui_text.cpp:162-192).</summary>
    private static int GetLineWidth(DialogFont charHandler, string text, int start, int count, bool keepTrailingSpaces)
    {
        int width = 0;
        if (keepTrailingSpaces)
        {
            for (int i = start; i < start + count; ++i)
            {
                width += charHandler.GetWidth(text[i]);
            }

            return width;
        }

        int spaceWidth = 0;
        int spaceCharWidth = charHandler.SpaceCharWidth;
        for (int i = start; i < start + count; ++i)
        {
            char c = text[i];
            if (c == SpaceChar)
            {
                spaceWidth += spaceCharWidth;
            }
            else if (c != LineSeparatorChar)
            {
                width += spaceWidth + charHandler.GetWidth(c);
                spaceWidth = 0;
            }
        }

        return width;
    }

    private int GetLineWidth(DialogFont charHandler, int start, int count, bool keepTrailingSpaces) =>
        GetLineWidth(charHandler, _text, start, count, keepTrailingSpaces);

    /// <summary><c>getTextLineArea</c> (ui_text.cpp:210-227).</summary>
    private Rect GetTextLineArea(DialogFont charHandler, int start, int count)
    {
        Sprite first = charHandler.GetSprite(_text[start]);
        Rect area = new(first.OffsetX, first.OffsetY, first.Width, first.Height);

        for (int i = start + 1; i < start + count; ++i)
        {
            Sprite sprite = charHandler.GetSprite(_text[i]);
            int spriteY = sprite.OffsetY;
            if (spriteY < area.Y)
            {
                area = area with { Height = area.Height + (area.Y - spriteY), Y = spriteY };
                area = area with { Height = Math.Max(area.Height, sprite.Height) };
            }
            else
            {
                area = area with { Height = Math.Max(area.Height, spriteY - area.Y + sprite.Height) };
            }

            area = area with { Width = area.Width + sprite.OffsetX + sprite.Width };
        }

        return area;
    }

    /// <summary><c>getMaxCharacterCount</c> (ui_text.cpp:239-254).</summary>
    private int GetMaxCharacterCount(DialogFont charHandler, int start, int count, int maxWidth)
    {
        int width = 0;
        for (int i = 0; i < count; ++i)
        {
            width += charHandler.GetWidth(_text[start + i]);
            if (width > maxWidth)
            {
                return i;
            }
        }

        return count;
    }

    /// <summary><c>renderSingleLine</c> (ui_text.cpp:256-293), public variant that draws an arbitrary string with the given font.</summary>
    public static void RenderSingleLineText(IcnAssets? assets, FontType fontType, string text, int x, int y, Sprite output, Rect imageRoi)
    {
        if (output.Width <= 0 || output.Height <= 0 || text.Length == 0)
        {
            return;
        }

        var helper = new DialogText(assets, text, fontType);
        helper.RenderSingleLine(helper.CreateFont(), 0, text.Length, x, y, output, imageRoi);
    }

    /// <summary><c>renderSingleLine</c> (ui_text.cpp:256-293).</summary>
    private void RenderSingleLine(DialogFont charHandler, int start, int count, int x, int y, Sprite output, Rect imageRoi)
    {
        int offsetX = x;
        int spaceCharWidth = charHandler.SpaceCharWidth;

        for (int i = start; i < start + count; ++i)
        {
            char c = _text[i];
            if (c == SpaceChar)
            {
                offsetX += spaceCharWidth;
                continue;
            }

            if (c == LineSeparatorChar)
            {
                continue;
            }

            Sprite charSprite = charHandler.GetSprite(c);
            if (charSprite.Width == 0 || charSprite.Height == 0)
            {
                offsetX += charSprite.Width + charSprite.OffsetX;
                continue;
            }

            Rect charRoi = new(offsetX + charSprite.OffsetX, y + charSprite.OffsetY, charSprite.Width, charSprite.Height);
            Rect overlapped = imageRoi.Intersect(charRoi);

            ImageOps.Blit(
                charSprite,
                overlapped.X - charRoi.X,
                overlapped.Y - charRoi.Y,
                output,
                overlapped.X,
                overlapped.Y,
                overlapped.Width,
                overlapped.Height);

            offsetX += charSprite.Width + charSprite.OffsetX;
        }
    }

    /// <summary><c>getMaxWordWidth</c> (ui_text.cpp:279-311).</summary>
    private static int GetMaxWordWidth(string text, int start, int count, DialogFont charHandler)
    {
        int maxWidth = 1;
        int width = 0;

        for (int i = start; i < start + count; ++i)
        {
            char c = text[i];
            if (c == SpaceChar || c == LineSeparatorChar)
            {
                if (width == 0 && c == SpaceChar)
                {
                    width = charHandler.GetWidth(c);
                }

                if (maxWidth < width)
                {
                    maxWidth = width;
                }

                width = 0;
            }
            else
            {
                width += charHandler.GetWidth(c);
            }
        }

        return Math.Max(maxWidth, width);
    }

    /// <summary><c>getTruncationSymbolWidth</c> (ui_text.cpp:1474-1488) for the "..." symbol.</summary>
    private static int GetTruncationSymbolWidth(DialogFont charHandler)
    {
        int width = 0;
        foreach (char c in "...")
        {
            width += charHandler.GetWidth(c);
        }

        return width;
    }
}
