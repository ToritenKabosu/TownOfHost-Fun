namespace TownOfHost
{
    public static class TohfAntiBug
    {
        /*
        public class AntiReviveBug
        {
            public static List<byte> DeadPlayers;

            public static void DeadPlayersExile()
            {
                _ = new LateTask(() =>
                {
                    var late = 0f;
                    foreach (var pc in PlayerCatch.AllPlayerControls)
                    {
                        if (!DeadPlayers.Contains(pc.PlayerId)) continue;
                        _ = new LateTask(() =>
                        {
                            pc.RpcExileV2();
                            // これforeachで送っていい物なのだろうか()
                            pc.SyncSettings();
                            pc.MarkDirtySettings();
                            RPC.RpcSyncAllNetworkedPlayer();
                        }, late, $"dead players exile late: {late}");
                        late += 0.2f;
                    }
                }, 0.8f, "dead players exile");
            }

            [GameModuleInitializer]
            public static void Init()
            {
                DeadPlayers = new();
                DeadPlayers.Clear();
                UtilsF.transplent = false;
            }
            public class WhenMurder
            {
                public static void WhenMurderPlayer(PlayerControl target, bool __state)
                {
                    if (!__state || !target.Data.IsDead || !AmongUsClient.Instance.AmHost) return;
                    DeadPlayers.Add(target.PlayerId);
                }
            }
            public class WhenExile
            {
                public static void WhenExilePlayer(ExileController __instance)
                {
                    try
                    {
                        if (__instance?.initData?.networkedPlayer?.PlayerId is null) return;
                        DeadPlayers.Add(__instance.initData.networkedPlayer.PlayerId);
                    }
                    catch { }
                }
            }
            public class WhenExileAirship
            {
                public static void WhenExilePlayerAirship(PlayerControl pc)
                {
                    try
                    {
                        DeadPlayers.Add(pc.PlayerId);
                    }
                    catch { }
                }
            }
        }
        */

    }
}
