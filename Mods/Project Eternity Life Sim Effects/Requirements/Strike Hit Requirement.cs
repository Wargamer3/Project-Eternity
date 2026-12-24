using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the Strike hits, critically or not.
    public sealed class StrikeHitRequirement : LifeSimRequirement
    {
        public StrikeHitRequirement()
            : this(null)
        {
        }

        public StrikeHitRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Strike Hit", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
        }

        protected override void DoSave(BinaryWriter BW)
        {
        }

        public override bool CanActivatePassive()
        {
            return Params.BattleContext.Roll.Hit;
        }

        public override BaseSkillRequirement Copy()
        {
            StrikeHitRequirement NewRequirement = new StrikeHitRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
