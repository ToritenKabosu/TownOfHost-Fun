# TownOfHost-Fun
[![TownOfHost_Fun_Icon](./Images/TownOfHost-Fun.png)](https://github.com/ToritenKabosu/TownOfHost-Fun/)
<br>
<div align="center">
<i>This mod is not affiliated with Among Us or Innersloth LLC,<br> and the content contained therein is not endorsed or otherwise sponsored by Innersloth LLC.<br>
Portions of the materials contained herein are property of Innersloth LLC.<br>
© Innersloth LLC.</i><br>
</div>

## このREADMEは更新してません。

## TOHFについて
TOHFは、[TownOfHost-K](https://github.com/KYMario/TownOfHost-K/)様に、役職などを追加したModです。<br>
このModを使用して発生したバグは、Innersloth様(Among Us公式)や他Mod様に報告せず、このTOHFの開発者に報告してください。<br>

**最新版: https://github.com/ToritenKabosu/TownOfHost-Fun/releases/latest/**<br>
旧版: https://github.com/ToritenKabosu/TownOfHost-Fun/releases/

また、TOH-Fクライアント専用のModも存在し、クライアントだけの機能が使用できます。<br>
クライアント専用Modは[こちら](https://github.com/ToritenKabosu/TownOfHost-Fun-ForClient)

### Discordは[こちら](https://discord.gg/tKHPHTHDXw)

## 禁止/注意事項
<details open>
<summary><b>禁止事項</b></summary>
- <b>公開部屋から、Mod部屋への誘導行為は厳禁です</b><br>
&nbsp;&nbsp;&nbsp;&nbsp;∟ 例:非公開ルームでMod部屋を立て、公開部屋にてMod部屋のコードを貼り他ユーザーをMod部屋に誘導する行為 など<br>
</details>
<details open>
<summary>注意事項</summary>
- このModはβ版です。予期しないバグが発生する可能性がありますので、ご理解のうえご利用ください。
</details>

## TOH-Fの機能
### CustomPromation
Discordなどでルーム宣伝用のテンプレートを作成・コピーできる機能です。
#### テンプレートの定義方法
基本的には、[template機能](https://github.com/tukasa0001/TownOfHost?tab=readme-ov-file#%E3%83%86%E3%83%B3%E3%83%97%E3%83%AC%E3%83%BC%E3%83%88)と同じように設定することが出来ます。<br>
Among Usと同フォルダにある、`./TOHF-DATA/CustomPromation.txt`を編集します。<br>
`タグ:内容`のように記載してください。<br>
改行には\nまたは\<br>を使用します。<br>
また、{変数}のように記載することでその変数の内容が自動的に挿入されます。<br>
| 変数名                                     | 内容           |
|--------------------------------------------|----------------|
| RoomCode<br>Code                           | ルームコード   |
| Map                                        | マップ名       |
| Host<br>HostName                           | ホスト名       |
| ModName                                    | Mod名          |
| AbbreviationModName<br>ForkId              | Mod名の略称    |
| ModColor                                   | Modの色        |
| ModVersion<br>PluginVersion<br>Version     | Modバージョン  |
| Roles                                      | 有効な役職一覧 |
| Server                                     | サーバー名     |
| BuildType                                  | ビルド構成     |

記載例:
```
p1:{Code}\n{Map}\n{Host}\n{ForkId}\n{Server}\n誰でも
p2:{Code}\n{ForkId}\n{Server}\n{Map}\n誰でも
p3:{Code}\nTOH-F\n誰でも
```
#### テンプレートの使用方法
ゲーム内チャットにて、`/gp [タグ]`を入力し、送信します。<br>
コマンドを送信すると、指定したタグに対応するテンプレートがクリップボードにコピーされます。

### チャットコマンド
ゲーム内チャットにて、以下のコマンドが使用できます。<br>
#### ホストが使用できるコマンド
| コマンド                                                         | 説明                                                                                                                                        |
|------------------------------------------------------------------|---------------------------------------------------------------------------------------------------------------------------------------------|
| /random [最小] [最大]<br>/rand  [最小] [最大]                    | [最小]から[最大]までのランダムな数値をチャットに表示します                                                                                  |
| /currentpositionoutput<br>/cpo                                   | 自身の現在位置をチャットに表示します                                                                                                        |
| /nt a [内容]<br>/note a [内容]<br>/mm a [内容]<br>/memo a [内容] | メモを追加します                                                                                                                            |
| /nt r<br>/note r<br>/mm r<br>/memo r                             | メモを削除します                                                                                                                            |
| /nt s<br>/note s<br>/mm s<br>/memo s                             | メモを表示します                                                                                                                            |
| /end m<br>/e m                                                   | 会議を終了します                                                                                                                            |
| /end g<br>/e g                                                   | ゲームを終了します                                                                                                                          |
| /gp                                                              | ルーム宣伝用テンプレートをクリップボードにコピーします。                                                                                    |
| /gp [タグ]                                                       | 指定したタグのルーム宣伝用テンプレートをクリップボードにコピーします。<br>詳しくは、[CustomPromation](#CustomPromation)を参照してください。 |
| /warp [x] [y]<br>/wp [x] [y]                                     | カスタムサーバーでのみ有効。指定した座標にワープします                                                                                      |
| /checklevelbug<br>/clb                                           | ロビーで、レベルバグが発生する可能性があるかどうか、ルームコードから判定します。                                                            |
| /setplayerslimit [人数]<br>/setplayers [人数]<br>/sp [人数]      | プレイヤー上限を変更します。                                                                                                                |

#### 非クライアントが使用できるコマンド
| コマンド                                                         | 説明                                                                             |
|------------------------------------------------------------------|----------------------------------------------------------------------------------|
| /random [最小] [最大]<br>/rand  [最小] [最大]                    | [最小]から[最大]までのランダムな数値をチャットに表示します                       |
| /currentpositionoutput<br>/cpo                                   | 自身の現在位置をチャットに表示します                                             |
| /nt a [内容]<br>/note a [内容]<br>/mm a [内容]<br>/memo a [内容] | メモを追加します                                                                 |
| /nt r<br>/note r<br>/mm r<br>/memo r                             | メモを削除します                                                                 |
| /nt s<br>/note s<br>/mm s<br>/memo s                             | メモを表示します                                                                 |
| /checklevelbug<br>/clb                                           | ロビーで、レベルバグが発生する可能性があるかどうか、ルームコードから判定します   |
| /rename [名前]<br>/r [名前]                                      | 名前を変更します                                                                 |
| /nametitle [タイトル]<br>/nmt [タイトル]                         | 名前の上に、役職名のように[タイトル]の文字を表示します                           |
| /warp [x] [y]<br>/wp [x] [y]                                     | カスタムサーバーでのみ有効。指定した座標にワープします                           |

### 排他設定
移植元: <b>[SuperNewRoles](https://supernewroles.com/)</b>様<br>
> 同時に排出されてほしくない役職を設定出来ます<br>
> グループ毎に最大輩出数の数だけグループ内の役職が排出されます<br>
> 役職は陣営をまたいで設定出来ます<br>

([SNR公式Wiki](https://wiki.supernewroles.com/ja/Description/Mod/%E3%82%AB%E3%82%B9%E3%82%BF%E3%83%A0%E8%A8%AD%E5%AE%9A#%E6%8E%92%E4%BB%96%E8%A8%AD%E5%AE%9A)より)<br>
また、TOH-Fではグループ番号の小さいほど排他設定の優先度が高くなっています。<br>

## 導入方法
<details close>
<summary><h3>初めてModを入れる場合</h3></summary>
1. <a href="https://github.com/ToritenKabosu/TownOfHost-Fun/releases/latest/">最新版のModのリリース</a>のzipをダウンロード<br>
2. Among Usフォルダをコピーし、コピーしたAmongUsフォルダの名前を<code>Among Us - TOHF</code>などに変更<br>
3. '1.'でダウンロードしたzipを解凍<br>
4. 解凍したフォルダの中身を'2.'でコピーしたフォルダにコピペ<br>
5. 起動して完了
</details>
<details close>
<summary><h3>Modアップデートを行う場合</h3></summary>
1. <a href = "https://github.com/ToritenKabosu/TownOfHost-Fun/releases/latest/">最新版のModのリリース</a>の、<code>TownOfHost-Fun.dll</code>をダウンロード<br>
2. Modが入っているAmong Usフォルダを開く<br>
3. 開いているフォルダの<code>BepInEx\plugins</code>を開く<br>
4. そのフォルダ内の、<code>TownOfHost-Fun.dll</code>を'1.'でダウンロードしたdllと置き換え<br>
5. 起動して完了
</details>



### クレジット
#### [TownOfHost](https://github.com/tukasa0001/TownOfHost/)
- Fork元の[TownOfHost-K](https://github.com/KYMario/TownOfHost-K/)様のFork元Modです。
#### [TownOfHost-K](https://github.com/KYMario/TownOfHost-K/)
- Fork元のModです。
#### [TownOfHost_ForE](https://github.com/AsumuAkaguma/TownOfHost_ForE/)
- ペットボタンの使用を感知するシステムの作成に参考にさせて頂きました。
#### [TownOfNext](https://github.com/TownOfNext/TownOfNext)
- スカベンジャーを移植させて頂きました。
#### [TownOfHost-Enhanced](https://github.com/EnhancedNetwork/TownofHost-Enhanced)
- 透明化システムの仕組みを参考にさせていただきました。
#### [EndlessHostRoles](https://github.com/Gurge44/EndlessHostRoles)
- プレイヤーのタスクを増やすシステム、CustomNetPlayerObjectのシステムなど、主にシステム関連で参考にさせていただきました。
- また、会議でシェイプシフトを使用し、アビリティを発動するというシステムは、霊媒師の霊媒方法のアイデア元です。
#### [MoreGamemodes](https://github.com/Rabek009/MoreGamemodes/)
- CustomNetPlayerObject作成に参考にさせていただきました。
#### [Project:Lotus](https://github.com/Lotus-AU/LotusContinued/)
- CustomNetPlayerObjectの作成、メニュー画面の背景の変更など参考にさせていただきました。
#### [TheOtherRoles-GM](https://github.com/yukinogatari/TheOtherRoles-GM)
- 悪女を移植させていただきました。
#### [SuperNewRoles](https://github.com/SuperNewRoles/SuperNewRoles/)
- 排他設定を移植させていただきました。
#### [ExtremeRoles](https://github.com/yukieiji/ExtremeRoles/)
- ヤンデレを移植させていただきました。
### 音声クレジット
このModで使用している音声素材は、以下のサイトからお借りしています。
- [OtoLogic](https://otologic.jp/) 様 (CC BY 4.0 ライセンス)

### メニュー画面のGithub/Discordアイコンについて
メニュー画面で使用している GitHub および Discord のアイコンのロゴは、それぞれの公式サイトから取得した公式ロゴです。<br>
これらのロゴを使用する際は、<b>本Modの`Resources`フォルダからではなく、以下の公式配布ページからダウンロードし、各サービスの利用条件に従ってください。</b><br>
[Githubロゴ配布ページ](https://github.com/logos)<br>
[Discordロゴ配布ページ](https://discord.com/branding)<br>
