using System.Text;

namespace Hedin.UI.Components.BlogPost;

/// <summary>
/// A piece of blog post body text. When <see cref="Url"/> is set the piece renders as a link with <see cref="Text"/> as its label.
/// </summary>
internal sealed record BlogPostBodySegment(string Text, string? Url = null)
{
    public bool IsLink => Url is not null;
}

/// <summary>
/// Splits blog post body text into plain text and links.
/// Recognises <c>[label](url)</c> and bare <c>http(s)://</c> URLs; anything else stays plain text.
/// </summary>
internal static class BlogPostBodyParser
{
    private const string Ellipsis = "...";

    // Sentence punctuation directly after a bare URL belongs to the sentence, not the URL.
    private static readonly char[] TrailingPunctuation = ['.', ',', ';', ':', '!', '?'];

    public static IReadOnlyList<BlogPostBodySegment> Parse(string text)
    {
        var segments = new List<BlogPostBodySegment>();
        var plainText = new StringBuilder();
        var position = 0;

        while (position < text.Length)
        {
            if (TryReadLabelledLink(text, position, out var segment, out var length)
                || TryReadBareUrl(text, position, out segment, out length))
            {
                if (segment.IsLink)
                {
                    FlushPlainText();
                    segments.Add(segment);
                }
                else
                {
                    plainText.Append(segment.Text);
                }

                position += length;
                continue;
            }

            plainText.Append(text[position]);
            position++;
        }

        FlushPlainText();
        return segments;

        void FlushPlainText()
        {
            if (plainText.Length == 0) return;
            segments.Add(new BlogPostBodySegment(plainText.ToString()));
            plainText.Clear();
        }
    }

    public static int VisibleLength(IEnumerable<BlogPostBodySegment> segments) => segments.Sum(segment => segment.Text.Length);

    /// <summary>
    /// Cuts the segments after <paramref name="maxLength"/> visible characters and appends "...".
    /// A link is never split: when the cut falls inside one, the whole link is kept.
    /// </summary>
    public static IReadOnlyList<BlogPostBodySegment> Truncate(IReadOnlyList<BlogPostBodySegment> segments, int maxLength)
    {
        var truncated = new List<BlogPostBodySegment>();
        var remaining = maxLength;

        foreach (var segment in segments)
        {
            if (remaining <= 0) break;

            if (segment.IsLink || segment.Text.Length <= remaining)
            {
                truncated.Add(segment);
                remaining -= segment.Text.Length;
                continue;
            }

            truncated.Add(segment with { Text = segment.Text[..remaining] });
            remaining = 0;
        }

        truncated.Add(new BlogPostBodySegment(Ellipsis));
        return truncated;
    }

    private static bool TryReadLabelledLink(string text, int start, out BlogPostBodySegment segment, out int length)
    {
        segment = null!;
        length = 0;
        if (text[start] != '[') return false;

        var labelEnd = text.IndexOfAny([']', '[', '\n'], start + 1);
        if (labelEnd < 0 || text[labelEnd] != ']') return false;
        if (labelEnd + 1 >= text.Length || text[labelEnd + 1] != '(') return false;

        // Also stop at whitespace and '[' (the next possible link), so repeated "[a](" without a closing parenthesis stays linear.
        var urlStart = labelEnd + 2;
        var urlEnd = urlStart;
        while (urlEnd < text.Length && text[urlEnd] != ')' && text[urlEnd] != '[' && !char.IsWhiteSpace(text[urlEnd])) urlEnd++;
        if (urlEnd >= text.Length || text[urlEnd] != ')') return false;

        if (!TryGetHttpUrl(text[urlStart..urlEnd], out var url)) return false;

        var label = text[(start + 1)..labelEnd];
        segment = new BlogPostBodySegment(string.IsNullOrWhiteSpace(label) ? text[urlStart..urlEnd] : label, url);
        length = urlEnd - start + 1;
        return true;
    }

    private static bool TryReadBareUrl(string text, int start, out BlogPostBodySegment segment, out int length)
    {
        segment = null!;
        length = 0;
        if (start > 0 && char.IsLetterOrDigit(text[start - 1])) return false;
        if (!text.AsSpan(start).StartsWith("http://", StringComparison.OrdinalIgnoreCase)
            && !text.AsSpan(start).StartsWith("https://", StringComparison.OrdinalIgnoreCase)) return false;

        var tokenEnd = start;
        while (tokenEnd < text.Length && !char.IsWhiteSpace(text[tokenEnd])) tokenEnd++;

        var urlEnd = TrimTrailingCharacters(text, start, tokenEnd);
        var candidate = text[start..urlEnd];
        if (!TryGetHttpUrl(candidate, out var url))
        {
            // Consume the whole token as plain text so later "http" occurrences in it are not re-scanned (keeps parsing linear).
            segment = new BlogPostBodySegment(text[start..tokenEnd]);
            length = tokenEnd - start;
            return true;
        }

        segment = new BlogPostBodySegment(candidate, url);
        length = candidate.Length;
        return true;
    }

    private static int TrimTrailingCharacters(string text, int start, int end)
    {
        var openParentheses = 0;
        var closeParentheses = 0;
        for (var i = start; i < end; i++)
        {
            if (text[i] == '(') openParentheses++;
            else if (text[i] == ')') closeParentheses++;
        }

        while (end > start)
        {
            var last = text[end - 1];
            var isUnmatchedClosingParenthesis = last == ')' && closeParentheses > openParentheses;
            if (!TrailingPunctuation.Contains(last) && !isUnmatchedClosingParenthesis) break;
            if (last == ')') closeParentheses--;
            end--;
        }

        return end;
    }

    // Returns the normalised URL so the rendered href is exactly the http(s) URL that was validated.
    private static bool TryGetHttpUrl(string candidate, out string url)
    {
        url = "";
        if (!Uri.TryCreate(candidate, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
            || string.IsNullOrEmpty(uri.Host)) return false;

        url = uri.AbsoluteUri;
        return true;
    }
}
