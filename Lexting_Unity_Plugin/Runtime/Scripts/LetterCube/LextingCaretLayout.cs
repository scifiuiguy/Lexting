using System.Reflection;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SpatialGestureText.LetterCube
{
    /// <summary>
    /// Text layout helpers for caret placement (Unity <see cref="InputField"/> / <see cref="TextGenerator"/>).
    /// </summary>
    public static class LextingCaretLayout
    {
        public static int ClampIndex(InputField field, int index)
        {
            var text = field.text ?? "";
            return Mathf.Clamp(index, 0, text.Length);
        }

        /// <summary>
        /// Bottom-left of the caret in the Text graphic's local space (origin at the Text pivot — same space as <c>OnPopulateMesh</c> verts).
        /// </summary>
        public static Vector2 CursorLocalPosition(InputField field, int index)
        {
            return TryGetCaretBarRect(field, index, out Vector2 bottomLeft, out _)
                ? bottomLeft
                : FallbackCaretBottomLeft(field, index);
        }

        /// <summary>
        /// Maps a point in Text local space (pivot origin, same as glyph verts) to a child
        /// <see cref="RectTransform.anchoredPosition"/> when that child uses <paramref name="childAnchor"/>.
        /// </summary>
        public static Vector2 MeshLocalToAnchoredPosition(RectTransform textRect, Vector2 meshLocal, Vector2 childAnchor)
        {
            Rect rect = textRect.rect;
            Vector2 anchorPoint = new Vector2(
                Mathf.Lerp(rect.xMin, rect.xMax, childAnchor.x),
                Mathf.Lerp(rect.yMin, rect.yMax, childAnchor.y));
            return meshLocal - anchorPoint;
        }

        /// <summary>
        /// Caret bottom-left and height in Text local space (pivot origin).
        /// X comes from the glyph quad; height is the whole line so the bar does not resize per character.
        /// </summary>
        public static bool TryGetCaretBarRect(InputField field, int index, out Vector2 bottomLeft, out float height)
        {
            bottomLeft = default;
            height = 0f;
            if (field?.textComponent == null)
                return false;

            EnsureTextGenerator(field);
            var text = field.textComponent;
            var gen = text.cachedTextGenerator;
            int len = field.text?.Length ?? 0;
            index = ClampIndex(field, index);

            if (gen.lineCount == 0 || len == 0)
                return false;

            // Do not clamp through characterCountVisible. A space is a real caret slot even when it has no glyph quad.
            int probe = Mathf.Clamp(index >= len ? len - 1 : index, 0, Mathf.Max(0, gen.characters.Count - 1));
            int lineIndex = DetermineCharacterLine(probe, gen);
            if (!TryGetLineBox(text, lineIndex, out float lineYMin, out float lineHeight))
                return false;

            if (!TryGetCaretBoundaryX(text, index, len, out float caretX))
                return false;

            bottomLeft = new Vector2(caretX, lineYMin);
            height = lineHeight;
            return true;
        }

        /// <summary>
        /// One highlight segment for <paramref name="lineIndex"/> inside [selStart, selEnd).
        /// A wrapped line uses that line's own right edge. The other endpoint's X belongs on its own line,
        /// otherwise the start marker appears to jump up and the highlight stops at the column above it.
        /// </summary>
        public static bool TryGetLineSelectionRect(InputField field, int selStart, int selEnd, int lineIndex,
            out Vector2 bottomLeft, out float width, out float height)
        {
            bottomLeft = default;
            width = 0f;
            height = 0f;
            if (field?.textComponent == null || selEnd <= selStart)
                return false;

            EnsureTextGenerator(field);
            var text = field.textComponent;
            var gen = text.cachedTextGenerator;
            int len = field.text?.Length ?? 0;
            if (gen.lineCount == 0 || lineIndex < 0 || lineIndex >= gen.lineCount)
                return false;

            int lineStart = Mathf.Clamp(gen.lines[lineIndex].startCharIdx, 0, len);
            int lineLimit = lineIndex + 1 < gen.lineCount
                ? Mathf.Clamp(gen.lines[lineIndex + 1].startCharIdx, lineStart, len)
                : len;
            int from = Mathf.Max(selStart, lineStart);
            int to = Mathf.Min(selEnd, lineLimit);
            if (from >= to)
                return false;

            if (!TryGetCaretBarRect(field, from, out Vector2 origin, out height))
                return false;

            float x1;
            if (to >= lineLimit && lineLimit > lineStart)
            {
                if (!TryGetCharacterRightX(text, lineLimit - 1, len, out x1))
                    return false;
            }
            else if (!TryGetCaretBoundaryX(text, to, len, out x1))
                return false;

            float x0 = origin.x;
            if (x1 < x0)
            {
                float swap = x0;
                x0 = x1;
                x1 = swap;
            }

            bottomLeft = new Vector2(x0, origin.y);
            width = Mathf.Max(1f, x1 - x0);
            return true;
        }

        /// <summary>Right edge of one character. The next line's pen is the left margin, so it is not used.</summary>
        private static bool TryGetCharacterRightX(Text text, int charIndex, int textLength, out float x)
        {
            x = 0f;
            if (!TryGetCaretBoundaryX(text, charIndex, textLength, out float left))
                return false;

            var gen = text.cachedTextGenerator;
            int next = charIndex + 1;
            if (next < textLength
                && next < gen.characters.Count
                && DetermineCharacterLine(charIndex, gen) == DetermineCharacterLine(next, gen)
                && TryGetCaretBoundaryX(text, next, textLength, out float nextPen)
                && nextPen > left)
            {
                x = nextPen;
                return true;
            }

            float ppu = Mathf.Max(text.pixelsPerUnit, 0.0001f);
            float width = charIndex >= 0 && charIndex < gen.characters.Count
                ? gen.characters[charIndex].charWidth / ppu
                : 0f;
            float lineH = LineHeightUnits(text, DetermineCharacterLine(Mathf.Max(0, charIndex), gen));
            if (width < lineH * 0.15f || width > lineH * 0.75f)
            {
                string value = text.text ?? "";
                bool space = charIndex >= 0 && charIndex < value.Length
                    && (value[charIndex] == ' ' || value[charIndex] == '\t');
                width = space ? lineH * 0.28f : lineH * 0.45f;
            }

            x = left + width;
            return true;
        }

        /// <summary>Quad bounds in Text local space (unitsPerPixel + pixel snap, same as UGUI Text mesh).</summary>
        private static bool TryGetCharacterQuadBounds(Text text, int charIndex, out Rect bounds)
        {
            bounds = default;
            var gen = text.cachedTextGenerator;
            var verts = gen.verts;
            if (verts == null || charIndex < 0 || charIndex >= gen.characterCountVisible)
                return false;

            int baseIdx = charIndex * 4;
            int usableCount = UsableVertCount(gen);
            if (baseIdx + 3 >= usableCount)
                return false;

            float minX = float.MaxValue, maxX = float.MinValue, minY = float.MaxValue, maxY = float.MinValue;
            for (int v = 0; v < 4; v++)
            {
                Vector3 p = TextVertLocalPosition(text, verts[baseIdx + v]);
                minX = Mathf.Min(minX, p.x);
                maxX = Mathf.Max(maxX, p.x);
                minY = Mathf.Min(minY, p.y);
                maxY = Mathf.Max(maxY, p.y);
            }

            bounds = Rect.MinMaxRect(minX, minY, maxX, maxY);
            return true;
        }

        private static float LineHeightUnits(Text text, int lineIndex)
        {
            var gen = text.cachedTextGenerator;
            float units = 1f / text.pixelsPerUnit;
            if (lineIndex >= 0 && lineIndex < gen.lineCount)
                return Mathf.Max(gen.lines[lineIndex].height * units, 1f);
            return Mathf.Max(text.fontSize * units, 1f);
        }

        /// <summary>
        /// Glyph quads are sometimes a bad read (extra generator verts). Those quads span to the end of the
        /// string or across two lines. Reject them so caret X and line height stay on the real glyph.
        /// </summary>
        private static bool IsInlierQuad(Rect quad, float lineHeight)
        {
            if (quad.width < 0.01f || quad.height < 0.01f)
                return false;
            if (quad.height > lineHeight * 1.35f)
                return false;
            if (quad.width > lineHeight * 2.5f)
                return false;
            return true;
        }

        private static bool TryGetInlierQuad(Text text, int charIndex, float lineHeight, out Rect quad)
        {
            quad = default;
            return TryGetCharacterQuadBounds(text, charIndex, out quad) && IsInlierQuad(quad, lineHeight);
        }

        /// <summary>
        /// Caret X for the boundary before <paramref name="caretIndex"/> (or after the last character at length).
        /// Uses the generator pen for that index, shifted so the first letter's pen matches its glyph.
        /// Glyph quads are not one-per-character once spaces are in the string, and reading them by character
        /// index drew the bar several characters to the right of the index backspace uses.
        /// </summary>
        private static bool TryGetCaretBoundaryX(Text text, int caretIndex, int textLength, out float x)
        {
            x = 0f;
            if (!TryGetRawPenX(text, caretIndex, textLength, out float pen))
                return false;
            x = pen + FirstLetterPenBias(text, textLength);
            return true;
        }

        /// <summary>
        /// Generator pen in mesh space, before glyph alignment.
        /// A space often reports the same cursorPos as the next letter, so the bar for "before the word"
        /// and "after the previous word" drew on top of each other and a typed letter landed one character off.
        /// Trust a real step. Replace a stuck or huge step with one character of advance, then snap back
        /// to the generator when the next step is real. Do not sum advances along the whole string.
        /// </summary>
        private static bool TryGetRawPenX(Text text, int caretIndex, int textLength, out float x)
        {
            x = 0f;
            var gen = text.cachedTextGenerator;
            if (gen.characters.Count == 0 || textLength <= 0)
                return false;

            int lastChar = Mathf.Min(textLength, gen.characters.Count) - 1;
            if (lastChar < 0)
                return false;

            int probe = Mathf.Clamp(caretIndex >= textLength ? lastChar : caretIndex, 0, lastChar);
            int line = DetermineCharacterLine(probe, gen);
            int lineStart = Mathf.Clamp(gen.lines[line].startCharIdx, 0, lastChar);
            if (!TryGetGeneratorPenX(text, lineStart, out float pen))
                return false;

            float lineH = LineHeightUnits(text, line);
            int lastStep = Mathf.Min(caretIndex, textLength);
            for (int i = lineStart; i < lastStep && i < textLength; i++)
            {
                bool nextOnLine = i + 1 <= lastChar
                    && DetermineCharacterLine(i, gen) == DetermineCharacterLine(Mathf.Min(i + 1, lastChar), gen);
                if (nextOnLine
                    && TryGetGeneratorPenX(text, i, out float here)
                    && TryGetGeneratorPenX(text, i + 1, out float next)
                    && IsPlausiblePenStep(next - here, lineH))
                {
                    pen = next;
                    continue;
                }

                pen += PlausibleAdvance(text, i, lineH);
            }

            x = pen;
            return true;
        }

        private static bool TryGetGeneratorPenX(Text text, int charIndex, out float x)
        {
            x = 0f;
            var gen = text.cachedTextGenerator;
            if (charIndex < 0 || charIndex >= gen.characters.Count)
                return false;
            float ppu = Mathf.Max(text.pixelsPerUnit, 0.0001f);
            x = gen.characters[charIndex].cursorPos.x / ppu + TextMeshRoundingOffset(text).x;
            return true;
        }

        private static bool IsPlausiblePenStep(float delta, float lineH)
        {
            return delta >= lineH * 0.08f && delta <= lineH * 0.75f;
        }

        /// <summary>One character of width. A running-x charWidth is rejected so the bar cannot walk off the line.</summary>
        private static float PlausibleAdvance(Text text, int charIndex, float lineH)
        {
            var gen = text.cachedTextGenerator;
            float ppu = Mathf.Max(text.pixelsPerUnit, 0.0001f);
            float width = charIndex >= 0 && charIndex < gen.characters.Count
                ? gen.characters[charIndex].charWidth / ppu
                : 0f;
            if (width < lineH * 0.08f || width > lineH * 0.75f)
            {
                string value = text.text ?? "";
                bool space = charIndex >= 0 && charIndex < value.Length
                    && (value[charIndex] == ' ' || value[charIndex] == '\t');
                width = space ? lineH * 0.28f : lineH * 0.45f;
            }
            return width;
        }

        /// <summary>
        /// Constant that puts the first letter's pen on that letter's quad. Later indices keep the generator's spacing.
        /// </summary>
        private static float FirstLetterPenBias(Text text, int textLength)
        {
            string value = text.text ?? "";
            int limit = Mathf.Min(textLength, value.Length);
            if (limit <= 0)
                return 0f;
            float lineH = LineHeightUnits(text, 0);
            for (int i = 0; i < limit; i++)
            {
                char c = value[i];
                if (c == ' ' || c == '\t' || c == '\n' || c == '\r')
                    break;
                if (!TryGetInlierQuad(text, i, lineH, out Rect quad))
                    continue;
                if (!TryGetRawPenX(text, i, textLength, out float pen))
                    return 0f;
                return quad.xMin - pen;
            }
            return 0f;
        }

        private static bool TryGetLineBox(Text text, int lineIndex, out float yMin, out float height)
        {
            yMin = 0f;
            height = 0f;
            var gen = text.cachedTextGenerator;
            if (lineIndex < 0 || lineIndex >= gen.lineCount)
                return false;

            float lineH = LineHeightUnits(text, lineIndex);
            int lineStart = gen.lines[lineIndex].startCharIdx;
            int lineEnd = GetLineEndPosition(gen, lineIndex);
            float top = float.MinValue;
            for (int i = lineStart; i < lineEnd && i < gen.characterCountVisible; ++i)
            {
                if (!TryGetInlierQuad(text, i, lineH, out Rect quad))
                    continue;
                top = Mathf.Max(top, quad.yMax);
            }

            if (top == float.MinValue)
            {
                float units = 1f / text.pixelsPerUnit;
                var rect = text.rectTransform.rect;
                top = rect.yMax - SumLineHeights(lineIndex, gen) * units;
            }

            height = lineH;
            yMin = top - lineH;
            return true;
        }

        private static int UsableVertCount(TextGenerator gen)
        {
            int count = gen.verts?.Count ?? 0;
            int expected = gen.characterCountVisible * 4;
            if (count >= expected + 4)
                return expected;
            return count;
        }

        private static Vector2 TextMeshRoundingOffset(Text text)
        {
            var verts = text.cachedTextGenerator.verts;
            if (verts == null || verts.Count == 0)
                return Vector2.zero;
            float unitsPerPixel = 1f / text.pixelsPerUnit;
            Vector2 scaled = new Vector2(verts[0].position.x, verts[0].position.y) * unitsPerPixel;
            return text.PixelAdjustPoint(scaled) - scaled;
        }

        private static Vector3 TextVertLocalPosition(Text text, UIVertex vert)
        {
            float unitsPerPixel = 1f / text.pixelsPerUnit;
            Vector2 rounding = TextMeshRoundingOffset(text);
            Vector3 p = vert.position * unitsPerPixel;
            p.x += rounding.x;
            p.y += rounding.y;
            return p;
        }

        private static Vector2 FallbackCaretBottomLeft(InputField field, int index)
        {
            EnsureTextGenerator(field);
            var text = field.textComponent;
            var gen = text.cachedTextGenerator;
            var rect = text.rectTransform.rect;
            float ppu = text.pixelsPerUnit;
            int len = field.text?.Length ?? 0;
            index = ClampIndex(field, index);

            float caretHeight = FallbackCaretBarHeight(field, gen);
            if (gen.characterCountVisible == 0)
                return new Vector2(rect.xMin, rect.yMax - caretHeight);

            int adjustedPos = Mathf.Max(0, index);
            float x;
            int lineIndex;
            if (adjustedPos >= len)
            {
                int last = Mathf.Clamp(len - 1, 0, gen.characterCountVisible - 1);
                var ch = gen.characters[last];
                x = (ch.cursorPos.x + ch.charWidth) / ppu;
                lineIndex = DetermineCharacterLine(last, gen);
            }
            else
            {
                int i = Mathf.Clamp(adjustedPos, 0, gen.characterCountVisible - 1);
                var ch = gen.characters[i];
                x = ch.cursorPos.x / ppu;
                lineIndex = DetermineCharacterLine(i, gen);
            }

            if (x > rect.xMax)
                x = rect.xMax;

            float lineHeights = SumLineHeights(lineIndex, gen);
            float yTop = rect.yMax - lineHeights / ppu;
            return new Vector2(x, yTop - caretHeight);
        }

        private static float FallbackCaretBarHeight(InputField field, TextGenerator gen)
        {
            if (field.textComponent.resizeTextForBestFit)
                return gen.fontSizeUsedForBestFit / field.textComponent.pixelsPerUnit;
            return field.textComponent.fontSize;
        }

        private static float SumLineHeights(int endLine, TextGenerator generator)
        {
            float height = 0f;
            for (int i = 0; i < endLine && i < generator.lineCount; ++i)
                height += generator.lines[i].height;
            return height;
        }

        public static int LineUpCharacterPosition(InputField field, int originalPos, bool goToFirstChar)
        {
            var generator = field.textComponent.cachedTextGenerator;
            if (originalPos >= generator.characterCountVisible)
                return 0;

            var originChar = generator.characters[originalPos];
            int originLine = DetermineCharacterLine(originalPos, generator);
            if (originLine - 1 < 0)
                return goToFirstChar ? 0 : originalPos;

            int endCharIdx = generator.lines[originLine].startCharIdx - 1;
            for (int i = generator.lines[originLine - 1].startCharIdx; i < endCharIdx; ++i)
            {
                if (generator.characters[i].cursorPos.x >= originChar.cursorPos.x)
                    return i;
            }
            return endCharIdx;
        }

        public static int LineDownCharacterPosition(InputField field, int originalPos, bool goToLastChar)
        {
            var generator = field.textComponent.cachedTextGenerator;
            if (originalPos >= generator.characterCountVisible)
                return field.text.Length;

            var originChar = generator.characters[originalPos];
            int originLine = DetermineCharacterLine(originalPos, generator);
            if (originLine + 1 >= generator.lineCount)
                return goToLastChar ? field.text.Length : originalPos;

            int endCharIdx = GetLineEndPosition(generator, originLine + 1);
            for (int i = generator.lines[originLine + 1].startCharIdx; i < endCharIdx; ++i)
            {
                if (generator.characters[i].cursorPos.x >= originChar.cursorPos.x)
                    return i;
            }
            return endCharIdx;
        }

        public static int DetermineCharacterLine(int charPos, TextGenerator generator)
        {
            for (int i = 0; i < generator.lineCount - 1; ++i)
            {
                if (generator.lines[i + 1].startCharIdx > charPos)
                    return i;
            }
            return generator.lineCount - 1;
        }

        public static int GetLineEndPosition(TextGenerator gen, int line)
        {
            line = Mathf.Max(line, 0);
            if (line + 1 < gen.lines.Count)
                return gen.lines[line + 1].startCharIdx;
            return gen.characterCountVisible;
        }

        /// <summary>
        /// Inclusive caret indices on one line. The last line's end is <c>text.Length</c>, including the trailing space.
        /// </summary>
        public static void LineCaretRange(InputField field, int lineIndex, out int first, out int lastInclusive)
        {
            EnsureTextGenerator(field);
            int len = field.text?.Length ?? 0;
            var gen = field.textComponent.cachedTextGenerator;
            if (gen.lineCount == 0)
            {
                first = 0;
                lastInclusive = len;
                return;
            }

            lineIndex = Mathf.Clamp(lineIndex, 0, gen.lineCount - 1);
            first = Mathf.Clamp(gen.lines[lineIndex].startCharIdx, 0, len);
            if (lineIndex >= gen.lineCount - 1)
                lastInclusive = len;
            else
                lastInclusive = Mathf.Clamp(GetLineEndPosition(gen, lineIndex), first, len);
        }

        public static int CharacterIndexFromLineLocalX(InputField field, int lineIndex, float normalizedX)
        {
            normalizedX = Mathf.Clamp01(normalizedX);
            EnsureTextGenerator(field);
            var text = field.textComponent;
            var gen = text.cachedTextGenerator;
            if (gen.lineCount == 0)
                return 0;

            lineIndex = Mathf.Clamp(lineIndex, 0, gen.lineCount - 1);
            int len = field.text?.Length ?? 0;
            if (!TryGetLineCaretSpan(text, lineIndex, len, out int lineStart, out int lastSlot, out float lineMinX, out float lineMaxX))
                return ClampIndex(field, lineStart);

            float targetX;
            if (lineMinX <= lineMaxX)
                targetX = Mathf.Lerp(lineMinX, lineMaxX, normalizedX);
            else
            {
                var rect = text.rectTransform.rect;
                targetX = normalizedX * rect.width;
            }

            int best = lineStart;
            float bestDist = float.MaxValue;
            for (int i = lineStart; i <= lastSlot; ++i)
            {
                if (!TryGetCaretBoundaryX(text, i, len, out float charX))
                    continue;
                float d = Mathf.Abs(charX - targetX);
                if (d < bestDist)
                {
                    bestDist = d;
                    best = i;
                }
            }
            return ClampIndex(field, best);
        }

        /// <summary>Caret-slot X extent for one line. Last line includes the caret after a trailing space.</summary>
        private static bool TryGetLineCaretSpan(Text text, int lineIndex, int textLength, out int lineStart, out int lastSlot, out float minX, out float maxX)
        {
            lineStart = 0;
            lastSlot = 0;
            minX = float.MaxValue;
            maxX = float.MinValue;
            var gen = text.cachedTextGenerator;
            if (lineIndex < 0 || lineIndex >= gen.lineCount)
                return false;
            lineStart = gen.lines[lineIndex].startCharIdx;
            int lineEnd = GetLineEndPosition(gen, lineIndex);
            if (lineStart >= lineEnd && textLength <= lineStart)
                return false;
            bool lastLine = lineIndex >= gen.lineCount - 1;
            lastSlot = lastLine ? textLength : lineEnd - 1;
            for (int i = lineStart; i <= lastSlot; ++i)
            {
                if (!TryGetCaretBoundaryX(text, i, textLength, out float boundary))
                    continue;
                minX = Mathf.Min(minX, boundary);
                maxX = Mathf.Max(maxX, boundary);
            }
            return true;
        }

        /// <summary>
        /// Start of the previous word, which is the character after that word's leading space.
        /// A caret already on a word start moves to the prior word. A caret inside a word moves to that word's start.
        /// </summary>
        public static int PreviousWordBoundary(string text, int caret)
        {
            if (string.IsNullOrEmpty(text) || caret <= 0)
                return 0;
            caret = Mathf.Clamp(caret, 0, text.Length);
            int i = caret - 1;
            while (i > 0 && !IsWordChar(text[i]))
                i--;
            while (i > 0 && IsWordChar(text[i - 1]))
                i--;
            return i;
        }

        /// <summary>
        /// Start of the next word: after the current word and after its trailing space.
        /// The space stays with the word it follows, so the landing index is the next word's first letter.
        /// </summary>
        public static int NextWordBoundary(string text, int caret)
        {
            if (string.IsNullOrEmpty(text))
                return 0;
            caret = Mathf.Clamp(caret, 0, text.Length);
            int i = caret;
            while (i < text.Length && IsWordChar(text[i]))
                i++;
            while (i < text.Length && !IsWordChar(text[i]))
                i++;
            return i;
        }

        /// <summary>Beginning of the word that owns this index, after the previous word's trailing space.</summary>
        public static int WordStartAtCaret(string text, int caret)
        {
            if (string.IsNullOrEmpty(text))
                return 0;
            caret = Mathf.Clamp(caret, 0, text.Length);
            if (caret >= text.Length)
                return PreviousWordBoundary(text, caret);
            if (IsWordChar(text[caret]))
                return StartOfWordAt(text, caret);
            int i = caret;
            while (i < text.Length && !IsWordChar(text[i]))
                i++;
            return i;
        }

        public static int EndOfWordAt(string text, int indexInsideWord)
        {
            if (string.IsNullOrEmpty(text))
                return 0;
            indexInsideWord = Mathf.Clamp(indexInsideWord, 0, text.Length - 1);
            int i = indexInsideWord;
            while (i < text.Length && IsWordChar(text[i]))
                i++;
            return i;
        }

        public static int StartOfWordAt(string text, int indexInsideWord)
        {
            if (string.IsNullOrEmpty(text))
                return 0;
            indexInsideWord = Mathf.Clamp(indexInsideWord, 0, text.Length - 1);
            int i = indexInsideWord;
            while (i > 0 && IsWordChar(text[i - 1]))
                i--;
            return i;
        }

        private static bool IsWordChar(char c) => char.IsLetterOrDigit(c) || c == '\'' || c == '_';

        public static string GetSelectedText(InputField field)
        {
            int a = field.selectionAnchorPosition;
            int f = field.selectionFocusPosition;
            if (a == f)
                return "";
            int start = Mathf.Min(a, f);
            int end = Mathf.Max(a, f);
            var text = field.text ?? "";
            if (end > text.Length)
                end = text.Length;
            return text.Substring(start, end - start);
        }

        public static void EnsureTextGenerator(InputField field)
        {
            if (field?.textComponent == null)
                return;
            var text = field.text ?? "";
            field.textComponent.cachedTextGenerator.Invalidate();
            field.textComponent.cachedTextGenerator.Populate(
                text,
                field.textComponent.GetGenerationSettings(field.textComponent.rectTransform.rect.size));
        }

        /// <summary>
        /// Default word-mode punctuation is a trailing space. A leading space with nothing after the word
        /// is that same space on the wrong side (Quest field edits were inserting it at caret 0).
        /// </summary>
        public static string EnsureTrailingWordPunctuation(string value)
        {
            if (string.IsNullOrEmpty(value))
                return value;
            if (value.Length > 1 && value[0] == ' ')
            {
                char last = value[value.Length - 1];
                bool closed = last == ' ' || last == '\n' || ".!?,:;\"'".IndexOf(last) >= 0;
                if (!closed)
                    return value.TrimStart(' ') + " ";
            }
            return value;
        }

        private static void ActivateForCaret(InputField field)
        {
            if (field == null || !field.interactable)
                return;
            if (field.caretBlinkRate > 0f)
                field.caretBlinkRate = 0f;
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(field.gameObject);
            field.ActivateInputField();
        }

        private static void ScrollCaretIntoView(InputField field)
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            typeof(InputField).GetMethod("ScrollCaret", flags)?.Invoke(field, null);
        }

        private static void ApplyCaretIndices(InputField field, int anchor, int focus)
        {
            int len = field.text?.Length ?? 0;
            anchor = Mathf.Clamp(anchor, 0, len);
            focus = Mathf.Clamp(focus, 0, len);
            ActivateForCaret(field);
            field.selectionAnchorPosition = anchor;
            field.selectionFocusPosition = focus;
            field.caretPosition = focus;
            field.ForceLabelUpdate();
            ScrollCaretIntoView(field);
            // Quest often reverts caret after text sync; assign twice in one frame.
            field.caretPosition = focus;
            field.selectionAnchorPosition = anchor;
            field.selectionFocusPosition = focus;
            field.ForceLabelUpdate();
        }

        public static void SetSelection(InputField field, int anchor, int focus)
        {
            if (field == null)
                return;
            EnsureTextGenerator(field);
            ApplyCaretIndices(field, anchor, focus);
        }

        public static void SetCaret(InputField field, int index)
        {
            if (field == null)
                return;
            EnsureTextGenerator(field);
            index = ClampIndex(field, index);
            ApplyCaretIndices(field, index, index);
        }

        /// <summary>Quest/programmatic updates drop focus and blink the caret off; keep tail caret drawn every frame.</summary>
        public static void MaintainCaret(InputField field, int index)
        {
            if (field == null || !field.interactable)
                return;
            index = ClampIndex(field, index);
            if (field.caretBlinkRate > 0f)
                field.caretBlinkRate = 0f;
            if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject != field.gameObject)
                EventSystem.current.SetSelectedGameObject(field.gameObject);
            field.ActivateInputField();
            if (field.caretPosition == index
                && field.selectionAnchorPosition == index
                && field.selectionFocusPosition == index)
                return;
            field.selectionAnchorPosition = index;
            field.selectionFocusPosition = index;
            field.caretPosition = index;
            field.ForceLabelUpdate();
        }
    }
}