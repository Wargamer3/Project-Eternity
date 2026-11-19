using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public abstract class SorcererStreetAutomaticTargetType : AutomaticSkillTargetType
    {
        public const string SelfTargetType = "Sorcerer Street Self";

        protected readonly SorcererStreetBattleParams Params;

        public SorcererStreetAutomaticTargetType(string TargetType, SorcererStreetBattleParams Params)
            : base(TargetType)
        {
            this.Params = Params;
        }
    }
}
