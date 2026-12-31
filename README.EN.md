# TownOfHost-Fun
[![TownOfHost_Fun_Icon](./Images/TownOfHost-Fun.png)](https://github.com/ToritenKabosu/TownOfHost-Fun/)
<br>
<div align="center">
<i>This mod is not affiliated with Among Us or Innersloth LLC,<br> and the content contained therein is not endorsed or otherwise sponsored by Innersloth LLC.<br>
Portions of the materials contained herein are property of Innersloth LLC.<br>
© Innersloth LLC.</i><br>
</div>

## About TOHF
TOHF is a Mod that adds roles and other features to [TownOfHost-K](https://github.com/KYMario/TownOfHost-K/). <br>
Please report bugs found in TOHF to the TOHF developers, not to Innersloth (Among Us official) or other Mod developers. <br>

**Latest Release: https://github.com/ToritenKabosu/TownOfHost-Fun/releases/latest/**<br>
Previous Releases: https://github.com/ToritenKabosu/TownOfHost-Fun/releases/

Additionally, there is a client-exclusive Mod for TOHF that provides client-only features. <br>
The client-exclusive Mod can be found [here](https://github.com/ToritenKabosu/TownOfHost-Fun-ForClient)

### Discord: [Join Here](https://discord.gg/tKHPHTHDXw)

## Prohibited/Cautionary Items
<details open>
<summary><b>Prohibited Actions</b></summary>
- <b>Recruiting players from public rooms to Mod rooms is strictly prohibited</b><br>
&nbsp;&nbsp;&nbsp;&nbsp;∟ Example: Creating a Mod room in a private setting and posting the Mod room code in a public room to invite other users to the Mod room, etc.<br>
</details>
<details open>
<summary>Cautionary Items</summary>
- This Mod is in beta. There is a possibility of unexpected bugs, so please use it with this understanding.
</details>

## Features of TOHF
### CustomPromation
A feature that allows you to create and copy templates for room promotions on Discord and other platforms.
#### How to Define Templates
Basically, you can configure it the same way as the [template feature](https://github.com/tukasa0001/TownOfHost?tab=readme-ov-file#%E3%83%86%E3%83%B3%E3%83%97%E3%83%AC%E3%83%BC%E3%83%88). <br>
Edit `./TOHF-DATA/CustomPromation.txt` in the same folder as Among Us. <br>
Write it in the format `tag:content`. <br>
Use \n or \<br> for line breaks. <br>
Also, by writing it as {variable}, the content of that variable will be automatically inserted. <br>
| Variable Name                              | Content               |
|--------------------------------------------|-----|
| RoomCode<br>Code                           | Room Code   |
| Map                                        | Map Name       |
| Host<br>HostName                           | Host Name       |
| ModName                                    | Mod Name          |
| AbbreviationModName<br>ForkId              | Mod Name Abbreviation    |
| ModColor                                   | Mod Color        |
| ModVersion<br>PluginVersion<br>Version     | Mod Version  |
| Roles                                      | List of Enabled Roles |
| Server                                     | Server Name     |
| BuildType                                  | Build Configuration                  |

Example:
```
p1:{Code}\n{Map}\n{Host}\n{ForkId}\n{Server}\nAnyone
p2:{Code}\n{ForkId}\n{Server}\n{Map}\nAnyone
p3:{Code}\nTOH-F\nAnyone
```
#### How to Use Templates
Enter `/gp [tag]` in the in-game chat and send it. <br>
When you send the command, the template corresponding to the specified tag will be copied to your clipboard.

### Chat Commands
The following commands can be used in the in-game chat. <br>
#### Commands Available to Hosts
| Command                                                         | Description                                                                                                                                        |
|------------------------------------------------------------------|---------------------------------------------------------------------------------------------------------------------------------------------|
| /random [min] [max]<br>/rand  [min] [max]                    | Display a random number between [min] and [max] in the chat                                                                                  |
| /currentpositionoutput<br>/cpo                                   | Display your current position in the chat                                                                                                        |
| /nt a [content]<br>/note a [content]<br>/mm a [content]<br>/memo a [content] | Add a memo                                                                                                                            |
| /nt r<br>/note r<br>/mm r<br>/memo r                             | Delete a memo                                                                                                                            |
| /nt s<br>/note s<br>/mm s<br>/memo s                             | Display memos                                                                                                                            |
| /end m<br>/e m                                                   | End the meeting                                                                                                                            |
| /end g<br>/e g                                                   | End the game                                                                                                                          |
| /gp                                                              | Copy room promotion template to clipboard.                                                                                    |
| /gp [tag]                                                       | Copy the room promotion template for the specified tag to clipboard. <br>For details, see [CustomPromation](#CustomPromation). |
| /warp [x] [y]<br>/wp [x] [y]                                     | Valid only on custom servers. Warp to the specified coordinates                                                                                      |
| /checklevelbug<br>/clb                                           | In the lobby, determine from the room code whether a level bug might occur.                                                            |
| /setplayerslimit [number]<br>/setplayers [number]<br>/sp [number]      | Change the player limit.                                                                                                                |

#### Commands Available to Non-Clients
| Command                                                         | Description                                                                             |
|------------------------------------------------------------------|------------------|
| /random [min] [max]<br>/rand  [min] [max]                    | Display a random number between [min] and [max] in the chat                       |
| /currentpositionoutput<br>/cpo                                   | Display your current position in the chat                                             |
| /nt a [content]<br>/note a [content]<br>/mm a [content]<br>/memo a [content] | Add a memo                                                                 |
| /nt r<br>/note r<br>/mm r<br>/memo r                             | Delete a memo                                                                 |
| /nt s<br>/note s<br>/mm s<br>/memo s                             | Display memos                                                                 |
| /checklevelbug<br>/clb                                           | In the lobby, determine from the room code whether a level bug might occur.   |
| /rename [name]<br>/r [name]                                      | Change your name                                                                 |
| /nametitle [title]<br>/nmt [title]                         | Display [title] text above your name like a role name                           |
| /warp [x] [y]<br>/wp [x] [y]                                     | Valid only on custom servers. Warp to the specified coordinates                           |

### Exclusive Settings
Ported from: <b>[SuperNewRoles](https://supernewroles.com/)</b><br>
> You can configure roles that should not be spawned at the same time. <br>
> For each group, up to the maximum number of roles in the group will be spawned. <br>
> Roles can be set across factions. <br>

(From [SNR Official Wiki](https://wiki.supernewroles.com/ja/Description/Mod/%E3%82%AB%E3%82%B9%E3%82%BF%E3%83%A0%E8%A8%AD%E5%AE%9A#%E6%8E%92%E4%BB%96%E8%A8%AD%E5%AE%9A))<br>
Also, in TOHF, the smaller the group number, the higher the priority of the exclusive settings. <br>

## Installation
<details close>
<summary><h3>For Installing Mod for the First Time</h3></summary>
1. Download the zip file from <a href="https://github.com/ToritenKabosu/TownOfHost-Fun/releases/latest/">the latest release of the Mod</a><br>
2. Copy your Among Us folder and rename the copied Among Us folder to something like <code>Among Us - TOHF</code><br>
3. Extract the zip file downloaded in step 1<br>
4. Copy the contents of the extracted folder into the folder copied in step 2<br>
5. Launch and complete
</details>
<details close>
<summary><h3>For Updating Mod</h3></summary>
1. Download <code>TownOfHost-Fun.dll</code> from <a href = "https://github.com/ToritenKabosu/TownOfHost-Fun/releases/latest/">the latest release of the Mod</a><br>
2. Open the Among Us folder with the Mod installed<br>
3. Open <code>BepInEx\plugins</code> in the open folder<br>
4. Replace <code>TownOfHost-Fun.dll</code> in that folder with the dll downloaded in step 1<br>
5. Launch and complete
</details>

### Credits
#### [TownOfHost](https://github.com/tukasa0001/TownOfHost/)
- This is the forked project from [TownOfHost-K](https://github.com/KYMario/TownOfHost-K/), which is the forked project from this mod.
#### [TownOfHost-K](https://github.com/KYMario/TownOfHost-K/)
- This is the forked project.
#### [TownOfHost_ForE](https://github.com/AsumuAkaguma/TownOfHost_ForE/)
- We referred to the system for detecting pet button usage.
#### [TownOfNext](https://github.com/TownOfNext/TownOfNext)
- We ported the Scavenger role.
#### [TownOfHost-Enhanced](https://github.com/EnhancedNetwork/TownofHost-Enhanced)
- We referred to the mechanism of the transparency system.
#### [EndlessHostRoles](https://github.com/Gurge44/EndlessHostRoles)
- We referred to the system for increasing player tasks, the CustomNetPlayerObject system, etc., mainly for system-related features.
- Additionally, the system of using shapeshift during meetings to activate abilities was inspired by the medium role's medium method.
#### [MoreGamemodes](https://github.com/Rabek009/MoreGamemodes/)
- We referred to the creation of CustomNetPlayerObject.
#### [Project:Lotus](https://github.com/Lotus-AU/LotusContinued/)
- We referred to the creation of CustomNetPlayerObject and changing the background of the menu screen.
#### [TheOtherRoles-GM](https://github.com/yukinatatari/TheOtherRoles-GM)
- We ported the Seductress role.
#### [SuperNewRoles](https://github.com/SuperNewRoles/SuperNewRoles/)
- We ported the exclusive settings.
#### [ExtremeRoles](https://github.com/yukieiji/ExtremeRoles/)
- We ported the Yandere role.
### Audio Credits
The audio materials used in this Mod are borrowed from the following sites:
- [OtoLogic](https://otologic.jp/) (CC BY 4.0 License)

### Regarding GitHub/Discord Icons on the Menu Screen
The logos for GitHub and Discord used on the menu screen are official logos obtained from their respective official websites. <br>
When using these logos, <b>do not use them from the `Resources` folder in this Mod, but instead download them from the following official distribution pages and follow each service's terms of use.</b><br>
[GitHub Logo Distribution Page](https://github.com/logos)<br>
[Discord Logo Distribution Page](https://discord.com/branding)
