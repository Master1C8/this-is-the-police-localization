using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using TMPro;

namespace VNRevival
{
    public static class TextShaper
    {
        private static readonly Dictionary<string, string> Exact =
            new Dictionary<string, string>(StringComparer.Ordinal);
        private static readonly Dictionary<string, string> Spans =
            new Dictionary<string, string>(StringComparer.Ordinal);
        private static readonly int Mode;
        private static readonly bool RightToLeft;
        private static readonly Dictionary<TMP_Text, bool> OriginalDirections =
            new Dictionary<TMP_Text, bool>();
        private sealed class AlignmentState
        {
            public TextAlignmentOptions Original;
            public TextAlignmentOptions Applied;
        }
        private static readonly Dictionary<TMP_Text, AlignmentState> Alignments =
            new Dictionary<TMP_Text, AlignmentState>();

        private static TextAlignmentOptions MirrorAlignment(TextAlignmentOptions value)
        {
            // These are the game's actual legacy TMP enum members, not the
            // bit flags used by later TMP versions. Preserve vertical anchors.
            switch (value)
            {
                case TextAlignmentOptions.TopLeft: return TextAlignmentOptions.TopRight;
                case TextAlignmentOptions.TopRight: return TextAlignmentOptions.TopLeft;
                case TextAlignmentOptions.Left: return TextAlignmentOptions.Right;
                case TextAlignmentOptions.Right: return TextAlignmentOptions.Left;
                case TextAlignmentOptions.BottomLeft: return TextAlignmentOptions.BottomRight;
                case TextAlignmentOptions.BottomRight: return TextAlignmentOptions.BottomLeft;
                case TextAlignmentOptions.BaselineLeft: return TextAlignmentOptions.BaselineRight;
                case TextAlignmentOptions.BaselineRight: return TextAlignmentOptions.BaselineLeft;
                case TextAlignmentOptions.MidlineLeft: return TextAlignmentOptions.MidlineRight;
                case TextAlignmentOptions.MidlineRight: return TextAlignmentOptions.MidlineLeft;
                case TextAlignmentOptions.CaplineLeft: return TextAlignmentOptions.CaplineRight;
                case TextAlignmentOptions.CaplineRight: return TextAlignmentOptions.CaplineLeft;
                default: return value;
            }
        }

        private static void RestoreAlignment(TMP_Text target)
        {
            AlignmentState state;
            if (!Alignments.TryGetValue(target, out state)) return;
            // A native layout change after our write belongs to the game.
            if (target.alignment == state.Applied) target.alignment = state.Original;
            Alignments.Remove(target);
        }

        private static void ApplyDirection(TMP_Text target, string value)
        {
            if (!OriginalDirections.ContainsKey(target))
                OriginalDirections.Add(target, target.isRightToLeftText);
            bool rtl = RequiresRightToLeft(value);
            target.isRightToLeftText = rtl;
            if (!rtl) { RestoreAlignment(target); return; }
            AlignmentState state;
            if (!Alignments.TryGetValue(target, out state))
            {
                state = new AlignmentState { Original = target.alignment };
                Alignments.Add(target, state);
            }
            else if (target.alignment != state.Applied)
                state.Original = target.alignment;
            state.Applied = MirrorAlignment(state.Original);
            if (target.alignment != state.Applied) target.alignment = state.Applied;
        }

        public static void RestoreDirection(TMP_Text target)
        {
            RestoreAlignment(target);
            bool original;
            if (OriginalDirections.TryGetValue(target, out original))
            {
                target.isRightToLeftText = original;
                OriginalDirections.Remove(target);
            }
        }
        private static readonly HashSet<string> Unmapped=new HashSet<string>(StringComparer.Ordinal);
        public static string[] GetUnmappedSpans() {var values=new string[Unmapped.Count];Unmapped.CopyTo(values);return values;}

        static TextShaper()
        {
            Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(
                "VNRevival.ShapingMap"
            );
            if (stream == null)
                throw new IOException("VN Revival shaping map resource is missing");
            using (stream)
            using (var reader = new StreamReader(stream, new UTF8Encoding(false, true)))
            {
                string header = reader.ReadLine();
                string[] headerFields = header == null ? new string[0] : header.Split('\t');
                if (headerFields.Length != 3 || headerFields[0] != "VNREVIVAL1")
                    throw new IOException("VN Revival shaping map header is invalid");
                Mode = Int32.Parse(headerFields[1], CultureInfo.InvariantCulture);
                RightToLeft = headerFields[2] == "1";
                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    if (line.Trim().Length==0)
                        continue;
                    string[] fields = line.Split('\t');
                    if (fields.Length != 3 || (fields[0] != "E" && fields[0] != "S"))
                        throw new IOException("VN Revival shaping map row is invalid");
                    string logical = Decode(fields[1]);
                    string shaped = Decode(fields[2]);
                    Dictionary<string, string> target = fields[0] == "E" ? Exact : Spans;
                    target.Add(logical, shaped);
                }
            }
        }

        private static string Decode(string value)
        {
            return Encoding.UTF8.GetString(Convert.FromBase64String(value));
        }

        private static bool IsBaseCharacter(char value)
        {
            // Arabic/Persian digits are LTR numeric runs, not joining letters.
            // Putting them into an RTL HarfBuzz script span reverses numbers.
            if(Char.IsDigit(value))return false;
            int codepoint = value;
            switch (Mode)
            {
                case 1:
                    return (codepoint >= 0x0600 && codepoint <= 0x06FF)
                        || (codepoint >= 0x0750 && codepoint <= 0x077F)
                        || (codepoint >= 0x08A0 && codepoint <= 0x08FF);
                case 2:
                    return codepoint >= 0x0590 && codepoint <= 0x05FF;
                case 3:
                    return (codepoint >= 0x0900 && codepoint <= 0x097F)
                        || (codepoint >= 0xA8E0 && codepoint <= 0xA8FF);
                case 4:
                    return codepoint >= 0x0E00 && codepoint <= 0x0E7F;
                default:
                    return false;
            }
        }

        private static bool IsJoinerOrMark(char value)
        {
            if (value == '\u200C' || value == '\u200D')
                return true;
            UnicodeCategory category = CharUnicodeInfo.GetUnicodeCategory(value);
            return category == UnicodeCategory.NonSpacingMark
                || category == UnicodeCategory.SpacingCombiningMark
                || category == UnicodeCategory.EnclosingMark;
        }

        private static bool IsPreparedScriptCharacter(char value)
        {
            // Build-time HarfBuzz shaping stores contextual glyph instances in
            // the BMP private-use area. Those values no longer carry Arabic or
            // Hebrew Unicode bidi classes, so recognize them explicitly.
            return value >= '\uE000' && value <= '\uF8FF';
        }

        private static bool ContainsPreparedScript(string value)
        {
            foreach (char character in value)
            {
                if (IsPreparedScriptCharacter(character))
                    return true;
            }
            return false;
        }

        private static bool ContainsLtrContent(string value)
        {
            foreach (char character in value)
            {
                if ((character >= 'A' && character <= 'Z')
                    || (character >= 'a' && character <= 'z')
                    || Char.IsDigit(character))
                    return true;
            }
            return false;
        }

        private static string CompensateLtrRun(string value)
        {
            if (!RightToLeft || !ContainsLtrContent(value))
                return value;
            int start = 0;
            // A separator before an LTR value belongs to the preceding RTL
            // label. Reversing it with the number glues both words together.
            while (start < value.Length && (Char.IsWhiteSpace(value[start])
                || ":;,،؛".IndexOf(value[start]) >= 0))
                start++;
            int end = value.Length;
            while (end > start && Char.IsWhiteSpace(value[end - 1]))
                end--;
            char[] characters = value.Substring(start, end - start).ToCharArray();
            Array.Reverse(characters);
            return value.Substring(0, start)
                + new string(characters)
                + value.Substring(end);
        }

        private static bool TryReadKnownTmpTag(string value, int position, out int tagEnd)
        {
            tagEnd = -1;
            if (position >= value.Length || value[position] != '<')
                return false;
            int end = value.IndexOf('>', position + 1);
            if (end < 0)
                return false;
            string body = value.Substring(position + 1, end - position - 1);
            if (body.StartsWith("/", StringComparison.Ordinal))
                body = body.Substring(1);
            int equals = body.IndexOf('=');
            string name = equals >= 0 ? body.Substring(0, equals) : body;
            if (!name.Equals("b", StringComparison.OrdinalIgnoreCase)
                && !name.Equals("u", StringComparison.OrdinalIgnoreCase)
                && !name.Equals("s", StringComparison.OrdinalIgnoreCase)
                && !name.Equals("style", StringComparison.OrdinalIgnoreCase)
                && !name.Equals("size", StringComparison.OrdinalIgnoreCase)
                && !name.Equals("color", StringComparison.OrdinalIgnoreCase)
                && !name.Equals("i", StringComparison.OrdinalIgnoreCase)
                && !name.Equals("br", StringComparison.OrdinalIgnoreCase))
                return false;
            tagEnd = end;
            return true;
        }

        private static string ShapeFallback(string value)
        {
            var output = new StringBuilder(value.Length);
            int position = 0;
            while (position < value.Length)
            {
                // TMP must receive rich-text tags byte-for-byte. Reversing the
                // Latin characters inside a tag makes the parser render the
                // markup literally (for example, <style=CarName>).
                int tagEnd;
                if (TryReadKnownTmpTag(value, position, out tagEnd))
                {
                    output.Append(value.Substring(position, tagEnd - position + 1));
                    position = tagEnd + 1;
                    continue;
                }
                if (!IsBaseCharacter(value[position]))
                {
                    int runEnd = position + 1;
                    while (runEnd < value.Length
                        && (value[runEnd] != '<'
                            || !TryReadKnownTmpTag(value, runEnd, out tagEnd))
                        && !IsBaseCharacter(value[runEnd]))
                        runEnd++;
                    output.Append(CompensateLtrRun(value.Substring(position, runEnd - position)));
                    position = runEnd;
                    continue;
                }
                int end = position + 1;
                while (end < value.Length && (IsBaseCharacter(value[end]) || IsJoinerOrMark(value[end])))
                    end++;
                string span = value.Substring(position, end - position);
                string shaped;
                if (Spans.TryGetValue(span, out shaped))
                {
                    output.Append(shaped);
                    position = end;
                    continue;
                }

                // A longest-substring guess may use the wrong joining form.
                // Preserve the unknown value, record it, and let the capture
                // guard stop before accepting a frame with unproven shaping.
                Unmapped.Add(span);output.Append(span);position=end;continue;

            }
            return output.ToString();
        }

        public static string Shape(string value)
        {
            if (String.IsNullOrEmpty(value))
                return value;
            // Serialized UI and inventory fields may already contain shaped
            // PUA glyphs. Never shape or compensate those strings a second
            // time; SetText still enables RTL so TMP performs its one intended
            // visual reversal and restores pre-compensated Latin runs.
            if (RightToLeft && ContainsPreparedScript(value))
                return value;
            // Pure-LTR dynamic values (player names, dates, timestamps) must
            // not be pre-reversed when the locale itself is RTL. Compensation
            // is required only for a mixed value that will actually enable
            // TMP's RTL mode.
            if (RightToLeft && !RequiresRightToLeft(value))
                return value;
            string shaped;
            if (Exact.TryGetValue(value, out shaped))
                return shaped;
            return ShapeFallback(value);
        }

        // Called at the shared geometry-input boundary for both native TMP
        // renderers. Authored text properties, IDs and game comparisons remain
        // logical. Also covers SetText(format), StringBuilder and char arrays.
        public static int[] PrepareBuffer(TMP_Text target,int[] input)
        {
            if(!VnrFontRuntime.Active) { RestoreDirection(target); return input; }
            if(input==null)return input;
            var logical=new StringBuilder();
            for(int i=0;i<input.Length && input[i]!=0;i++)logical.Append(Char.ConvertFromUtf32(input[i]));
            string value=logical.ToString();
            ApplyDirection(target,value);
            string shaped=Shape(value);
            if(shaped==value)return input;
            int[] output=new int[shaped.Length+1];int n=0;
            for(int i=0;i<shaped.Length;i++) {
                if(Char.IsHighSurrogate(shaped[i]) && i+1<shaped.Length)output[n++]=Char.ConvertToUtf32(shaped[i],shaped[++i]);
                else output[n++]=shaped[i];
            }
            return output;
        }

        private static bool RequiresRightToLeft(string value)
        {
            if (!RightToLeft || String.IsNullOrEmpty(value))
                return false;
            foreach (char character in value)
            {
                if (IsBaseCharacter(character) || IsPreparedScriptCharacter(character))
                    return true;
            }
            return false;
        }

        public static void SetText(TMP_Text target, string value)
        {
            // Dynamic save metadata can stay Latin even in an RTL locale
            // (player names and Unity's English DateTime formatting). TMP's
            // RTL switch reverses those LTR-only values character-by-character,
            // so enable it only when this particular value contains script
            // characters that actually require RTL layout.
            if (VnrFontRuntime.Active)
            {
                ApplyDirection(target, value);
                target.text = Shape(value);
            }
            else
            {
                RestoreDirection(target);
                target.text = value;
            }
        }
    }
}
