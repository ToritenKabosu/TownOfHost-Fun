using AmongUs.Data;
using TownOfHost.Modules.Extensions;
using UnityEngine;

namespace TownOfHost.Patches;

public static class ModConsentMessage
{
    public static PrivacyPolicyMessage Registration { get; } = new PrivacyPolicyMessage
    {
        Id = "ModConsent",
        Priority = 10,
        ShouldShow = ModConsentMessage.ShouldShow,
        GetText = ModConsentMessage.GetText,
        GetButtons = ModConsentMessage.CreateButtons,
        OnShown = ModConsentMessage.OnShown,
        OnClosed = ModConsentMessage.OnClosed,
    };

    public static bool IsEnabled
    {
        get => Registration.IsEnabled;
        set => Registration.IsEnabled = value;
    }

    public static void Register()
    {
        PrivacyPolicyScreenCore.Register(Registration);
    }

    public static bool VanillaAccepted { get; private set; } = true;

    public static bool ShouldShow()
    {
        var refdata = DestroyableSingleton<ReferenceDataManager>.Instance?.Refdata;
        if (refdata == null) return false;

        VanillaAccepted = DataManager.Player.Onboarding.LastAcceptedPrivacyPolicyVersion == refdata.privacyPolicyVersion;
        if (!VanillaAccepted) return false;

        return !Main.AcceptedTermsOfUse.Value;
    }

    public static string GetText()
    {
        return "ConsentPopUp".GetString();
    }

    public static PrivacyPolicyMessageButtons CreateButtons()
    {
        return new PrivacyPolicyMessageButtons
        {
            AcceptText = VanillaAccepted ? "Accept".GetString() : "Ok".GetString(),
            OnAccept = () =>
            {
                if (VanillaAccepted)
                {
                    // Mod規約に同意
                    Main.AcceptedTermsOfUse.Value = true;
                    DataManager.Player.Save();
                }
                else
                {
                    // バニラへ誘導して終了
                    Application.Quit();
                }
            },
            CloseOnAccept = true,
            DeclineText = VanillaAccepted ? "Reject".GetString() : null,
            OnDecline = () => Application.Quit(),
            HideManageData = true,
            HideBack = false,
            AllowClose = true,
        };
    }

    public static void OnShown()
    {
        Logger.Info($"Mod consent popup shown (vanilla accepted: {VanillaAccepted})", "ModConsentPopUp");
    }

    public static void OnClosed()
    {
        var refdata = DestroyableSingleton<ReferenceDataManager>.Instance?.Refdata;
        if (refdata != null)
            DataManager.Player.Onboarding.LastAcceptedPrivacyPolicyVersion = refdata.privacyPolicyVersion;
        DataManager.Player.Save();

        Logger.Info("Mod consent popup closed", "ModConsentPopUp");
    }
}
