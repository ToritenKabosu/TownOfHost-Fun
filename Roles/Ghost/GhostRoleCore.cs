using System.Linq;
using TownOfHost.Roles.AddOns.Common;
using TownOfHost.Roles.AddOns.Crewmate;
using TownOfHost.Roles.AddOns.Impostor;
using TownOfHost.Roles.AddOns.Neutral;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Ghost;
using TownOfHost.Roles.Neutral;

namespace TownOfHost;

class GhostRoleCore
{
    [Attributes.GameModuleInitializer]
    public static void Init()
    {
        var addons = IAddon.GetAllAddons();
        foreach (var addon in addons)
        {
            addon.SystemInit();
            addon.Init();
        }

        AsistingAngel.Init();
        DemonicCrusher.Init();
        DemonicTracker.Init();
        DemonicVenter.Init();
        DemonicSupporter.Init();
        Ghostbuttoner.Init();
        GhostNoiseSender.Init();
        GhostReseter.Init();
        GhostRumour.Init();
        GuardianAngel.Init();
        SpiritGuide.Init();

        //アドオンもここ置かせて( ᐛ )
        LastImpostor.Init();
        LastNeutral.Init();
        Management.Init();
        Amnesia.Init();
        Amanojaku.Init();
        Workhorse.Init();
        AntiTeleporter.Init();
        Notice.Init();
        OneWolf.Init();
        Twins.Init();

        // tohf Ghosts
        //GhostDragger.Init();
        BlindGhost.Init();
        Stack.Init();
    }
    public static void SetupCustomOptionAddonAndIsGhostRole()
    {
        var addons = IAddon.GetAllAddons();
        var baddons = addons.Where(addon => addon.Type is AddonType.Buff);
        var daddons = addons.Where(addon => addon.Type is AddonType.Debuff);

        // Add-Ons
        Amanojaku.SetupCustomOption();
        LastImpostor.SetupCustomOption();
        LastNeutral.SetupCustomOption();
        Workhorse.SetupCustomOption();

        Stack.SetupCustomOption();
        ObjectOptionitem.Create(1_000_116, "Buff-Addon", true, null, TabGroup.Addons)
            .SetOptionName(() => "Buff Add-on").SetColor(UtilsRoleText.GetRoleColor(CustomRoles.Moon)).SetTag(CustomOptionTags.Role);
        foreach (var baddon in baddons)
        {
            Logger.Info($"初期化(バフ属性): {baddon}", "GhostRoleCore");
            baddon.SetupCustomOption();
        }
        //バフ(ゲッサー→特定陣営→会議効果→タスクターン)
        AntiTeleporter.SetupCustomOption();
        Notice.SetupCustomOption();
        //デバフ達
        ObjectOptionitem.Create(1_000_117, "Debuff-Addon", true, null, TabGroup.Addons)
            .SetOptionName(() => "Debuff Add-on").SetColor(UtilsRoleText.GetRoleColor(CustomRoles.SlowStarter)).SetTag(CustomOptionTags.Role);
        foreach (var daddon in daddons)
        {
            Logger.Info($"初期化(デバフ属性): {daddon}", "GhostRoleCore");
            daddon.SetupCustomOption();
        }
        Amnesia.SetupCustomOption();
        OneWolf.SetupCustomOption();
        //ゆーれーやくしょく
        ObjectOptionitem.Create(1_000_118, "Madmate", true, null, TabGroup.GhostRoles)
            .SetOptionName(() => "Mad Ghost").SetColor(ModColors.MadMateOrenge).SetTag(CustomOptionTags.Role);
        DemonicTracker.SetupCustomOption();
        DemonicCrusher.SetupCustomOption();
        DemonicVenter.SetupCustomOption();
        DemonicSupporter.SetupCustomOption();
        ObjectOptionitem.Create(1_000_119, "Madmate", true, null, TabGroup.GhostRoles)
            .SetOptionName(() => "Neutral Ghost").SetColor(ModColors.NeutralGray).SetTag(CustomOptionTags.Role);
        AsistingAngel.SetupCustomOption();
        ObjectOptionitem.Create(1_000_120, "Madmate", true, null, TabGroup.GhostRoles)
            .SetOptionName(() => "Crew Ghost").SetColor(ModColors.CrewMateBlue).SetTag(CustomOptionTags.Role);
        Ghostbuttoner.SetupCustomOption();
        GhostNoiseSender.SetupCustomOption();
        GhostReseter.SetupCustomOption();
        GhostRumour.SetupCustomOption();
        GuardianAngel.SetupCustomOption();
        SpiritGuide.SetupCustomOption();

        // tohf Ghosts
        //GhostDragger.SetupCustomOption();
    }
}