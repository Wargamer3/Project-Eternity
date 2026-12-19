using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the Strike dealt damage.
    public sealed class StrikeDealtDamageRequirement : LifeSimRequirement
    {
        public StrikeDealtDamageRequirement()
            : this(null)
        {
        }

        public StrikeDealtDamageRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Strike Dealt Damage", Params)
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
            return Params.BattleContext.Roll.DamageDealt > 0;
        }

        public override BaseSkillRequirement Copy()
        {
            StrikeDealtDamageRequirement NewRequirement = new StrikeDealtDamageRequirement(Params);

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
