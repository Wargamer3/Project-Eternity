using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At the Would Take Damage moment, valid when the damage comes from a Strike that isn't magical, as that of a weapon without a rune.
    public sealed class IncomingDamageNonmagicalRequirement : LifeSimRequirement
    {
        public IncomingDamageNonmagicalRequirement()
            : this(null)
        {
        }

        public IncomingDamageNonmagicalRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Incoming Damage Nonmagical", Params)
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
            return Params.DamageContext.Kind == LifeSimDamageContext.DamageKinds.Strike && !Params.BattleContext.Roll.IsMagical;
        }

        public override BaseSkillRequirement Copy()
        {
            return new IncomingDamageNonmagicalRequirement(Params);
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
