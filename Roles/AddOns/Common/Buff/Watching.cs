using System.Collections.Generic;
using TownOfHost.Roles.Core;
using UnityEngine;
using static TownOfHost.Options;

namespace TownOfHost.Roles.AddOns.Common
{
    public class Watching : IAddon
    {
        public int Id => 18100;
        public CustomRoles Role => CustomRoles.Watching;
        public AddonType Type => AddonType.Buff;
        public Color RoleColor => UtilsRoleText.GetRoleColor(CustomRoles.Watching);
        public string RoleMark => "∑";
        public string Command => "wat";
        public From From => From.TOR_GM_Edition;
        public List<byte> PlayerIdList { get; set; }

        public void SetupCustomOption()
        {
            SetupRoleOptions(Id, TabGroup.Addons, CustomRoles.Watching, fromtext: "<color=#000000>From:</color><color=#ff0000>TOR GM Edition</color></size>");
            AddOnsAssignData.Create(Id + 10, CustomRoles.Watching, true, true, true, true);
        }
    }
}