using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public abstract class LifeSimAutomaticTargetType : AutomaticSkillTargetType
    {
        public const string SelfTargetName = "Life Sim Self";

        protected readonly LifeSimCharacterParams Params;

        public LifeSimAutomaticTargetType(string TargetType, LifeSimCharacterParams Params)
            : base(TargetType)
        {
            this.Params = Params;
        }
    }
}
