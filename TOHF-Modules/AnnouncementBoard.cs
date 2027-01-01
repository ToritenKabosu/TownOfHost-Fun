using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Assets.InnerNet;
using AmongUs.Data;
using BepInEx;
using Newtonsoft.Json.Linq;
using UnityEngine.Networking;

namespace TownOfHost;

public static class AnnouncementBoard
{
    private const string ApiKey = "AIzaSyDKgR6WBaqx3p4xoMFdGZiZPqoPA5DE7JY";
    private const string QueryUrl = "https://firestore.googleapis.com/v1/projects/town-of-host-fun/databases/(default)/documents:runQuery";
    private const string QueryBody = "{\"structuredQuery\":{\"from\":[{\"collectionId\":\"announcements\"}],\"where\":{\"fieldFilter\":{\"field\":{\"fieldPath\":\"published\"},\"op\":\"EQUAL\",\"value\":{\"booleanValue\":true}}},\"limit\":20}}";
    private const string SeenFileName = "TOHF_AnnouncementSeen.txt";

    private sealed class Issue
    {
        public string Title, TitleEn, Body, BodyEn, Status;
    }

    private sealed class Item
    {
        public string Id, Title, TitleEn, Summary, SummaryEn, Body, BodyEn, Severity, UpdatedAt;
        public List<string> Versions = new();
        public List<Issue> Issues = new();
        public DateTime? StartsAt, EndsAt;
        public string SeenKey => $"{Id}|{UpdatedAt}";
    }

    private static List<Item> Items = new();
    private static HashSet<string> Seen = new();

    public static bool HasAnnouncements => Items.Count > 0;
    public static bool HasUnreadAnnouncements => Items.Any(item => !Seen.Contains(item.SeenKey));
    public static string UnreadTooltipText => IsJapanese() ? "お知らせがあります！" : "New announcements!";

    public static IEnumerator Run()
    {
        Items = new();
        yield return Fetch();
        LoadSeen();
        global::ModNewsHistory.RefreshAnnouncements();
    }

    private static IEnumerator Fetch()
    {
        var request = new UnityWebRequest($"{QueryUrl}?key={ApiKey}", "POST")
        {
            uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(QueryBody)),
            downloadHandler = new DownloadHandlerBuffer(),
            timeout = 15
        };
        request.SetRequestHeader("Content-Type", "application/json");
        yield return request.SendWebRequest();
        if (request.result != UnityWebRequest.Result.Success)
        {
            Logger.Info($"Fetch failed: {request.responseCode}", "AnnouncementBoard");
            yield break;
        }

        try
        {
            Items = Parse(request.downloadHandler.text);
        }
        catch (Exception ex)
        {
            Logger.Exception(ex, "AnnouncementBoard.Parse");
        }
    }

    private static string Str(JToken fields, string key)
        => fields?[key]?["stringValue"]?.ToString() ?? "";

    private static DateTime? Time(JToken fields, string key)
    {
        var s = Str(fields, key);
        if (s == "") return null;
        return DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var d) ? d : null;
    }

    private static int Rank(string severity) => severity switch { "critical" => 2, "warning" => 1, _ => 0 };

    private static List<Item> Parse(string json)
    {
        var result = new List<Item>();
        var now = DateTime.UtcNow;
        var root = JObject.Parse("{\"r\":" + json + "}");
        for (var entry = root["r"]?.First; entry != null; entry = entry.Next)
        {
            var document = entry["document"];
            if (document == null) continue;
            var fields = document["fields"];
            if (fields == null) continue;

            var item = new Item
            {
                Id = document["name"]?.ToString().Split('/').Last() ?? "",
                Title = Str(fields, "title"),
                TitleEn = Str(fields, "title_en"),
                Summary = Str(fields, "summary"),
                SummaryEn = Str(fields, "summary_en"),
                Body = Str(fields, "body"),
                BodyEn = Str(fields, "body_en"),
                Severity = Str(fields, "severity"),
                UpdatedAt = Str(fields, "updated_at"),
                StartsAt = Time(fields, "starts_at"),
                EndsAt = Time(fields, "ends_at"),
            };

            var versions = fields["versions"]?["arrayValue"]?["values"];
            if (versions != null)
                for (var v = versions.First; v != null; v = v.Next)
                {
                    var s = v["stringValue"]?.ToString();
                    if (!string.IsNullOrEmpty(s)) item.Versions.Add(s);
                }

            var issues = fields["issues"]?["arrayValue"]?["values"];
            if (issues != null)
                for (var v = issues.First; v != null; v = v.Next)
                {
                    var f = v["mapValue"]?["fields"];
                    if (f == null) continue;
                    item.Issues.Add(new Issue
                    {
                        Title = Str(f, "title"),
                        TitleEn = Str(f, "title_en"),
                        Body = Str(f, "body"),
                        BodyEn = Str(f, "body_en"),
                        Status = Str(f, "status"),
                    });
                }

            if (item.StartsAt.HasValue && item.StartsAt.Value > now) continue;
            if (item.EndsAt.HasValue && item.EndsAt.Value < now) continue;
            if (item.Versions.Count > 0 && !item.Versions.Contains(Main.PluginVersion)) continue;
            result.Add(item);
        }

        return result
            .OrderByDescending(i => Rank(i.Severity))
            .ThenByDescending(i => i.UpdatedAt, StringComparer.Ordinal)
            .ToList();
    }

    private static bool IsJapanese()
        => TranslationController.Instance != null
           && TranslationController.Instance.currentLanguage.languageID == SupportedLangs.Japanese;

    private static string Pick(string ja, string en)
    {
        if (IsJapanese()) return string.IsNullOrEmpty(ja) ? en : ja;
        return string.IsNullOrEmpty(en) ? ja : en;
    }

    private static string SeverityPrefix(string severity) => severity switch
    {
        "critical" => IsJapanese() ? "【重要】" : "[Urgent] ",
        "warning" => IsJapanese() ? "【注意】" : "[Notice] ",
        _ => ""
    };

    private static string StatusText(string status) => status switch
    {
        "fixed" => IsJapanese() ? "修正済み" : "Fixed",
        "fixing" => IsJapanese() ? "修正中" : "Fixing",
        "workaround" => IsJapanese() ? "回避策あり" : "Workaround",
        _ => IsJapanese() ? "調査中" : "Investigating"
    };

    private static string NormalizeBody(string body)
    {
        if (string.IsNullOrEmpty(body)) return "";
        return body.Replace("\r\n", "\n").Replace('\r', '\n').Trim('\r', '\n');
    }

    private static string FormatMarkdownBody(string body)
    {
        var normalized = NormalizeBody(body);
        if (normalized.Length == 0) return "";

        var lines = normalized.Split('\n');
        var result = new StringBuilder(normalized.Length);
        for (var i = 0; i < lines.Length; i++)
        {
            if (i > 0) result.Append('\n');

            var line = lines[i];
            var headingLength = 0;
            while (headingLength < line.Length && headingLength < 6 && line[headingLength] == '#')
                headingLength++;

            if (headingLength > 0 && headingLength < line.Length && line[headingLength] == ' ')
            {
                result.Append("<b>").Append(RenderInlineMarkdown(line.Substring(headingLength + 1))).Append("</b>");
                continue;
            }

            var indentLength = 0;
            while (indentLength < line.Length && (line[indentLength] == ' ' || line[indentLength] == '\t'))
                indentLength++;

            var markerLength = GetListMarkerLength(line, indentLength);
            if (markerLength > 0)
            {
                AppendEscapedText(result, line.Substring(0, indentLength));
                if (char.IsDigit(line[indentLength]))
                    AppendEscapedText(result, line.Substring(indentLength, markerLength));
                else
                    result.Append("- ");
                result.Append(RenderInlineMarkdown(line.Substring(indentLength + markerLength)));
                continue;
            }

            result.Append(RenderInlineMarkdown(line));
        }

        return result.ToString();
    }

    private static int GetListMarkerLength(string line, int start)
    {
        if (start >= line.Length) return 0;
        if ((line[start] == '-' || line[start] == '+' || line[start] == '*')
            && start + 1 < line.Length && char.IsWhiteSpace(line[start + 1]))
            return 2;

        var index = start;
        while (index < line.Length && char.IsDigit(line[index]))
            index++;

        return index > start && index + 1 < line.Length && line[index] == '.' && char.IsWhiteSpace(line[index + 1])
            ? index - start + 2
            : 0;
    }

    private static string RenderInlineMarkdown(string text, bool parseBold = true)
    {
        var result = new StringBuilder(text.Length);
        for (var i = 0; i < text.Length;)
        {
            if (parseBold && i + 1 < text.Length && text[i] == '*' && text[i + 1] == '*')
            {
                var end = text.IndexOf("**", i + 2, StringComparison.Ordinal);
                if (end > i + 2)
                {
                    result.Append("<b>")
                        .Append(RenderInlineMarkdown(text.Substring(i + 2, end - i - 2), false))
                        .Append("</b>");
                    i = end + 2;
                    continue;
                }
            }

            if (text[i] == '[')
            {
                var labelEnd = text.IndexOf("](", i + 1, StringComparison.Ordinal);
                var urlEnd = labelEnd < 0 ? -1 : text.IndexOf(')', labelEnd + 2);
                if (labelEnd > i + 1 && urlEnd > labelEnd + 2)
                {
                    var label = text.Substring(i + 1, labelEnd - i - 1);
                    var url = text.Substring(labelEnd + 2, urlEnd - labelEnd - 2);
                    AppendEscapedText(result, label);
                    if (IsAllowedAnnouncementUrl(url))
                        result.Append(" (").Append(EscapeTmpText(url)).Append(')');
                    i = urlEnd + 1;
                    continue;
                }
            }

            AppendEscapedCharacter(result, text[i]);
            i++;
        }

        return result.ToString();
    }

    private static bool IsAllowedAnnouncementUrl(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return false;
        foreach (var character in value)
            if (char.IsWhiteSpace(character) || character == '<' || character == '>')
                return false;

        return Uri.TryCreate(value, UriKind.Absolute, out var uri)
               && uri.IsWellFormedOriginalString()
               && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
               && !string.IsNullOrEmpty(uri.Host)
               && string.IsNullOrEmpty(uri.UserInfo);
    }

    private static string EscapeTmpText(string text)
    {
        var result = new StringBuilder(text.Length);
        AppendEscapedText(result, text);
        return result.ToString();
    }

    private static void AppendEscapedText(StringBuilder result, string text)
    {
        foreach (var character in text)
            AppendEscapedCharacter(result, character);
    }

    private static void AppendEscapedCharacter(StringBuilder result, char character)
    {
        switch (character)
        {
            case '&': result.Append("&amp;"); break;
            case '<': result.Append("&lt;"); break;
            case '>': result.Append("&gt;"); break;
            default: result.Append(character); break;
        }
    }

    private static string SeenPath => Path.Combine(Paths.ConfigPath, SeenFileName);

    private static void LoadSeen()
    {
        Seen = new();
        try
        {
            if (!File.Exists(SeenPath)) return;
            foreach (var line in File.ReadAllLines(SeenPath))
                if (!string.IsNullOrEmpty(line)) Seen.Add(line);
        }
        catch (Exception ex)
        {
            Logger.Exception(ex, "AnnouncementBoard.LoadSeen");
        }
    }

    private static void MarkRead()
    {
        foreach (var item in Items) Seen.Add(item.SeenKey);
        try
        {
            File.WriteAllLines(SeenPath, Seen.Where(key => Items.Any(item => item.SeenKey == key)));
        }
        catch (Exception ex)
        {
            Logger.Exception(ex, "AnnouncementBoard.SaveSeen");
        }
    }

    private static string BuildBody(Item item)
    {
        var sb = new StringBuilder();
        var body = Pick(item.Body, item.BodyEn);
        if (string.IsNullOrEmpty(body)) body = Pick(item.Summary, item.SummaryEn);
        if (!string.IsNullOrEmpty(body)) sb.Append(FormatMarkdownBody(body));

        if (item.Issues.Count > 0)
        {
            if (sb.Length > 0) sb.Append("\n\n");
            sb.Append("<b>").Append(IsJapanese() ? "不具合の状況" : "Known issues").Append("</b>");
            foreach (var issue in item.Issues)
            {
                sb.Append("\n\n");

                var issueTitle = NormalizeBody(Pick(issue.Title, issue.TitleEn));
                if (!string.IsNullOrEmpty(issueTitle))
                    sb.Append("<b>").Append(FormatMarkdownBody(issueTitle)).Append("</b>");

                sb.Append(issueTitle.Length > 0 ? "\n" : "").Append("<b>[")
                    .Append(StatusText(issue.Status))
                    .Append("]</b>");

                var issueBody = NormalizeBody(Pick(issue.Body, issue.BodyEn));
                if (!string.IsNullOrEmpty(issueBody))
                    sb.Append("\n").Append(FormatMarkdownBody(issueBody));
            }
        }
        return sb.ToString();
    }

    public static List<Announcement> ToAnnouncements()
    {
        var announcements = new List<Announcement>(Items.Count);
        for (var i = 0; i < Items.Count; i++)
        {
            var item = Items[i];
            var title = Pick(item.Title, item.TitleEn);
            announcements.Add(new Announcement
            {
                Number = int.MaxValue - i,
                Title = title,
                SubTitle = SeverityPrefix(item.Severity),
                ShortTitle = $"<{Main.ModColor}>{EscapeTmpText(title)}</color>",
                Text = $"<size=0%>{Main.ForkId}_MOD</size>{BuildBody(item)}",
                Language = (uint)DataManager.Settings.Language.CurrentLanguage,
                Date = item.UpdatedAt,
                Id = "ModNews"
            });
        }

        return announcements;
    }

    public static void OpenFromIcon(MainMenuManager mainMenu)
    {
        if (mainMenu == null || Items.Count == 0) return;
        if (!MainMenuManagerPatch.OpenNativeNews()) return;
        MarkRead();
        ToolTip.HideC();
    }
}
