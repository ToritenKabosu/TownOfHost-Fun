namespace TownOfHost
{
    /// <summary>
    /// リセッターのリセットの影響を受ける役職に付ける。<br/>
    /// リセット時の処理には<seealso cref="OnReset(PlayerControl)"/>を使用する。
    /// </summary>
    public interface IResetterAid
    {
        /// <summary>
        /// リセット時の処理
        /// </summary>
        /// <param name="target">リセットのターゲット</param>
        public void OnReset(PlayerControl target);


        // リセット可能な役職一覧
        public enum CanResetRoles
        {
            None = 0,
            Arsonist,
            PlagueDoctor,
            CurseMaker,
            Puppeteer,
            Witch,
            ConnectSaver,
            Paparazzi,
            Ozwald
        }
        public static CanResetRoles ConvertResetRoles(CustomRoles role)
            => role switch
            {
                CustomRoles.Arsonist => CanResetRoles.Arsonist,
                CustomRoles.PlagueDoctor => CanResetRoles.PlagueDoctor,
                CustomRoles.CurseMaker => CanResetRoles.CurseMaker,
                CustomRoles.Puppeteer => CanResetRoles.Puppeteer,
                CustomRoles.Witch => CanResetRoles.Witch,
                CustomRoles.ConnectSaver => CanResetRoles.ConnectSaver,
                CustomRoles.Paparazzi => CanResetRoles.Paparazzi,
                CustomRoles.Ozwald => CanResetRoles.Ozwald,
                _ => CanResetRoles.Arsonist
            };
    }
}