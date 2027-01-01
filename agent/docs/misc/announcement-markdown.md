# Announcement body formatting

Firebase `body` and `body_en` values are stored and fetched without modification. The mod renders a limited Markdown subset in the announcement body:

- `**text**` becomes bold.
- `[label](https://example.com)` becomes `label (https://example.com)`. Only absolute HTTP and HTTPS URLs without whitespace, markup delimiters, or embedded credentials are displayed as link destinations; links are text, not clickable controls.
- Newlines, headings (`#` through `######` followed by a space), and unordered or ordered list markers are preserved in readable text form.
- Other text is escaped for TextMesh Pro. HTML and TextMesh Pro markup supplied in the content are never interpreted.

The same formatting is applied to known-issue titles and bodies. Japanese and English fields are selected using the current game language with the existing fallback behavior.
