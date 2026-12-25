using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the Strike dealt precision damage, as a sneak attack.
    public sealed class StrikeDealtPrecisionDamageRequirement : LifeSimRequirement
    {
        public StrikeDealtPrecisionDamageRequirement()
            : this(null)
        {
        }

        public StrikeDealtPrecisionDamageRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Strike Dealt Precision Damage", Params)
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
            return Params.BattleContext.Roll.DamageDealt > 0 && Params.BattleContext.Roll.PrecisionDamage > 0;
        }

        public override BaseSkillRequirement Copy()
        {
            StrikeDealtPrecisionDamageRequirement NewRequirement = new StrikeDealtPrecisionDamageRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
