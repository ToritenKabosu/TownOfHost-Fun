using System;
using System.Collections;
using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace TownOfHost;

public static class RequestSender
{
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum RequestStatus
    {
        InLobby,
        InGame,
        None
    }
    public struct RequestData
    {
        public string roomCode { get; set; }
        public string hostName { get; set; }
        public RequestStatus status { get; set; }
        public int playerCount { get; set; }
        public int maxPlayers { get; set; }
        public int role_impcount { get; set; }
        public int role_madcount { get; set; }
        public int role_crewcount { get; set; }
        public int role_neucount { get; set; }
        public int role_addoncount { get; set; }
    }
    public struct RegisterData
    {
        public string friendCode { get; set; }
        public string token { get; set; }
    }
    public enum RequestTypes
    {
        update,
        delete,
        register
    }
    private static HttpClient client = new();
    public static string roomCode = "";
    public static bool Hosting => roomCode != "";
    public static bool AllowPromotion = false;
    public static string nonce { get; set; }
    public static float updateCountdown;

    public static bool ExsitsAPIKey() => File.Exists(RegisterWindow.PATH) && File.ReadAllText(RegisterWindow.PATH).Length > 0;
    public static string GetAPIKey()
    {
        if (ExsitsAPIKey())
        {
            using var fs = File.OpenRead(RegisterWindow.PATH);
            using var br = new BinaryReader(fs);
            // header
            var header = br.ReadInt32();
            if (header != RegisterWindow.HEADER) return string.Empty;
            // format
            var format = br.ReadInt32();
            if (format != RegisterWindow.FORMAT) return string.Empty;
            // key
            int keyLength = br.ReadInt32();
            if (keyLength <= 0 || keyLength > 8192) return string.Empty;
            string apiKey = Encoding.Unicode.GetString(br.ReadBytes(keyLength));

            return apiKey;
        }
        return string.Empty;
    }

    // sync引数は互換性のため残すが、メインスレッドを止める同期送信は廃止し常にコルーチンで送る
    public static IEnumerator SendUpdateRequest(RequestData data, bool sync = false)
    {
        IEnumerator result = null;
        try
        {
            result = SendRequest(data, RequestTypes.update);
        }
        catch (Exception ex)
        {
            Logger.Exception(ex, "RequestSender_Update");
        }
        updateCountdown = 300f;
        return result;
    }
    public static IEnumerator SendDeleteRequest(RequestData data, bool sync = false)
    {
        IEnumerator result = null;
        try
        {
            result = SendRequest(data, RequestTypes.delete);
        }
        catch (Exception ex)
        {
            Logger.Exception(ex, "RequestSender_Delete");
        }
        return result;
    }
    public static IEnumerator SendRegisterRequest(RegisterData data, Action<bool, string> callBack)
    {
        IEnumerator result = null;
        try
        {
            result = SendRequest(data, RequestTypes.register, callBack);
        }
        catch (Exception ex)
        {
            Logger.Exception(ex, "RequestSender_Register");
        }
        return result;
    }

    private static IEnumerator SendRequest(RequestData data, RequestTypes requestUrl)
    {
        if (requestUrl is not RequestTypes.delete && !AllowPromotion) yield break;
        switch (requestUrl)
        {
            case RequestTypes.update:
                roomCode = data.roomCode;
                break;
            case RequestTypes.delete:
                roomCode = "";
                break;
        }
        if (GameStates.IsOnlineGame && AmongUsClient.Instance.AmHost)
        {
            string apiKey = GetAPIKey();
            if (apiKey == string.Empty) yield break;
            string json = JsonSerializer.Serialize(data);
            var content = new StringContent(
                json,
                Encoding.UTF8,
                "application/json"
                );
            var request = new HttpRequestMessage(
                HttpMethod.Post,
                $"https://tohf-autopromo-bot.duckdns.org/room/{requestUrl}"
                )
            {
                Content = content
            };
            string timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString();
            nonce = Guid.NewGuid().ToString("N");
            request.Headers.Add("X-Timestamp", timestamp);
            request.Headers.Add("X-APIKey", apiKey);
            request.Headers.Add("x-Nonce", nonce);
            request.Headers.Add("User-Agent", $"ToFu/{Main.PluginVersion}");
            var sendtask = client.SendAsync(request);
            while (!sendtask.IsCompleted) yield return null;
            if (sendtask.IsFaulted)
            {
                Logger.Error($"送信に失敗しました: {sendtask.Exception?.GetBaseException()}", "RequestSender");
                yield break;
            }
            var readTask = sendtask.Result.Content.ReadAsStringAsync();
            while (!readTask.IsCompleted) yield return null;
            string result = readTask.IsCompletedSuccessfully ? readTask.Result : string.Empty;
            Logger.Info(result.ToString(), "RequestSender");
        }

        yield return null;
    }
    private static IEnumerator SendRequest(RegisterData data, RequestTypes requestUrl, Action<bool, string> callBack)
    {
        if (requestUrl is not RequestTypes.register) yield break;

        string json = JsonSerializer.Serialize(data);
        var content = new StringContent(
            json,
            Encoding.UTF8,
            "application/json"
            );
        var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"https://tohf-autopromo-bot.duckdns.org/room/{requestUrl}"
            )
        {
            Content = content
        };
        var sendtask = client.SendAsync(request);
        while (!sendtask.IsCompleted) yield return null;
        if (sendtask.IsFaulted)
        {
            callBack?.Invoke(false, sendtask.Exception?.GetBaseException().ToString());
            yield break;
        }
        var readTask = sendtask.Result.Content.ReadAsStringAsync();
        while (!readTask.IsCompleted) yield return null;
        string result = readTask.IsCompletedSuccessfully ? readTask.Result : string.Empty;
        if (sendtask.Result.IsSuccessStatusCode)
        {
            try
            {
                using var doc = JsonDocument.Parse(result);
                string apiKey = doc.RootElement.GetProperty("apiKey").GetString();
                callBack?.Invoke(true, apiKey);
            }
            catch (Exception ex)
            {
                Logger.Exception(ex, "RequestSender_Register_Parse");
                callBack?.Invoke(false, result);
            }
        }
        else
        {
            callBack?.Invoke(false, result);
        }

        yield return null;
    }

    private static string HmacSha256(string secret, string data)
    {
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        byte[] hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(data));
        return Convert.ToHexString(hash).ToLower();
    }
}