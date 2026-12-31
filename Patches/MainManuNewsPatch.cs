//TOH_Yを参考にさせて貰いました ありがとうございます
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using AmongUs.Data.Player;
using Assets.InnerNet;
using BepInEx.Unity.IL2CPP.Utils.Collections;
using HarmonyLib;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Newtonsoft.Json.Linq;
using TownOfHost;
using TownOfHost.Modules;
using TownOfHost.Modules.Extensions;

[HarmonyPatch]
public class ModNewsHistory
{
    public static List<ModNews> AllModNews = new();
    public static List<ModNews> JsonAndAllModNews = new();
    private static PlayerAnnouncementData CurrentAnnouncementData;
    private static Il2CppReferenceArray<Announcement> OriginalAnnouncements;

    public static void RefreshAnnouncements()
    {
        if (CurrentAnnouncementData != null && OriginalAnnouncements != null)
            CurrentAnnouncementData.SetAnnouncements(OriginalAnnouncements);
    }

    public static void Init()
    {
        {
            #region Tohf
            {
                var n1002b = new ModNews
                {
                    Number = 1000003,
                    Title = "カウント表示とKillHostのバグ対応等",
                    SubTitle = $"<{Main.ModColor}>TownOfHost-Fun v.1.0.0.2.β</color>",
                    ShortTitle = $"<{Main.ModColor}><b>★</b>TOH-F v.1.0.0.2.β</color>",
                    Text =
$@"<b>このModはβ版です</b>

【バグ修正/対応】
・「毎会議後、ホストをキルして蘇生する(暗転対策)」設定
　がオンの場合、
　マップ外に飛ばされたまま戻れないバグの対応
・リセッターを入れてゲームを開始した場合、ボタンが押せなくなるバグの対応
・リザルトが表示されないバグの修正
・/wコマンドが使えないバグの修正

【仕様変更】
・すべてのF役職に、残りスキル回数などの情報表示を追加
・クラゲ、マニピュレーター系役職のログを変更

【使用できない役職】
<b>Ⓒリセッター</b>
バグの対応は行いましたが、完全に直っているかは確認できていません。  
使用しないことを推奨します。
",
                    Date = "2025-7-30T10:00:00Z"
                };
                AllModNews.Add(n1002b);
                var n1003b = new ModNews
                {
                    Number = 1000004,
                    Title = "重大なバグの対応と色々",
                    SubTitle = $"<{Main.ModColor}>TownOfHost-Fun v.1.0.0.3.β</color>",
                    ShortTitle = $"<{Main.ModColor}><b>★</b>TOH-F v.1.0.0.3.β</color>",
                    Text =
@"<b>このModはβ版です</b>
【バグ修正/対応】
- <b>部屋が立てられないバグの対応</b>
- ピーラーがバグってたかもしれないバグの対応
- クラゲの捕食バグの対応

【仕様変更】
- ビッグバンの「インポスターを爆発に巻き込む」がオンの場合、大狼をクルーと判定するかどうかの設定を追加

【使用できない役職】
<b>Ⓒリセッター</b>
使用は推奨しません。
詳しくはTownOfHost-Fun v.1.0.0.2.βのニュースを参照してください。
",
                    Date = "2025-8-4T08:00:00Z"
                };
                AllModNews.Add(n1003b);
                var n1004b = new ModNews
                {
                    Number = 1000005,
                    Title = "KillHostのバグ対応..?と/n rの表示修正等",
                    SubTitle = $"<{Main.ModColor}>TownOfHost-Fun v.1.0.0.4.β</color>",
                    ShortTitle = $"<{Main.ModColor}><b>★</b>TOH-F v.1.0.0.4.β</color>",
                    Text =
@"<b>このModはβ版です</b>
【バグ修正/対応】
- /n rで青い色の役職が表示されなかったりTOHF-Neutralの位置が違ったりした問題を修正
- KillHostで動けなくなるバグの対応...?

【仕様変更】
- マニピュレーター系役職に、「票操作後の次の会議、票の操作を通知」設定を追加

【使用できない役職】
<b>Ⓒリセッター</b>
使用は推奨しません。
詳しくはTownOfHost-Fun v.1.0.0.2.βのニュースを参照してください。
",
                    Date = "2025-8-4T14:45:00Z"
                };
                AllModNews.Add(n1004b);
                var n1004_1b = new ModNews
                {
                    Number = 1000006,
                    Title = "悪女の追加と冷酷な狼修正等",
                    SubTitle = $"<{Main.ModColor}>TownOfHost-Fun v.1.0.0.4-1.β</color>",
                    ShortTitle = $"<{Main.ModColor}><b>★</b>TOH-F v.1.0.0.4-1.β</color>",
                    Text =
@$"<b>このModはβ版です</b>
【バグ修正/対応】
- 冷酷な狼が、初手ターン通常クルーだった問題を修正
- クラゲが、補色中にベントに入れてしまう問題の修正

【追加役職】
<b>Ⓝ悪女</b>
<size=70%>{UtilsOption.GetFrom(TownOfHost.Roles.Core.From.TOR_GM)}</size>
本命とキープを割り当てられるラバーズ系役。
(キルでキープ、ワンクリックで本命)
本命とはラバーズ同様だが、キープとは無関係。
本命と最後まで生き残れば勝利。
【使用できない役職】
<b>Ⓒリセッター</b>
使用は推奨しません。
詳しくはTownOfHost-Fun v.1.0.0.2.βのニュースを参照してください。
",
                    Date = "2025-8-6T15:00:00Z"
                };
                AllModNews.Add(n1004_1b);
                var n1010b = new ModNews
                {
                    Number = 1000007,
                    Title = $"{UtilsF.TOHK}の最新バージョンに対応",
                    SubTitle = $"<{Main.ModColor}>TownOfHost-Fun v.1.0.1.0.β</color>",
                    ShortTitle = $"<{Main.ModColor}><b>★</b>TOH-F v.1.0.1.0.β</color>",
                    Text =
@"<b>このModはβ版です</b>
TownOfHost-Funの最新版に対応しました。

【封印された役職】
- 白雪姫と小人
エラー吐くので一旦封印。

【使用できない役職】
<b>Ⓒリセッター</b>
使用は推奨しません。
詳しくはTownOfHost-Fun v.1.0.0.2.βのニュースを参照してください。
<size=35%>他にも色々したよ</size>
<size=30%>無駄な英訳を追加したり...()</size>
",
                    Date = "2025-8-11T19:00:00Z"
                };
                AllModNews.Add(n1010b);
                var n1018b = new ModNews
                {
                    Number = 1000008,
                    Title = "KillHost封印とバグ修正/対応",
                    SubTitle = $"<{Main.ModColor}>TownOfHost-Fun v.1.0.1.8.β</color>",
                    ShortTitle = $"<{Main.ModColor}><b>★</b>TOH-F v.1.0.1.8.β</color>",
                    Text =
@"<b>このModはβ版です</b>
バグの修正/対応を行いました。
【バグ修正/対応】
☆KillHostを封印。
・「毎会議後、ホストをキルして蘇生する(暗転対策)」
　は使えません。
・これにより、次のバグが修正されます。
- ホストをキルできないバグ
- ホスト視点死亡者が生きているように見えるバグ
- 場外に飛ばされ、そのまま戻れないバグ
<size=15%><s>------------------------------------------------------------</s>------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------</size>
<size=50%>- (他にもいろいろ)</size>

【仕様変更】
- 属性の設定にフォーマットを追加

<size=30%>他にも色々やりましたが全然覚えてません(( </size>
",
                    Date = "2025-8-19T14:50:00Z"
                };
                AllModNews.Add(n1018b);
                var n1019b = new ModNews
                {
                    Number = 1000009,
                    Title = "部屋人数変更コマンドの追加",
                    SubTitle = $"<{Main.ModColor}>TownOfHost-Fun v.1.0.1.9.β</color>",
                    ShortTitle = $"<{Main.ModColor}><b>●</b>TOH-F v.1.0.1.9.β</color>",
                    Text =
@"<b>このModはβ版です</b>
新しいコマンドを追加しました
【部屋の最大人数変更コマンドの追加】
新しいチャットコマンドを追加しました。

/setplayerslimit <人数>
/setplayers <人数>
/sp <人数>
を入力することで、部屋の最大人数を変更できます。
例: /sp 15

※ホスト視点ではすぐにロビー画面に最大人数の変更が反映されますが、バニラ参加者は反映が遅れます。
<size=70%>また、チャットにてロビーの最大人数が変更されたことが通知されます。</size>
このコマンドはボクが作ったんだ。
",
                    Date = "2025-8-20T08:50:00Z"
                };
                AllModNews.Add(n1019b);
                var n10116b = new ModNews
                {
                    Number = 1000010,
                    Title = "役職追加と冷酷な狼/ピーラーの修正..?",
                    SubTitle = $"<{Main.ModColor}>TownOfHost-Fun v.1.0.1.16.β</color>",
                    ShortTitle = $"<{Main.ModColor}><b>★</b>TOH-F v.1.0.1.16.β</color>",
                    Text =
@"<b>このModはβ版です</b>
【バグ修正/対応】
- 冷酷な狼/ピーラーがクルー枠アサインだった問題、
　冷酷な狼/ピーラーが/n rでクルーの欄に表示される問題、
　冷酷な狼/ピーラーが設定画面でインポスター共通設定を飛び越えていた問題
　を修正...?
- リセッターがリセットできなかったバグの修正

【追加役職】
<b>Ⓒレスポンダー</b>
ベントに入って一定時間内にキルが起きると、即座にその死体を通報する。
<b>Ⓒボートチャージャー</b>
自投票で票をチャージ、通常投票でチャージしていた票数を一気に投じることが出来る。
",
                    Date = "2025-8-24T07:30:00Z"
                };
                AllModNews.Add(n10116b);
                var n10122b = new ModNews
                {
                    Number = 1000011,
                    Title = "役職追加とスカベンジャー/悪女バグ修正?",
                    SubTitle = $"<{Main.ModColor}>TownOfHost-Fun v.1.0.1.22.β</color>",
                    ShortTitle = $"<{Main.ModColor}><b>★</b>TOH-F v.1.0.1.22.β</color>",
                    Text =
@$"<b>このModはβ版です</b>
【バグ修正/対応】
- スカベンジャーの修正
- 悪女の孤独死までのカウントが
  どんどん増えていくバグの修正
                                                など

【追加役職】
<b>Ⓒカウントシェリフ</b>
自身の判定を設定により変更できるシェリフ。
<b>Ⓐタイムキーピング</b>
会議開始時、今ターンの経過時間を確認できる属性。

【仕様変更】
- 設定画面の検索機能を、部分検索から
  一致検索 → 部分検索に変更
- パパラッチ撮影時、クライアントなら音が鳴るように変更
- クラゲの捕食/パパラッチの撮影 時、
  色付きのフラッシュを鳴らすように変更
- 全員に付与するペットを「ハムとパイン」に変更
- /renameコマンドがホストでないプレイヤーでも
  使用できるように変更(設定有)
- /warpコマンドがバニラサーバーで利用できないように変更
- From:{UtilsF.TOHK} 表記を追加
",
                    Date = "2025-8-28T14:00:00Z"
                };
                AllModNews.Add(n10122b);
                var n10129b = new ModNews
                {
                    Number = 1000012,
                    Title = "致命的なバグの修正",
                    SubTitle = $"<{Main.ModColor}>TownOfHost-Fun v.1.0.1.29.β</color>",
                    ShortTitle = $"<{Main.ModColor}><b>★</b>TOH-F v.1.0.1.29.β</color>",
                    Text =
@"<b>このModはβ版です</b>
重大なバグの修正..?を行いました。
【バグ修正?】
- タスク勝利出来ないバグ
- 死者が生き返るバグ
",
                    Date = "2025-9-5T12:00:00Z"
                };
                AllModNews.Add(n10129b);
                var n10146b = new ModNews
                {
                    Number = 1000013,
                    Title = "バグ修正と役職追加(n回目)",
                    SubTitle = $"<{Main.ModColor}>TownOfHost-Fun v.1.0.1.46.β</color>",
                    ShortTitle = $"<{Main.ModColor}><b>★</b>TOH-F v.1.0.1.46.β</color>",
                    Text =
@"<b>このModはβ版です</b>
【バグ修正/対応】
- ペットマスター系役職が能力を発動した際、
　梯子を使用しているプレイヤーが壁を貫通する問題を修正

【役職追加】
<b>Ⓒバグシェリフ</b>
キルされると死因が「誤爆」になったり、
通常誤爆時にキルターゲットにキルされるモーションになったりするシェリフ。
",
                    Date = "2025-9-7T07:00:00Z"
                };
                AllModNews.Add(n10146b);
                var n10163 = new ModNews
                {
                    Number = 1000014,
                    Title = $"{UtilsF.TOHK} v51.13.30.27に対応と新機能",
                    SubTitle = $"<{Main.ModColor}>TownOfHost-Fun v.1.0.1.63.β</color>",
                    ShortTitle = $"<{Main.ModColor}><b>★</b>TOH-F v.1.0.1.63.β</color>",
                    Text =
@$"<b>このModはβ版です</b>
{UtilsF.TOHK}の最新バージョンに対応しました。
【バグ修正】
- レスポンダーがアサインされると、
　ボタン/レポートできなくなるバグの修正
- エコーの設定で、「返り討ち」が2つある問題を修正

【新機能】
〇CustomPromation
オープンチャットなどでのルーム宣伝用のテンプレートを作成・コピーできる機能です。

<size=120%>テンプレートの定義方法</size>
基本的には、template機能と同じように設定することが出来ます。
Among Usと同フォルダにある、./TOHF-DATA/CustomPromation.txtを編集します。
タグ:内容のように記載してください。
改行には\nを使用します。
また、{{変数}}のように記載することでその変数の内容が自動的に挿入されます。

記載例:
p1:{{Code}}\n{{Map}}\n{{Host}}\n{{ForkId}}\n{{Server}}\n誰でも
p2:{{Code}}\n{{ForkId}}\n{{Server}}\n{{Map}}\n誰でも
p3:{{Code}}\nTOH-F\n誰でも

<size=120%>テンプレートの使用方法</size>
ゲーム内チャットにて、/gp [タグ]を入力し、送信します。
コマンドを送信すると、指定したタグに対応するテンプレートがクリップボードにコピーされます。

〇記号/タグのサポート
通常のAmong Usでは使用できない、★や♥などの記号が使用できるようになりました。
また、タグを使用することが出来ます。
(<size>や<color>など)

【役職追加】
<b>Ⓝシーカー</b>
「探求」でプレイヤーの陣営を知り、
「推測会議」でプレイヤーをゲスする役職。
",
                    Date = "2025-9-21T11:30:00Z"
                };
                AllModNews.Add(n10163);
                var n10176 = new ModNews
                {
                    Number = 1000014,
                    Title = $"新しいロード画面とかいろいろ",
                    SubTitle = $"<{Main.ModColor}>TownOfHost-Fun v.1.0.1.75.β</color>",
                    ShortTitle = $"<{Main.ModColor}><b>●</b>TOH-F v.1.0.1.75.β</color>",
                    Text =
@$"<b>このModはβ版です</b>
美味しい美味しいタバスコはいかが～？

【ロード画面の追加】
TownOfHost-Funが導入されたAmong usを起動した際にロード画面が表示されるようになりました。
また、部屋を作成する際にもロード画面が表示されるようになりました。
<size=70%>（こちらはランダムにメッセージが表示されます。）</size>

なんかニュースが全然ないなーと思ったので書いただけです。またね。
まだまだ虫はいるみたいなので、次のバージョンを待ってネ。
Tabasco
",
                    Date = "2025-10-13T20:20:00Z"
                };
                AllModNews.Add(n10176);
                var n10200 = new ModNews
                {
                    Number = 1000015,
                    Title = $"{UtilsF.TOHK}の最新アップデートに対応",
                    SubTitle = $"<{Main.ModColor}>TownOfHost-Fun v1.0.2.0.β",
                    ShortTitle = $"<{Main.ModColor}><b>★</b>TOH-F v.1.0.2.0.β</color>",
                    Text =
@$"<b>このModはβ版です</b>
{UtilsF.TOHK}の最新バージョンに対応しました。
{UtilsF.TOHK}2周年おめでとう!!

【変更点】
・Streamをescで閉じられるように




<size=30%>ｴﾌ ﾉ ﾊｲﾀ ﾃｷ ｾｯﾃｲ ｶﾞﾝﾊﾞｯﾃ ﾂｸｯﾀﾉﾆ...(死)</size>

",
                    Date = "2025-10-31T10:00:00Z"
                };
                AllModNews.Add(n10200);
                var n30246 = new ModNews
                {
                    Number = 1000016,
                    Title = $"{UtilsF.TOHK}の最新アップデートに対応",
                    SubTitle = $"<{Main.ModColor}>TownOfHost-Fun v3.0.2.46.β",
                    ShortTitle = $"<{Main.ModColor}><b>●</b>TOH-F v.3.0.2.46.β</color>",
                    Text =
@$"<b>このModはβ版です</b>
{UtilsF.TOHK}で追加された役職が使えるようになりました。

久しぶりに会いましたね。みなさんもう2025年も終わっちゃいますよ。
気づいたら前のニュースからバージョンがぐーんとあがっておりますね。びっくり。
え？ここはお前の独り言の場所じゃないって？

【バグ修正】
{UtilsF.TOHK}で追加された役職が正常に配役されない問題を修正しました。
また、ニュース（役職）が設定画面に表示されない問題を修正しました。

【仕様変更】
3.0.2.45よりフレイムキラーで燃焼中のプレイヤーがいる最中に会議が発生した場合強制的にキルが行われるようになりました。

とり天/かぼすって人は寒くて冬眠中。
ﾎﾞｸﾓ､ﾅﾝﾀﾞｶ､ﾈﾑｸﾅｯﾃｷﾀﾅｧ...zzz

Tabasco
",
                    Date = "2025-12-30T10:00:00Z"
                };
                AllModNews.Add(n30246);
                var n30300 = new ModNews
                {
                    Number = 1000017,
                    Title = $"カラータグが...({UtilsF.TOHK}の最新バージョンに対応)",
                    SubTitle = $"<{Main.ModColor}>TownOfHost-Fun v3.0.3.00.β",
                    ShortTitle = $"<{Main.ModColor}><b>★</b>TOH-F v.3.0.3.00.β</color>",
                    Text =
@$"<b>このModはβ版です</b>
おはようございます。
{UtilsF.TOHK}の最新バージョンに対応しました。

【注意】
現在、Among Us のアンチチートの影響により、バニラサーバーでは
サイズ変更・カラー変更などのカスタマイズが反映されない不具合が発生しています。
通常のプレイ自体は問題なく行えますが、
システムメッセージ上ではこれらの変更が適用されなくなるため、ご注意ください。
",
                    Date = "2026-1-14T16:30:00Z"
                };
                AllModNews.Add(n30300);
                var n30600 = new ModNews
                {
                    Number = 1000018,
                    Title = $"やっと新バージョンリリース!!",
                    SubTitle = $"<{Main.ModColor}>TownOfHost-Fun v3.0.6.0.β",
                    ShortTitle = $"<{Main.ModColor}><b>★</b>TOH-F v.3.0.6.0.β</color>",
                    Text =
@$"<b>このModはβ版です</b>
久しぶりのアップデートですね、前回から3ヵ月以上経っているらしい...

<b>【変更点】</b>
・<b>暗転問題への対応</b>。
　┗ タバスコさん、ありがとうございました！
・一部役職名の変更
　┣ 運転手 → ショーファー
　┗ ピーラー → ステップシフター
・新機能の追加
　┗ TOHF-AutoPromo-Botとの連携機能の追加。
　　 Discordへルームコードなどの情報を
　　 ボタン1つで掲載できるようになりました。
　　 詳細は下記をご覧ください。
・一部バグ修正
<sub>...など。その他、細かな改善や不具合修正も行いました。</sub>

<b>【TOHF-AutoPromo-Botとの連携機能について】</b>
TOHF-AutoPromo-BotというDiscord Botと連携し、ルームコードやその他情報を設定されたDiscordチャンネルへ自動で掲載する機能です。
<b>[ルームコード掲載方法]</b>
○ APIキーを作成しよう
この機能を利用するにはAPIキーが必要です。まず、以下の手順に従ってAPIキーを作成しましょう。
1.TOHF-AutoPromo-Botが導入されているDiscordサーバーで、「/generatetoken」コマンドを実行し、発行されたトークンをコピーしてください。このとき、クリップボードの先頭にコピーしたトークンが来ていることを確認してください。
2.TOH-Fを導入したAmong Usを開き、メインメニューの右下にあるリンクのアイコンが描かれた緑色のボタンをクリックしてください。
3.表示された画面で「ペースト」というボタンを押してください。
4.「APIキーを作成」ボタンを押し、エラーが表示されなければAPIキーの作成は完了です。
<sub>※この説明はAmong Us内のAPIキー作成画面からも確認できます。</sub>
○ ルームコード掲載をオンにしよう
ロビー内で、ルームコードの横にあるメガホンのボタンを押すと、ルームコード掲載のオン/オフを切り替えられます。
オンにすると、ルームコードが設定されたチャンネルへ自動で掲載されます。
",
                    Date = "2026-7-14T12:00:00Z"
                };
                AllModNews.Add(n30600);
                var n30700 = new ModNews
                {
                    Number = 1000019,
                    Title = $"主にパフォーマンス向上とバグ修正のアップデート",
                    SubTitle = $"<{Main.ModColor}>TownOfHost-Fun v3.0.7.0.β",
                    ShortTitle = $"<{Main.ModColor}><b>★</b>TOH-F v.3.0.7.0.β</color>",
                    Text =
@"<b>このModはβ版です</b>
パフォーマンスの向上と一部役職のバグ修正、新役職の追加など!

<b>【変更点】</b>
・パフォーマンス向上
　┣ ゲーム設定画面のフリーズを軽減
　┣ Modロード時のフリーズを軽減
　┗ ゲームスタート/キャンセル時のフリーズを軽減
・バグ修正
　┣ 全インポスター役職のバグを修正
　┣ 霊媒師の修正
　┣ ゲッサー、ヤンデレ、ジャッカルのバグを修正
　┣ ナイスロガーの役職説明が
　　 表示されていなかった問題の修正
　┗ 「有効なMAP設定/役職のみ表示する」
　　 がうまく動いていなかった問題の修正
・UI変更
　┗ Modアナウンスヘッダーのテキストを変更
・大狼除外設定を削除
・マッドミディアムの封印
<b>【新役職】</b>
<b>Ⓘ オズワルド</b>
プレイヤーを繋ぎ、そのプレイヤーを基点として
他プレイヤーをキルする役職。
",
                    Date = "2026-7-26T12:00:00Z"
                };
                AllModNews.Add(n30700);
                var n30800 = new ModNews
                {
                    Number = 1000020,
                    Title = $"メインメニューのUI変更と大規模なバグ修正のアップデート",
                    SubTitle = $"<{Main.ModColor}>TownOfHost-Fun v3.0.8.0.β",
                    ShortTitle = $"<{Main.ModColor}><b>★</b>TOH-F v.3.0.8.0.β</color>",
                    Text =
@"<b>このModはβ版です</b>
メインメニューのUI変更と大規模なバグ修正、それと少しだけ仕様変更も。

<b>【変更点】</b>
・バグ修正
　┣ 全マッドメイト/クルーメイト/ニュートラル役職のバグを修正
　┗ クラゲを入れていると会議が入らないバグの修正
・仕様変更
　┣ デスペアーにアサインオプションを追加
　┗ 盗撮魔が撮影したターンの会議で通知を入れるように変更
・UI変更
　┗ メインメニューをコンパクトにまとめた

メインメニューのロードがちょっと軽くなったね、ボタン数が減ったから?
",
                    Date = "2026-7-26T12:00:00Z"
                };
                AllModNews.Add(n30800);
                var n31000 = new ModNews
                {
                    Number = 1000021,
                    Title = $"ゲーム設定画面の改修と新役職/機能の追加",
                    SubTitle = $"<{Main.ModColor}>TownOfHost-Fun v3.1.0.0.β</color>",
                    ShortTitle = $"<{Main.ModColor}><b>★</b>TOH-F v.3.1.0.0.β</color>",
                    Text =
@"<b>このModはβ版です</b>
UIの変更/改修(Modロード画面の変更やゲーム設定画面の改修など)と、新機能の追加や役職関連の改善、それとバグ修正。

<b>【変更点】</b>
・TOH-Kの最新バージョンに対応
・Modロード画面の変更
　 ┣ Modのロード状況が見られるようになりました。
　 ┗ それと、少しAmong Usの起動が軽くなったかも。
・ゲーム設定画面の改善
　 ┣ AISearch機能(β)の追加(下に詳しく書いています)
　 ┣ 検索フィルタを解除できるように変更
　 ┣ 履歴の戻る/進む機能を追加
　 ┣ タブの下にタブの名称を表示するように変更
　 ┗ 役職説明が長い場合、途中で切るように変更
・ペットマスターの仕様変更
・その他役職のバグ修正
・メインメニューのロードを軽く
・メインメニューの背景のクルーで遊べるように
　 ┣ ドラッグして投げたり、回転させたり、
　 　 固定したりコピーしたり...
　 ┗ いろいろできるようにしてみました。
<b>【追加役職】</b>
・Ⓐ べトレイヤル
　 ┗ インポスターが仲間インポスターを
　 　 キルできるようになります。

<b>【AISearch機能(β)の追加】</b>
ゲーム設定画面で、役職関連のタブを
開いている場合にのみ使用できます。
〇〇な役職は?などと質問をすると、
当てはまる役職のみを表示してくれます。
※この機能はベータ版であり、
　AIは間違った役職を表示することがあります。
　ご了承ください。

そういえば、Among Usには新役職が来ましたね。
今後ミーティングシェリフ等は
ジャッジ置き換えに変更するかもしれないです。
そっちの方が分かりやすそうだし。

<size=50%>前回のアップデートから1か月以上経ったって..!?ごめんね。ちょっとリアルが忙しかった。</size>",
                    Date = "2026-09-06T12:00:00Z"
                };
                AllModNews.Add(n31000);
                var n31200 = new ModNews
                {
                    Number = 1000022,
                    Title = $"バグ修正と新役職追加、それと最新版のAmong Usに対応など。",
                    SubTitle = $"<{Main.ModColor}>TownOfHost-Fun v3.1.2.0.β</color>",
                    ShortTitle = $"<{Main.ModColor}><b>★</b>TOH-F v.3.1.2.0.β</color>",
                    Text =
@"<b>このModはβ版です</b>
Among Us/TOH-K最新版へ対応し、新役職の追加やバグ修正、パフォーマンス向上などを行いました。

<b>【変更点】</b>
・Among UsとTOH-Kの最新バージョンに対応
・実績が重複登録されていた/登録されていない実績を呼び出していたなどの問題を修正
・その他パフォーマンス向上など

<b>【追加役職】</b>
・ⒾⒸ イビル/ナイスブローカー
　 ┗ コマンドを入力することで、匿名で
　 　 全体へメッセージを送信できます。

今回変更内容少ないのにこんなに時間がかかってしまった...
次のアップデートはできるだけ早く出せるよう頑張りたいと思います。

ToritenKabosu
",
                    Date = "2026-10-17T21:00:00Z"
                };
                AllModNews.Add(n31200);
                var n31300 = new ModNews
                {
                    Number = 1000023,
                    Title  = "大規模なバグ修正や安定性の向上など",
                    SubTitle = $"<{Main.ModColor}>TownOfHost-Fun v3.1.3.0.β</color>",
                    ShortTitle = $"<{Main.ModColor}>★TOH-F v.3.1.3.0.β</color>",
                    Text =
@"このModはβ版です
TOH-Kの最新版に対応し、たくさんのバグの修正、それから安定性の向上などを行いました。

<b>【変更点】</b>
・TOH-Kの最新バージョンに対応
・設定ファイルが壊れたとき、
　バックアップを取るように変更
・TOH-Kのカスタムボタン/ロールマークを廃止し、
　一部をオリジナルに差し替え
・ゲッサーのゲスが必ず失敗してしまう問題の修正
・起動時に、アップデート確認などが
　動かなかったかもしれない問題の修正
・マッドアベンジャーのスキル会議で、
　会議の表示が壊れるかもしれなかった問題を修正
・古いバージョンの統計を引き継ぐと、
　統計が消えてしまうかもしれない問題を修正
・初回起動に失敗する問題の修正
・サウンド設定が適用されない問題の修正
・プレイヤーの追放時、ジャッジアニメーションが
　うるさかった問題を修正
・ヤンデレの想い人と邪魔者が
　全生存者から見えてしまった問題を修正
・役職別の成績が上書きされたり、
　死因が他人のものとして記録されたり、
　新しい役職の成績が記録されなかったりする問題の修正
・TaskBattleの全マップモードを2周目まで遊ぶと、
　ゲーム終了時の処理が止まってしまう問題の修正
・アップデートのダウンロードに失敗すると
　Modが読み込めなくなる問題の修正
・試合終了後に通報ができなくなってしまう問題の修正
・サドンデスモードで全員の名前が
　表示されなくなる問題の修正
・会議や投票、勝利判定、切断あたりの処理を安全に
・その他いろいろ修正
・それとパフォーマンス改善も！

案の定、新しいバージョンの用意には時間がかかってしまった...(一か月以上)
次回はもっと早く!!(
あ、でも今回は結構いろいろやったので、準備にかかった時間と変更量は十分釣り合ってると思います、多分。多分ね。

ToritenKabosu",
                    Date = "2026-11-28T12:00:00Z"
                };
                AllModNews.Add(n31300);
                var n31400 = new ModNews
                {
                    Number = 1000024,
                    Title = "利用規約/プライバシーポリシーの更新/制定に合わせた対応と軽微なバグ修正。",
                    SubTitle = $"<{Main.ModColor}>TownOfHost-Fun v3.1.4.0.β</color>",
                    ShortTitle = $"<{Main.ModColor}>★TOH-F v.3.1.4.0.β</color>",
                    Text =
@"<b>このModはβ版です</b>

<b>【重要なお知らせ】</b>
・利用規約とプライバシーポリシーを公開しました。ご利用にあたっては、GitHub Wikiの各ページをご確認ください。
・TOH-Fの利用をもって、利用規約に同意したものとみなします。

<b>【変更点】</b>
・ランダム配役の最小人数が最大人数を超えている設定でゲームを開始できてしまう問題を修正し、開始をブロックして警告を表示するようにしました。
・一部の設定が反映されていなかった問題を修正しました。
・初回起動時、利用規約への同意を求めるように変更しました。
・ゲーム設定のオプション生成の処理の改善を行い、パフォーマンスを向上させました。
・TOH-Fの初期化(ロード)中、タスクバーに進捗が表示されるようにしました。
・設定ファイルのバージョンが合わない場合、自動でバックアップを取るようにしました。

ToritenKabosu",
                    Date = "2026-12-12T21:30:00Z"
                };
                AllModNews.Add(n31400);
                var n31500 = new ModNews
                {
                    Number = 1000025,
                    Title = "最後のデバッグ版、バグ修正等",
                    SubTitle = $"<{Main.ModColor}>TownOfHost-Fun v3.1.5.0.β</color>",
                    ShortTitle = $"<{Main.ModColor}>★TOH-F v.3.1.5.0.β</color>",
                    Text =
@"<b>このModはβ版です</b>
おそらく、これが正式リリースに向けた最後のデバッグ版です。

<b>【変更点】</b>
・デスペアーが配役されなかった問題の修正
・ノンカウンティングが効いていなかった問題の修正
・メインメニュー遷移時のフリーズの軽減
・参加・退出、会議終了まわりの処理を安全化
・その他いろいろ修正とパフォーマンス改善、それと動作には関係のないリファクタリングなど。

まもなく正式リリース版が公開できると思います。
正式リリース版がバグり散らかさないためにも、ぜひ実際に動かしてバグ報告をお願いします。
バグ報告はTOH-Fの公式Discordサーバーにて受け付けています。よろしくお願いします。

ToritenKabosu
",
                    Date = "2026-12-26T21:30:00Z"
                };
                AllModNews.Add(n31500);
                var n36000 = new ModNews
                {
                    Number = 1000026,
                    Title = "遂に正式リリース！",
                    SubTitle = $"<{Main.ModColor}>TownOfHost-Fun v3.6.0.0</color>",
                    ShortTitle = $"<{Main.ModColor}>★TOH-F v.3.6.0.0</color>",
                    Text =
@"ついに正式リリースです！

長らくβ版として開発してきましたが、ようやく正式版として公開できるようになりました。
テストプレイに協力してくださった皆さん、バグ報告をくださった皆さん、本当にありがとうございました！

<b>【変更点】</b>
・正式リリースに向けたバグ修正をたくさん
・音声設定が効いていなかった問題の修正
・その他いろいろ修正とパフォーマンス改善

まだまだバグは残っていると思うので、見つけたら公式Discordサーバーで報告してもらえると助かります。
これからもTOH-Fをよろしくお願いします！

ToritenKabosu
",
                    Date = "2027-1-1T00:00:00Z"
                };
                AllModNews.Add(n36000);


                AnnouncementPopUp.UpdateState = AnnouncementPopUp.AnnounceState.NotStarted;
            }
            #endregion
        }
    }
    //ここもTownOfHost_Y様を参考に..!
    public static readonly string ModNewsURL = $"{Main.GithubRawUrl}ModNews.json";
    static bool downloaded = false;

    [HarmonyPatch(typeof(MainMenuManager), nameof(MainMenuManager.Start)), HarmonyPostfix]
    public static void StartPostfix(MainMenuManager __instance)
    {
        static IEnumerator FetchModNews()
        {
            if (downloaded)
            {
                yield break;
            }
            yield return null;

            JObject json = null;
            yield return JsonLoader.LoadJsonFromGitHubRawFile(ModNewsURL, (JObject j) =>
            {
                json = j;
                downloaded = true;
            });
            if (!downloaded || json == null) yield break;

            var newsArray = json["News"];
            if (newsArray == null) yield break;

            for (var news = newsArray.First; news != null; news = news.Next)
            {
                if (!int.TryParse(news["Number"]?.ToString(), out var number)) continue;
                JsonModNews n = new(
                    number, news["Title"]?.ToString(), news["Subtitle"]?.ToString(), news["Short"]?.ToString(),
                    (news["Body"]?.ToString() ?? news["Text"]?.ToString()), news["Date"]?.ToString());
            }
        }
        __instance.StartCoroutine(FetchModNews().SafeWrap().WrapToIl2Cpp());
    }

    private static DateTime ParseNewsDateSafe(string dateText)
    {
        if (string.IsNullOrWhiteSpace(dateText)) return DateTime.MinValue;
        if (DateTime.TryParse(dateText, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AssumeUniversal | System.Globalization.DateTimeStyles.AdjustToUniversal, out var invariantDate))
            return invariantDate;
        if (DateTime.TryParse(dateText, out var localDate))
            return localDate;
        return DateTime.MinValue;
    }

    [HarmonyPatch(typeof(PlayerAnnouncementData), nameof(PlayerAnnouncementData.SetAnnouncements)), HarmonyPrefix]
    public static bool SetModAnnouncements(PlayerAnnouncementData __instance, [HarmonyArgument(0)] ref Il2CppReferenceArray<Announcement> aRange)
    {
        CurrentAnnouncementData = __instance;
        OriginalAnnouncements = aRange;

        if (AllModNews.Count < 1)
        {
            Init();
            AllModNews.Do(n => n.Text = $"<size=0%>{Main.ForkId}_MOD</size>" + n.Text);
            AllModNews.Do(n => JsonAndAllModNews.Add(n));
            JsonAndAllModNews.Sort((a1, a2) => DateTime.Compare(ParseNewsDateSafe(a2?.Date), ParseNewsDateSafe(a1?.Date)));
        }

        List<Announcement> FinalAllNews = new();
        JsonAndAllModNews.Do(n => FinalAllNews.Add(n.ToAnnouncement()));
        foreach (var announcement in AnnouncementBoard.ToAnnouncements())
        {
            if (!FinalAllNews.Any(n => n.Number == announcement.Number))
                FinalAllNews.Add(announcement);
        }
        if (aRange != null)
        {
            foreach (var news in aRange)
            {
                if (news != null && !JsonAndAllModNews.Any(x => x.Number == news.Number))
                    FinalAllNews.Add(news);
            }
        }
        FinalAllNews.Sort((a1, a2) => DateTime.Compare(ParseNewsDateSafe(a2?.Date), ParseNewsDateSafe(a1?.Date)));

        aRange = new(FinalAllNews.Count);
        for (int i = 0; i < FinalAllNews.Count; i++)
            aRange[i] = FinalAllNews[i];

        return true;
    }
}