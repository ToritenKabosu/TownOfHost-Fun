using System;
using AmongUs.Data;
using Il2CppInterop.Runtime;
using TMPro;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TownOfHost.Modules.ClientOptions;

public static class SoundSettingsScreen
{
    public static SlideBar Music { get; private set; }
    public static SlideBar Sound { get; private set; }
    public static SlideBar Ambience { get; private set; }
    public static SlideBar MapTheme { get; private set; }

    public static void Init(OptionsMenuBehaviour optionsMenuBehaviour)
    {
        CreateButton(optionsMenuBehaviour, Buttons.Music, 1f);
        CreateButton(optionsMenuBehaviour, Buttons.Sound, 1f);
        CreateButton(optionsMenuBehaviour, Buttons.Ambience, 0.298f);
        CreateButton(optionsMenuBehaviour, Buttons.MapTheme, -0.1f);

        Sound.SetValue(DataManager.Settings.Audio.SfxVolume);
        Music.SetValue(DataManager.Settings.Audio.MusicVolume);
        Ambience.SetValue(DataManager.Settings.Audio.AmbienceVolume);
        MapTheme.SetValue(Main.MapTheme.Value);

        optionsMenuBehaviour.MusicSlider.transform.localPosition = new Vector3(100, 100);
        optionsMenuBehaviour.SoundSlider.transform.localPosition = new Vector3(100, 100);
    }

    private static void CreateButton(OptionsMenuBehaviour optionsMenuBehaviour, Buttons buttons, float y)
    {
        var Slideer = Object.Instantiate(buttons is Buttons.Music ? optionsMenuBehaviour.MusicSlider : optionsMenuBehaviour.SoundSlider, optionsMenuBehaviour.transform);
        Slideer.transform.localPosition += new Vector3(-0.8f, y);
        Slideer.transform.transform.SetLocalZ(-1f);
        Slideer.gameObject.SetActive(true);
        Slideer.OnValueChange = new();
        Slideer.OnValueChange.AddListener((Action)(() =>
        {
            switch (buttons)
            {
                case Buttons.Music:
                    DataManager.Settings.Audio.MusicVolume = Slideer.Value;
                    break;
                case Buttons.Sound:
                    DataManager.Settings.Audio.SfxVolume = Slideer.Value;
                    break;
                case Buttons.Ambience:
                    DataManager.Settings.Audio.AmbienceVolume = Slideer.Value;
                    break;
                case Buttons.MapTheme:
                    Main.MapTheme.Value = Slideer.Value;
                    UpdateMapTheme();
                    break;
            }
            ApplyVolumes();
        }));
        Slideer.gameObject.name = $"{buttons}-Setting";

        var titleTMP = Slideer.transform.FindChild("Text_TMP").GetComponent<TextMeshPro>();
        var titleRect = Slideer.transform.FindChild("Text_TMP").GetComponent<RectTransform>();
        titleTMP.enableWordWrapping = true;
        titleTMP.overflowMode = TextOverflowModes.Overflow;
        titleTMP.enableAutoSizing = true;
        titleTMP.fontSizeMax = 2.1f;
        titleTMP.fontSizeMin = 1.25f;
        titleRect.offsetMax = new(0.18f, titleRect.offsetMax.y);
        titleTMP.transform.SetLocalX(0.6498f);

        var button = Object.Instantiate(optionsMenuBehaviour.DisableMouseMovement, Slideer.transform);
        button.name = $"{Slideer.gameObject.name}-Reset";
        button.transform.localPosition = new Vector3(4.9f, 0f, 0f);
        button.transform.localScale -= new Vector3(0.4f, 0.4f);
        button.Text.text = Translator.GetString("Reset");

        var passiveButton = button.GetComponent<PassiveButton>();
        button.Background.size -= new Vector2(0.2f, 0f);
        button.transform.FindChild("ButtonHighlight").GetComponent<SpriteRenderer>().size -= new Vector2(0.2f, 0f);

        passiveButton.OnClick = new();
        switch (buttons)
        {
            case Buttons.Music:
                Music = Slideer;
                passiveButton.OnClick.AddListener((Action)(() =>
                {
                    DataManager.Settings.Audio.MusicVolume = AmongUs.Data.Settings.AudioSettingsData.DEFAULT_MUSIC_VOLUME;
                    Music.Value = DataManager.Settings.Audio.MusicVolume;
                    Music.UpdateValue();
                }));
                break;
            case Buttons.Sound:
                Sound = Slideer;
                passiveButton.OnClick.AddListener((Action)(() =>
                {
                    DataManager.Settings.Audio.SfxVolume = AmongUs.Data.Settings.AudioSettingsData.DEFAULT_SFX_VOLUME;
                    Sound.Value = DataManager.Settings.Audio.SfxVolume;
                    Sound.UpdateValue();
                }));
                break;
            case Buttons.Ambience:
                titleTMP.DestroyTranslator();
                titleTMP.text = Translator.GetString("Ambience");
                Ambience = Slideer;
                passiveButton.OnClick.AddListener((Action)(() =>
                {
                    DataManager.Settings.Audio.AmbienceVolume = AmongUs.Data.Settings.AudioSettingsData.DEFAULT_AMBIENCE_VOLUME;
                    Ambience.Value = DataManager.Settings.Audio.AmbienceVolume;
                    Ambience.UpdateValue();
                }));
                break;
            case Buttons.MapTheme:
                titleTMP.DestroyTranslator();
                titleTMP.text = $"{Translator.GetString("LobbyBGM")}";
                MapTheme = Slideer;
                passiveButton.OnClick.AddListener((Action)(() =>
                {
                    Main.MapTheme.Value = AmongUs.Data.Settings.AudioSettingsData.DEFAULT_AMBIENCE_VOLUME - 0.1f;
                    MapTheme.Value = Main.MapTheme.Value;
                    MapTheme.UpdateValue();
                    UpdateMapTheme();
                }));
                break;
        }
    }
    // DataManagerの変更イベント経由だと反映されないことがあるため、ミキサーへ直接書き込む
    private static float lastMusic = -1f;
    private static float lastSfx = -1f;
    private static float lastAmbience = -1f;

    public static void ApplyVolumes(bool force = false)
    {
        SoundManager soundManager;
        try { soundManager = SoundManager.Instance; }
        catch (System.Exception ex) { Logger.Info($"Instance error: {ex.Message}", "SoundSettings"); return; }
        if (soundManager == null) return;
        if (soundManager.mixer == null)
        {
            // 空のSoundManagerがInstanceに残っている場合、実物を探して差し替える
            foreach (var obj in Resources.FindObjectsOfTypeAll(Il2CppType.Of<SoundManager>()))
            {
                var candidate = obj.TryCast<SoundManager>();
                if (candidate != null && candidate.mixer != null)
                {
                    Logger.Info("Real SoundManager found, replacing instance", "SoundSettings");
                    HarmonyLib.AccessTools.Field(typeof(SoundManager), "instance").SetValue(null, candidate);
                    soundManager = candidate;
                    break;
                }
            }
            if (soundManager.mixer == null)
            {
                // 実物のSoundManagerが無い場合、ミキサーとグループを空のInstanceへ補う
                foreach (var obj in Resources.FindObjectsOfTypeAll(Il2CppType.Of<UnityEngine.Audio.AudioMixer>()))
                {
                    var candidate = obj.TryCast<UnityEngine.Audio.AudioMixer>();
                    if (candidate != null && candidate.GetFloat("MusicVolume", out _))
                    {
                        soundManager.mixer = candidate;
                        foreach (var group in candidate.FindMatchingGroups("Master"))
                        {
                            if (group.name == "Music") soundManager.musicMixer = group;
                            else if (group.name == "SFX") soundManager.sfxMixer = group;
                            else if (group.name == "Ambience") soundManager.ambienceMixer = group;
                            else if (group.name == "AmbienceHighPass") soundManager.ambienceHighPassMixer = group;
                        }
                        break;
                    }
                }
            }
        }
        // mixerフィールドがnullでも、チャンネル経由でミキサーを取る
        var mixers = new System.Collections.Generic.List<UnityEngine.Audio.AudioMixer>();
        var primary = soundManager.mixer ?? soundManager.MusicChannel?.audioMixer ?? soundManager.SfxChannel?.audioMixer;
        if (primary != null) mixers.Add(primary);
        // 空のSoundManagerがInstanceに残っている場合に備え、実物のミキサーを全部探す
        foreach (var obj in Resources.FindObjectsOfTypeAll(Il2CppType.Of<UnityEngine.Audio.AudioMixer>()))
        {
            var candidate = obj.TryCast<UnityEngine.Audio.AudioMixer>();
            if (candidate != null && candidate.GetFloat("MusicVolume", out _) && !mixers.Contains(candidate)) mixers.Add(candidate);
        }
        if (mixers.Count == 0) return;

        var audio = DataManager.Settings.Audio;
        if (force || lastMusic != audio.MusicVolume || lastSfx != audio.SfxVolume || lastAmbience != audio.AmbienceVolume)
        if (force || lastMusic != audio.MusicVolume)
        {
            lastMusic = audio.MusicVolume;
            foreach (var mixer in mixers) mixer.SetFloat("MusicVolume", ToDecibel(audio.MusicVolume));
        }
        if (force || lastSfx != audio.SfxVolume)
        {
            lastSfx = audio.SfxVolume;
            foreach (var mixer in mixers) mixer.SetFloat("SfxVolume", ToDecibel(audio.SfxVolume));
        }
        if (force || lastAmbience != audio.AmbienceVolume)
        {
            lastAmbience = audio.AmbienceVolume;
            foreach (var mixer in mixers) mixer.SetFloat("AmbienceVolume", ToDecibel(audio.AmbienceVolume));
        }
    }

    private static float ToDecibel(float volume) => volume <= 0f ? -80f : Mathf.Log10(volume) * 20f;

    // スライダーの変更通知が届かなかった場合の保険。設定画面の表示中に毎フレーム呼ばれる
    public static void SyncFromSliders()
    {
        if (Music == null || Sound == null || Ambience == null || MapTheme == null) return;

        var audio = DataManager.Settings.Audio;
        if (audio.MusicVolume != Music.Value) audio.MusicVolume = Music.Value;
        if (audio.SfxVolume != Sound.Value) audio.SfxVolume = Sound.Value;
        if (audio.AmbienceVolume != Ambience.Value) audio.AmbienceVolume = Ambience.Value;
        if (Main.MapTheme.Value != MapTheme.Value)
        {
            Main.MapTheme.Value = MapTheme.Value;
            UpdateMapTheme();
        }
        ApplyVolumes();
    }

    public static void UpdateMapTheme()
    {
        var targetVolume = GameStates.canmusic ? Main.MapTheme.Value : 0f;
        for (int index = 0; index < SoundManager.Instance.soundPlayers.Count; ++index)
        {
            ISoundPlayer soundPlayer = SoundManager.Instance.soundPlayers[index];
            if (soundPlayer.Name == "MapTheme")
            {
                var crossFader = soundPlayer.TryCast<CrossFader>();
                if (crossFader != null) crossFader.MaxVolume = targetVolume;
                soundPlayer.Player.volume = targetVolume;
                break;
            }
        }
    }
    public static void ChangeLanguage()
    {
        var optmenu = GameObject.Find("OptionsMenu").transform;
        Music = optmenu.FindChild("Music-Setting").GetComponent<SlideBar>();
        Sound = optmenu.FindChild("Sound-Setting").GetComponent<SlideBar>();
        Ambience = optmenu.FindChild("Ambience-Setting").GetComponent<SlideBar>();
        MapTheme = optmenu.FindChild("MapTheme-Setting").GetComponent<SlideBar>();

        Ambience.transform.FindChild("Text_TMP").GetComponent<TextMeshPro>().text = Translator.GetString("Ambience");
        MapTheme.transform.FindChild("Text_TMP").GetComponent<TextMeshPro>().text = Translator.GetString("LobbyBGM");

        SlideBar[] slideBars = new SlideBar[]
        {
            Music, Sound,
            Ambience, MapTheme
        };
        foreach (var slidebar in slideBars)
        {
            slidebar.gameObject.transform.FindChild($"{slidebar.gameObject.name}-Reset/Text_TMP").GetComponent<TextMeshPro>().text = Translator.GetString("Reset"); ;
        }
    }
    enum Buttons
    {
        Sound,
        Music,
        Ambience,
        MapTheme
    }
}
