using System.Collections.Generic;
using TownOfHost.Roles;

namespace TownOfHost;

class AkujoHonmei
{
    public static List<PlayerControl> AkujoLoversHonmeis = new();
    public static PlayerControl AkujoPlayer;
    public static bool isAkujoLoversDead = false;

    public static void AkujoLoversSuicide(byte deathId = 0x7f, bool isExiled = false)
    {
        if (CustomRoles.Akujo.IsPresent() && isAkujoLoversDead == false)
        {
            foreach (var akuhoHonemis in AkujoLoversHonmeis)
            {
                if (!akuhoHonemis.Data.IsDead && akuhoHonemis.PlayerId != deathId) continue;

                isAkujoLoversDead = true;
                foreach (var pp in AkujoLoversHonmeis)
                {
                    if (akuhoHonemis.PlayerId == pp.PlayerId) continue;
                    if (pp.PlayerId != deathId && !pp.Data.IsDead)
                    {
                        PlayerState.GetByPlayerId(pp.PlayerId).DeathReason = CustomDeathReason.FollowingSuicide;
                        if (isExiled || GameStates.IsMeeting || AntiBlackout.IsSet)
                        {
                            MeetingHudPatch.TryAddAfterMeetingDeathPlayers(CustomDeathReason.FollowingSuicide, pp.PlayerId);
                            ReportDeadBodyPatch.IgnoreBodyids[akuhoHonemis.PlayerId] = false;
                        }
                        else
                            pp.RpcMurderPlayer(pp, true);
                    }
                }
            }
        }
    }

    public static bool IsAkujoRole(CustomRoles role) => role is CustomRoles.Akujo or CustomRoles.AkujoHonmei or CustomRoles.AkujoKeep;
}
