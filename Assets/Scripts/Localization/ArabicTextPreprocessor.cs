using System.Collections.Generic;
using System.Text;
using TMPro;

namespace Localization
{
    /// <summary>
    /// Shapes logical Arabic strings into Unicode Presentation Forms-B with Lam-Alef ligatures,
    /// mirrors paired brackets, and reverses embedded LTR runs for <see cref="TMP_Text.isRightToLeftText"/>.
    /// </summary>
    public sealed class ArabicTextPreprocessor : ITextPreprocessor
    {
        private readonly struct GlyphForms
        {
            public readonly char Isolated;
            public readonly char Final;
            public readonly char Initial;
            public readonly char Medial;

            public bool CanJoinBefore => Isolated != '\uFE80';
            public bool CanJoinAfter => Initial != '\0';

            public GlyphForms(char isolated, char final, char initial, char medial)
            {
                Isolated = isolated;
                Final = final;
                Initial = initial;
                Medial = medial;
            }
        }

        public static readonly ArabicTextPreprocessor Instance = new ArabicTextPreprocessor();

        private static readonly Dictionary<char, GlyphForms> ArabicForms = new Dictionary<char, GlyphForms>
        {
            { '\u0621', new GlyphForms('\uFE80', '\uFE80', '\0', '\0') },
            { '\u0622', new GlyphForms('\uFE81', '\uFE82', '\0', '\0') },
            { '\u0623', new GlyphForms('\uFE83', '\uFE84', '\0', '\0') },
            { '\u0624', new GlyphForms('\uFE85', '\uFE86', '\0', '\0') },
            { '\u0625', new GlyphForms('\uFE87', '\uFE88', '\0', '\0') },
            { '\u0626', new GlyphForms('\uFE89', '\uFE8A', '\uFE8B', '\uFE8C') },
            { '\u0627', new GlyphForms('\uFE8D', '\uFE8E', '\0', '\0') },
            { '\u0628', new GlyphForms('\uFE8F', '\uFE90', '\uFE91', '\uFE92') },
            { '\u0629', new GlyphForms('\uFE93', '\uFE94', '\0', '\0') },
            { '\u062A', new GlyphForms('\uFE95', '\uFE96', '\uFE97', '\uFE98') },
            { '\u062B', new GlyphForms('\uFE99', '\uFE9A', '\uFE9B', '\uFE9C') },
            { '\u062C', new GlyphForms('\uFE9D', '\uFE9E', '\uFE9F', '\uFEA0') },
            { '\u062D', new GlyphForms('\uFEA1', '\uFEA2', '\uFEA3', '\uFEA4') },
            { '\u062E', new GlyphForms('\uFEA5', '\uFEA6', '\uFEA7', '\uFEA8') },
            { '\u062F', new GlyphForms('\uFEA9', '\uFEAA', '\0', '\0') },
            { '\u0630', new GlyphForms('\uFEAB', '\uFEAC', '\0', '\0') },
            { '\u0631', new GlyphForms('\uFEAD', '\uFEAE', '\0', '\0') },
            { '\u0632', new GlyphForms('\uFEAF', '\uFEB0', '\0', '\0') },
            { '\u0633', new GlyphForms('\uFEB1', '\uFEB2', '\uFEB3', '\uFEB4') },
            { '\u0634', new GlyphForms('\uFEB5', '\uFEB6', '\uFEB7', '\uFEB8') },
            { '\u0635', new GlyphForms('\uFEB9', '\uFEBA', '\uFEBB', '\uFEBC') },
            { '\u0636', new GlyphForms('\uFEBD', '\uFEBE', '\uFEBF', '\uFEC0') },
            { '\u0637', new GlyphForms('\uFEC1', '\uFEC2', '\uFEC3', '\uFEC4') },
            { '\u0638', new GlyphForms('\uFEC5', '\uFEC6', '\uFEC7', '\uFEC8') },
            { '\u0639', new GlyphForms('\uFEC9', '\uFECA', '\uFECB', '\uFECC') },
            { '\u063A', new GlyphForms('\uFECD', '\uFECE', '\uFECF', '\uFED0') },
            { '\u0640', new GlyphForms('\u0640', '\u0640', '\u0640', '\u0640') },
            { '\u0641', new GlyphForms('\uFED1', '\uFED2', '\uFED3', '\uFED4') },
            { '\u0642', new GlyphForms('\uFED5', '\uFED6', '\uFED7', '\uFED8') },
            { '\u0643', new GlyphForms('\uFED9', '\uFEDA', '\uFEDB', '\uFEDC') },
            { '\u0644', new GlyphForms('\uFEDD', '\uFEDE', '\uFEDF', '\uFEE0') },
            { '\u0645', new GlyphForms('\uFEE1', '\uFEE2', '\uFEE3', '\uFEE4') },
            { '\u0646', new GlyphForms('\uFEE5', '\uFEE6', '\uFEE7', '\uFEE8') },
            { '\u0647', new GlyphForms('\uFEE9', '\uFEEA', '\uFEEB', '\uFEEC') },
            { '\u0648', new GlyphForms('\uFEED', '\uFEEE', '\0', '\0') },
            { '\u0649', new GlyphForms('\uFEEF', '\uFEF0', '\0', '\0') },
            { '\u064A', new GlyphForms('\uFEF1', '\uFEF2', '\uFEF3', '\uFEF4') },
        };

        private ArabicTextPreprocessor()
        {
        }

        public string PreprocessText(string text)
        {
            if (text.Length == 0)
            {
                return text;
            }

            StringBuilder shaped = new StringBuilder(text.Length);
            ShapeArabicAndPreserveTags(text, shaped);

            char[] buffer = shaped.ToString().ToCharArray();
            ReverseLtrRunsAndMirrorBrackets(buffer);
            return new string(buffer);
        }

        private static void ShapeArabicAndPreserveTags(string text, StringBuilder output)
        {
            int length = text.Length;
            int i = 0;

            while (i < length)
            {
                char current = text[i];

                if (current == '<')
                {
                    int tagEnd = FindClosingTagIndex(text, i);
                    if (tagEnd > i)
                    {
                        output.Append(text, i, tagEnd - i + 1);
                        i = tagEnd + 1;
                        continue;
                    }
                }

                if (current == '\u0644' && TryResolveLamAlefLigature(text, i, out char isolatedLig, out char finalLig, out int nextIndex, out int markStart, out int markCount))
                {
                    bool prevJoinsAfter = DoesPreviousJoinAfter(text, i);
                    output.Append(prevJoinsAfter ? finalLig : isolatedLig);
                    if (markCount > 0)
                    {
                        output.Append(text, markStart, markCount);
                    }

                    i = nextIndex + 1;
                    continue;
                }

                if (ArabicForms.TryGetValue(current, out GlyphForms forms))
                {
                    bool prevJoinsAfter = DoesPreviousJoinAfter(text, i);
                    bool nextJoinsBefore = DoesNextJoinBefore(text, i);

                    if (prevJoinsAfter && nextJoinsBefore && forms.Medial != '\0')
                    {
                        output.Append(forms.Medial);
                    }
                    else if (prevJoinsAfter && forms.Final != '\0' && current != '\u0621')
                    {
                        output.Append(forms.Final);
                    }
                    else if (nextJoinsBefore && forms.Initial != '\0')
                    {
                        output.Append(forms.Initial);
                    }
                    else
                    {
                        output.Append(forms.Isolated);
                    }

                    i++;
                    continue;
                }

                output.Append(current);
                i++;
            }
        }

        private static bool TryResolveLamAlefLigature(
            string text,
            int lamIndex,
            out char isolated,
            out char final,
            out int alefIndex,
            out int markStart,
            out int markCount)
        {
            isolated = '\0';
            final = '\0';
            alefIndex = -1;
            markStart = lamIndex + 1;
            markCount = 0;

            int idx = lamIndex + 1;
            while (idx < text.Length && IsTransparentMark(text[idx]))
            {
                markCount++;
                idx++;
            }

            if (idx >= text.Length)
            {
                return false;
            }

            switch (text[idx])
            {
                case '\u0622':
                    isolated = '\uFEF5';
                    final = '\uFEF6';
                    alefIndex = idx;
                    return true;
                case '\u0623':
                    isolated = '\uFEF7';
                    final = '\uFEF8';
                    alefIndex = idx;
                    return true;
                case '\u0625':
                    isolated = '\uFEF9';
                    final = '\uFEFA';
                    alefIndex = idx;
                    return true;
                case '\u0627':
                    isolated = '\uFEFB';
                    final = '\uFEFC';
                    alefIndex = idx;
                    return true;
                default:
                    return false;
            }
        }

        private static bool DoesPreviousJoinAfter(string text, int index)
        {
            int idx = index - 1;
            while (idx >= 0)
            {
                char ch = text[idx];
                if (IsTransparentMark(ch))
                {
                    idx--;
                    continue;
                }

                if (ch == '>' || ch == '\n' || ch == '\r')
                {
                    return false;
                }

                if (idx > 0 && IsAlefVariant(ch))
                {
                    int beforeIdx = idx - 1;
                    while (beforeIdx >= 0 && IsTransparentMark(text[beforeIdx]))
                    {
                        beforeIdx--;
                    }

                    if (beforeIdx >= 0 && text[beforeIdx] == '\u0644')
                    {
                        return false;
                    }
                }

                return ArabicForms.TryGetValue(ch, out GlyphForms prevForms) && prevForms.CanJoinAfter;
            }

            return false;
        }

        private static bool DoesNextJoinBefore(string text, int index)
        {
            int idx = index + 1;
            while (idx < text.Length)
            {
                char ch = text[idx];
                if (IsTransparentMark(ch))
                {
                    idx++;
                    continue;
                }

                if (ch == '<' || ch == '\n' || ch == '\r')
                {
                    return false;
                }

                return ArabicForms.TryGetValue(ch, out GlyphForms nextForms) && nextForms.CanJoinBefore;
            }

            return false;
        }

        private static int FindClosingTagIndex(string text, int openIndex)
        {
            for (int i = openIndex + 1; i < text.Length; i++)
            {
                char c = text[i];
                if (c == '<' || c == '\n' || c == '\r')
                {
                    return -1;
                }

                if (c == '>')
                {
                    return i;
                }
            }

            return -1;
        }

        private static void ReverseLtrRunsAndMirrorBrackets(char[] buffer)
        {
            int length = buffer.Length;
            int i = 0;

            while (i < length)
            {
                char current = buffer[i];

                if (current == '<')
                {
                    int tagEnd = FindClosingTagIndex(buffer, i);
                    if (tagEnd > i)
                    {
                        i = tagEnd + 1;
                        continue;
                    }
                }

                if (IsLtrCore(current) || IsLtrSignStart(buffer, i, length))
                {
                    int runStart = i;
                    int lastLtrIndex = IsLtrCore(current) ? i : i + 1;
                    int j = lastLtrIndex + 1;

                    while (j < length)
                    {
                        char next = buffer[j];
                        if (next == '<' || next == '\n' || next == '\r')
                        {
                            break;
                        }

                        if (IsLtrCore(next))
                        {
                            lastLtrIndex = j;
                            j++;
                            continue;
                        }

                        if (next == '%' && j > runStart && IsAsciiDigit(buffer[j - 1]))
                        {
                            lastLtrIndex = j;
                            j++;
                            continue;
                        }

                        if (IsLtrConnector(next))
                        {
                            j++;
                            continue;
                        }

                        break;
                    }

                    ReverseRange(buffer, runStart, lastLtrIndex);
                    i = lastLtrIndex + 1;
                    continue;
                }

                buffer[i] = MirrorBracket(current);
                i++;
            }
        }

        private static int FindClosingTagIndex(char[] buffer, int openIndex)
        {
            for (int i = openIndex + 1; i < buffer.Length; i++)
            {
                char c = buffer[i];
                if (c == '<' || c == '\n' || c == '\r')
                {
                    return -1;
                }

                if (c == '>')
                {
                    return i;
                }
            }

            return -1;
        }

        private static void ReverseRange(char[] buffer, int left, int right)
        {
            while (left < right)
            {
                char tmp = buffer[left];
                buffer[left] = buffer[right];
                buffer[right] = tmp;
                left++;
                right--;
            }
        }

        private static char MirrorBracket(char c)
        {
            switch (c)
            {
                case '(': return ')';
                case ')': return '(';
                case '[': return ']';
                case ']': return '[';
                case '\u00AB': return '\u00BB';
                case '\u00BB': return '\u00AB';
                default: return c;
            }
        }

        private static bool IsTransparentMark(char c)
        {
            return (c >= '\u064B' && c <= '\u065F') || c == '\u0670';
        }

        private static bool IsAlefVariant(char c)
        {
            return c == '\u0622' || c == '\u0623' || c == '\u0625' || c == '\u0627';
        }

        private static bool IsAsciiDigit(char c)
        {
            return c >= '0' && c <= '9';
        }

        private static bool IsLtrCore(char c)
        {
            return (c >= '0' && c <= '9')
                || (c >= 'A' && c <= 'Z')
                || (c >= 'a' && c <= 'z');
        }

        private static bool IsLtrSignStart(char[] buffer, int index, int length)
        {
            char c = buffer[index];
            return (c == '+' || c == '-') && index + 1 < length && IsAsciiDigit(buffer[index + 1]);
        }

        private static bool IsLtrConnector(char c)
        {
            return c == '.' || c == ',' || c == ':' || c == '/' || c == '-' || c == '+' || c == '\u00D7' || c == '%' || c == ' ';
        }
    }
}
