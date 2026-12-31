using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using BepInEx.Unity.IL2CPP.Utils.Collections;
using HarmonyLib;
using InnerNet;
using Newtonsoft.Json.Linq;
using TownOfHost.Modules.Extensions;
using UnityEngine;
using UnityEngine.Networking;

namespace TownOfHost.Modules;

public static class Blacklist
{
    public static class BlacklistHash
    {
        public static string ToHash(string str)
        {
            byte[] beforeByteArray = Encoding.UTF8.GetBytes(str);
            SHA256 sha256 = SHA256.Create();

            byte[] afterByteArray2 = sha256.ComputeHash(beforeByteArray);
            sha256.Clear();

            // バイト配列を16進数文字列に変換
            StringBuilder sb = new();
            foreach (byte b in afterByteArray2)
            {
                sb.Append(b.ToString("x2"));
            }
            return sb.ToString();
        }
    }
    public class BlackPlayer
    {
        public static List<BlackPlayer> Players = new();
        public string Code;
        public string AddedMod = "None";
        public string ReasonCode = "NoneCode";
        public string ReasonTitle = "";
        public string ReasonDescription = "None";
        public DateTime? EndBanTime = null;
        public bool IsPUID;
        public BlackPlayer(string Code, string AddedMod, string ReasonCode,
            string ReasonTitle, string ReasonDescription, bool IsPUID, DateTime? EndBanTime = null)
        {
            this.Code = Code;
            this.AddedMod = AddedMod;
            this.ReasonCode = ReasonCode;
            this.ReasonTitle = ReasonTitle;
            this.ReasonDescription = ReasonDescription;
            this.EndBanTime = EndBanTime;
            this.IsPUID = IsPUID;
            Players.Add(this);
        }
    }
    public const string BlacklistServerURL = "https://blacklist.supernewroles.com/api/get_list?hash=true";
    public static bool downloaded = false;
    static int downloadtime;
    /// <summary>
    /// 起動時などで予め取得しておく
    /// </summary>
    public static IEnumerator FetchBlacklist()
    {
        BlackPlayer.Players.Clear();

        downloaded = true;
        var request = UnityWebRequest.Get(BlacklistServerURL);
        yield return request.SendWebRequest();
        //new BlackPlayer("pippatient#9142", "TownOfHost-Fun", "0010", "公開からの誘導はおやめください", "公開部屋から誘導してMODをプレイしていたため", false, null);
        if (request.isNetworkError || request.isHttpError)
        {
            downloaded = false;
            Logger.Info("Blacklist Error Fetch:" + request.responseCode.ToString(), "BlackList");
            yield break;
        }
        var json = JObject.Parse(request.downloadHandler.text);
        for (var user = json["blockedPlayers"].First; user != null; user = user.Next)
        {
            string endbantime = user["EndBanTime"]?.ToString();
            BlackPlayer player = new(
                user["FriendCode"]?.ToString(), user["AddedMod"]?.ToString(), user["Reason"]?["Code"]?.ToString(),
                user["Reason"]?["Title"]?.ToString(), user["Reason"]?["Description"]?.ToString(), false, endbantime == "never" ? null : (DateTime.TryParse(endbantime, out DateTime resulttime) ? (resulttime - new TimeSpan(9, 0, 0)) : null));
        }
        for (var user = json["blockedPlayersPUID"].First; user != null; user = user.Next)
        {
            string endbantime = user["EndBanTime"]?.ToString();
            BlackPlayer player = new(
                user["PUID"]?.ToString(), user["AddedMod"]?.ToString(), user["Reason"]?["Code"]?.ToString(),
                user["Reason"]?["Title"]?.ToString(), user["Reason"]?["Description"]?.ToString(), true, endbantime == "never" ? null : (DateTime.TryParse(endbantime, out DateTime resulttime) ? (resulttime - new TimeSpan(9, 0, 0)) : null));
        }
        var now = DateTime.Now;
        downloadtime = now.Hour * 100 + now.Minute;
    }
    public static void CheckTimeout()
    {
        var time = (DateTime.Now.Hour * 100 + DateTime.Now.Minute) - downloadtime;
        if (30 <= time || time < -1)
        {
            Logger.Info("Load", "Blist");
            var now = DateTime.Now;
            downloadtime = now.Hour * 100 + now.Minute;
        }
    }
    public static IEnumerator Check(ClientData clientData = null, int ClientId = -1)
    {
        if (clientData == null)
        {
            if (ClientId < 0) yield break;
            int waitFrames = 0;
            const int maxWaitFrames = 600;
            while (clientData == null && waitFrames < maxWaitFrames)
            {
                yield return null;
                if (AmongUsClient.Instance == null || AmongUsClient.Instance.allClients == null) yield break;
                var allClients = AmongUsClient.Instance.allClients;
                for (int i = 0; i < allClients.Count; i++)
                {
                    var client = allClients[i];
                    if (client != null && client.Id == ClientId)
                    {
                        clientData = client;
                        break;
                    }
                }
                waitFrames++;
            }
            if (clientData == null) yield break;
        }
        if (!downloaded)
        {
            Logger.Error("データがダウンロードされていませんっ!!", "BCheck");
            if (PlayerControl.LocalPlayer.GetClientId() == clientData.Id)
            {
                AmongUsClient.Instance.ExitGame(DisconnectReasons.Custom);
                if (Main.UsingJapanese)
                    AmongUsClient.Instance.LastCustomDisconnect = "<size=0%>MOD</size><size=0%>NoFriend</size>" + "<size=180%>データがダウンロードされていません</size>\n\nネットワーク環境を見直してください。\n再起動をしてデータをダウンロードしてください。";
                else
                    AmongUsClient.Instance.LastCustomDisconnect = "<size=0%>MOD</size><size=0%>NoFriend</size>" + "<size=180%>No data has been downloaded.</size>\n\nPlease review your network environment. \nRestart the system and download the data.";
            }
        }
        if ((clientData.FriendCode == "" || !clientData.FriendCode.Contains('#')) && AmongUsClient.Instance.NetworkMode == NetworkModes.OnlineGame)
        {
            if (PlayerControl.LocalPlayer.GetClientId() == clientData.Id)
            {
                AmongUsClient.Instance.ExitGame(DisconnectReasons.Custom);
                if (Main.UsingJapanese)
                    AmongUsClient.Instance.LastCustomDisconnect = "<size=0%>MOD</size><size=0%>NoFriend</size>" + "<size=225%>フレンドコードがありません</size>\n\nおうちのひとにみせてください。\n\n【保護者の方へ】\nフレンドコードが設定されていないため、\nこのMODをプレイできません。\nフレンド機能を有効にしてください。\nフレンド機能を有効にする：<link=\"https://parents.innersloth.com/ja/login\">https://parents.innersloth.com/ja/login</link>";
                else
                    AmongUsClient.Instance.LastCustomDisconnect = "<size=0%>MOD</size><size=0%>NoFriend</size>" + "<size=225%>No friend code</size>\n\nPlease show it to your family.\n\n【For Parents】\nYou cannot play this mod because you do not have a friend code set up.。\nPlease enable the friend function.\nEnable the friend function:<link=\"https://parents.innersloth.com/ja/login\">https://parents.innersloth.com/ja/login</link>";
            }
        }
        foreach (var player in BlackPlayer.Players)
        {
            if (player.EndBanTime.HasValue && player.EndBanTime.Value < DateTime.UtcNow) continue;
            string rawCode = player.IsPUID ? clientData.ProductUserId : clientData.FriendCode;
            if (string.IsNullOrEmpty(rawCode)) continue;
            string PlayerCode = BlacklistHash.ToHash(rawCode);
            if (!string.Equals(player.Code, PlayerCode, StringComparison.OrdinalIgnoreCase)) continue;
            if (PlayerControl.LocalPlayer.GetClientId() == clientData.Id)
            {
                AmongUsClient.Instance.ExitGame(DisconnectReasons.Custom);
                AmongUsClient.Instance.LastCustomDisconnect = Main.UsingJapanese ? "<size=0%>MOD</size>" + "<b>【" + player.ReasonTitle + "】</b>" + "\n現在、MODからこのアカウントのゲームプレイに制限をかけています。\nBANコード：" + player.ReasonCode.ToString() + "\n理由：" + Regex.Replace(player.ReasonDescription, "([。、])(?=.)", "$1\n") + "\n期間：" + (!player.EndBanTime.HasValue ? "永久" : (player.EndBanTime.Value.ToLocalTime().ToString("yyyy/MM/dd HH:mm:ss") + "まで"))
                : "<size=0%>MOD</size>" + player.ReasonTitle + "\n\nThis account's gameplay is restricted by a MOD.\nBAN code:" + player.ReasonCode.ToString() + "\nReason：" + player.ReasonDescription + "\nPeriod：" + (!player.EndBanTime.HasValue ? "Permanent" : player.EndBanTime.Value.ToLocalTime().ToString("yyyy/MM/dd HH:mm:ss"));
                break;
            }
            else
            {
                AmongUsClient.Instance.KickPlayer(clientData.Id, ban: true);
                //K独自。ログに残す。
                Logger.seeingame(string.Format(Translator.GetString("Message.BlackList"), clientData.PlayerName, player.ReasonCode.ToString()));
            }
        }
    }
}
[HarmonyPatch(typeof(DisconnectPopup), nameof(DisconnectPopup.Close))]
internal class DisconnectPopupClosePatch
{
    public static void Prefix(DisconnectPopup __instance)
    {
        try
        {
            Transform obj;
            if ((obj = __instance.transform.FindChild("CloseButton")) != null)
            {
                obj.localPosition = new(-2.75f, 0.5f, 0);
                __instance.GetComponent<SpriteRenderer>().size = new(5, 1.5f);
                __instance._textArea.fontSizeMin = 1.9f;
                __instance._textArea.enableWordWrapping = true;
            }
        }
        catch (Exception e)
        {
            Logger.Info(e.ToString(), "BlackList");

        }
    }
}
[HarmonyPatch(typeof(AmongUsClient), nameof(AmongUsClient.OnGameJoined))]
internal class OnGameJoinedPatch
{
    public static void Postfix(AmongUsClient __instance)
    {
        __instance.StartCoroutine(Blacklist.Check(ClientId: __instance.ClientId).SafeWrap().WrapToIl2Cpp());
        _ = new LateTask(() =>
        {
            if (!__instance) return;
            foreach (var pc in PlayerCatch.AllPlayerControls)
            {
                if (pc == null) continue;
                var client = pc.GetClient();
                if (client != null) __instance.StartCoroutine(Blacklist.Check(client, client.Id).SafeWrap().WrapToIl2Cpp());
            }
            __instance.StartCoroutine(Blacklist.Check(ClientId: __instance.ClientId).SafeWrap().WrapToIl2Cpp());
        }, 1f, "", true);
    }
}
[HarmonyPatch(typeof(AmongUsClient), nameof(AmongUsClient.OnPlayerJoined))]
internal class OnPlayerJoinedPatch
{
    public static void Postfix(AmongUsClient __instance, [HarmonyArgument(0)] ClientData data)
    {
        if (__instance != null && __instance.AmHost)
        {
            __instance.StartCoroutine(Blacklist.Check(data).SafeWrap().WrapToIl2Cpp());

            foreach (var pc in PlayerCatch.AllPlayerControls)
            {
                if (pc == null) continue;
                var client = pc.GetClient();
                if (client != null) __instance.StartCoroutine(Blacklist.Check(client, client.Id).SafeWrap().WrapToIl2Cpp());
            }
        }
    }
}

/*
[HarmonyPatch(typeof(AmongUsClient), nameof(AmongUsClient.OnGameEnd))]
public static class BlacklistEndGameLoad
{
    public static void Postfix(AmongUsClient __instance)
    {
        Blacklist.CheckTimeout();
        __instance.StartCoroutine(Blacklist.FetchBlacklist().SafeWrap().WrapToIl2Cpp());
    }
}*/