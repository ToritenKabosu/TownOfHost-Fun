namespace TownOfHost
{
    /*
    #region メデューサ/Medusa
    public sealed class MedusaPetrifiedPlayer : CustomNetPlayer
    {
        public MedusaPetrifiedPlayer(Vector2 pos)
        {
            var outfit = UtilsF.CreateEmptyPlayerOutfit();
            outfit.ColorId = 16;
            CreateNetPlayerAndTeleport(pos, outfit, CNPTypes.Player);
        }

        public override void OnStartMeeting()
        {
            // 消す
            SnapToNetPlayer(VectorHelper.offMap_);
            _ = new LateTask(() => DespawnObject(), 0.8f, "CNP_MedusaPetrifiedPlayer_Despawn");
        }
    }
    #endregion
    #region シグナル/Signal
    public sealed class SignalSensorObject : CustomNetPlayer
    {
        public SignalSensorObject(Vector2 pos)
        {
            var outfit = UtilsF.CreateEmptyPlayerOutfit();
            outfit.ColorId = 0;
            outfit.PlayerName = $"<color={UtilsRoleText.GetRoleColorCode(CustomRoles.Signal)}>" + "SignalSensorObjectName".GetString() + "</color>";
            CreateNetPlayerAndTeleport(pos, outfit, CNPTypes.Object);
        }

        public override void OnStartMeeting()
        {
            // 消す
            SnapToNetPlayer(VectorHelper.offMap_);
            _ = new LateTask(() => DespawnObject(), 0.8f, "CNP_SignalSensorObject_Despawn");
        }
    }
    #endregion*/
}
