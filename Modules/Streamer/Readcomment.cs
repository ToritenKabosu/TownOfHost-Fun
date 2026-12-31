using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using HarmonyLib;
using UnityEngine;

namespace TownOfHost;
//めも
//正常に動作するか
class StreamerInfo
{
    public static string StreamURL = "";
    static string streamkey;
    public static float timer;
    public static Dictionary<int, HopeInfo> Hopeplayers = new();
    public static List<HopeInfo> JoindHopeplayers = new();
    private ChatData chatData = null;
    private readonly HttpClient client;
    static StreamerInfo streamerInfo;
    public static int number;
    // 前の取得が終わるまで次を投げないためのフラグ
    static int isFetching;
    static Task<List<HopeInfo>> pendingFetch;
    static DateTime lastErrorLogTime = DateTime.MinValue;

    public static void SetstreamKey()
    {
        var oldkey = streamkey;
        if (StreamURL is not "")
        {
            if (StreamURL.StartsWith("https://youtu.be"))
            {
                var nonq = StreamURL.RemoveDeltext("https://youtu.be/");
                if (nonq.Contains("?"))
                {
                    streamkey = nonq.Split("?")[0];
                }
                else streamkey = nonq;
            }
            else if (StreamURL.StartsWith("https://youtube.com/live/"))
            {

                var nonq = StreamURL.RemoveDeltext("https://youtube.com/live/").Split("?")[0];
                if (nonq.Contains("?"))
                {
                    streamkey = nonq.Split("?")[0];
                }
                else streamkey = nonq;
            }
            else
            {
                if (!StreamURL.Contains("=")) streamkey = "";
                else streamkey = StreamURL.Split("=")[1];
            }
            if (streamkey.Contains("&t"))
            {
                streamkey = streamkey.Split("&")[0];
            }

            if (oldkey != streamkey)
            {
                streamerInfo = new StreamerInfo();
            }
        }
    }
    public static void JoinGame()//ホスト入室時に参加済みリストを削除
    {
        if (AmongUsClient.Instance?.AmHost is false or null) return;
        timer = 0;
    }
    public static void DisconnectInternal()
    {
        JoindHopeplayers.Clear();
    }
    public static bool JoinPlayer(InnerNet.ClientData player)//参加可能かのチェック
    {
        if (AmongUsClient.Instance?.AmHost is false or null) return true;
        if (StreamURL == "" || streamkey == "") return true;

        foreach (var info in Hopeplayers.Values)
        {
            if (player.PlayerName == info.PlayerName) return true;
        }
        foreach (var joindinfo in JoindHopeplayers)//ロビーに帰ってきた人も入室させる
        {
            if (joindinfo.PlayerName == player.PlayerName) return true;
        }
        return false;
    }
    public static void LeftPlayer(NetworkedPlayerInfo info)//参加済みでロビーから退出した人を参加済みリストから外す処理
    {
        if (AmongUsClient.Instance?.AmHost is false or null) return;
        var dis = JoindHopeplayers.Where(data => data.PlayerName == info.PlayerName).FirstOrDefault();

        if (dis == null) return;
        JoindHopeplayers.Remove(dis);
    }
    public static void ChangeList(List<string> playernames)//ゲーム開始時に、参加済みリストに追加する
    {
        if (AmongUsClient.Instance?.AmHost is false or null) return;
        var dellist = new List<int>();
        JoindHopeplayers.Clear();
        for (var i = 0; Hopeplayers.Count > i; i++)
        {
            var hope = Hopeplayers.OrderBy(x => x.Key).ToList()[i];
            if (playernames.Contains(hope.Value.PlayerName))
            {
                dellist.Add(hope.Key);
                JoindHopeplayers.Add(hope.Value);
            }
        }
        dellist.Do(x => Hopeplayers.Remove(x));
    }
    public static void FixUpdate()//参加希望の収集
    {
        if (AmongUsClient.Instance?.AmHost is false or null) return;
        if (StreamURL == "" || streamkey == "" || streamerInfo == null) return;

        // 別スレッドで取得・パースしたコメントをメインスレッド側で安全に反映する
        var completed = pendingFetch;
        if (completed != null && completed.IsCompleted)
        {
            pendingFetch = null;
            if (!completed.IsFaulted && !completed.IsCanceled && completed.Result != null)
            {
                ApplyFetchedComments(completed.Result);
            }
        }

        timer += Time.fixedDeltaTime;

        if (timer > 3)//3秒に1度の処理にする
        {
            // 前の取得がまだ終わっていないなら今回は見送る
            if (pendingFetch == null && System.Threading.Interlocked.CompareExchange(ref isFetching, 1, 0) == 0)
            {
                pendingFetch = Task.Run(() => streamerInfo.FetchRawCommentsAsync());
            }
            timer = 0;
        }
    }

    private async Task<List<HopeInfo>> FetchRawCommentsAsync()
    {
        try
        {
            if (chatData == null) await FirstFetch();

            HttpResponseMessage chat = await FetchChat();
            if (chat == null) return null;
            // .Result で同期的に待つと呼び出し元スレッドを塞ぐため、await で非同期に読み取る
            string response = await chat.Content.ReadAsStringAsync();

            List<HopeInfo> comments = Parse(response);

            chatData.UpdateContinuation(response);
            return comments;
        }
        catch (Exception e)
        {
            // 失敗ログは60秒に1回だけにする
            var now = DateTime.UtcNow;
            if ((now - lastErrorLogTime).TotalSeconds >= 60)
            {
                lastErrorLogTime = now;
                Logger.Warn($"配信コメントの取得に失敗: {e.GetType().Name}", "Hope");
            }
            return null;
        }
        finally
        {
            System.Threading.Interlocked.Exchange(ref isFetching, 0);
        }
    }

    private static void ApplyFetchedComments(List<HopeInfo> comments)
    {
        foreach (var comment in comments)
        {
            Logger.Info($"{comment.AccountName}/{comment.Comment}", "Hope");
            // 追加済み
            if (Hopeplayers.ContainsValue(comment) || JoindHopeplayers.Contains(comment)) continue;

            //更新のチェック
            foreach (var kv in Hopeplayers.ToArray())
            {
                if (kv.Value.IsUpdate(comment))
                {
                    Hopeplayers[kv.Key] = comment;
                }
            }

            // 新規参加希望
            Hopeplayers.Add(number, comment);
            comment.SetId(number++);
        }
    }
    private List<HopeInfo> Parse(string response)
    {
        List<HopeInfo> comments = new();

        var node = JsonNode.Parse(response);
        var a = node?["continuationContents"]?["liveChatContinuation"]?["actions"];
        // ↓ 取得してないコメントがある場合、ここれreturnされる。
        if (a == null) return comments;

        foreach (var item in a.AsArray())
        {
            JsonNode chats = item["addChatItemAction"]?["item"]?["liveChatTextMessageRenderer"];

            string message = "";
            string commentId = chats?["id"]?.ToString() ?? "";
            string userName = chats?["authorName"]?["simpleText"]?.ToString() ?? "";
            string userId = chats?["authorExternalChannelId"]?.ToString() ?? "";

            if (chats == null) continue;
            foreach (var chat in chats["message"]?["runs"]?.AsArray())
            {
                if (chat?["text"] == null) continue;
                message += chat["text"].ToString();
            }

            var hope = HopeInfo.TryCrateHopeInfo(message, userId, userName);
            if (hope is not null)
            {
                comments.Add(hope);
            }
        }

        return comments;
    }
    private async Task<HttpResponseMessage> FetchChat()
    {
        if (Main.IsAndroid()) return null;
        var param = new Dictionary<string, string>()
        {
            ["key"] = chatData.key
        };

        var response = await client.PostAsync(
            "https://www.youtube.com/youtubei/v1/live_chat/get_live_chat?" + "key=" + param["key"],
            new StringContent(chatData.Build()));

        // OKじゃない場合はnullを返す
        if (response.StatusCode != System.Net.HttpStatusCode.OK) return null;
        return response;
    }
    private async Task FirstFetch()
    {
        client.DefaultRequestHeaders.Add(
    "User-Agent",
    "Mozilla/5.0 (Windows NT 6.3; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/86.0.4240.111 Safari/537.36");

        var param = new Dictionary<string, string>()
        {
            ["v"] = streamkey
        };
        var content = await new FormUrlEncodedContent(param).ReadAsStringAsync();
        var result = await client.GetAsync("https://www.youtube.com/live_chat?" + content);
        var resultContent = await result.Content.ReadAsStringAsync();

        Match matchedKey = RegexHelper.GetRegex("\"INNERTUBE_API_KEY\":\"(.+?)\"").Match(resultContent);
        Match matchedContinuation = RegexHelper.GetRegex("\"continuation\":\"(.+?)\"").Match(resultContent);
        Match matchedVisitor = RegexHelper.GetRegex("\"visitorData\":\"(.+?)\"").Match(resultContent);
        Match matchedClient = RegexHelper.GetRegex("\"clientVersion\":\"(.+?)\"").Match(resultContent);

        chatData = new ChatData(
            matchedKey.Groups[1].Value,
            matchedContinuation.Groups[1].Value,
            matchedVisitor.Groups[1].Value,
            matchedClient.Groups[1].Value);
    }
    public StreamerInfo()
    {
        // タイムアウトを付けないと不通時に要求が残り続ける
        client = new HttpClient() { Timeout = TimeSpan.FromSeconds(5) };
    }
}