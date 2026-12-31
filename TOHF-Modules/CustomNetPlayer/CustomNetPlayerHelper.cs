namespace TownOfHost
{
    public static class CustomNetPlayerHelper
    {
        [Attributes.DelayPluginModuleInitializer]
        public static void Load()
        {
            CustomNetPlayer.CustomNetPlayers = new();
            CustomNetPlayer.MaxCNPId = -1;
        }

        [Attributes.GameModuleInitializer]
        public static void Init()
        {
            CustomNetPlayer.CustomNetPlayers.Clear();
        }
    }
}
