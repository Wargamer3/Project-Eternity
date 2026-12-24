using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At the Would Take Damage moment, valid when the character uses Shield Block against the damage, once an earlier activation of the same skill did.
    public sealed class DamageBlockedByCharacterRequirement : LifeSimRequirement
    {
        public DamageBlockedByCharacterRequirement()
            : this(null)
        {
        }

        public DamageBlockedByCharacterRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Damage Blocked By Character", Params)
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
            return Params.DamageContext.Reactions.IsBlockedBy(Params.BattleContext.Self);
        }

        public override BaseSkillRequirement Copy()
        {
            DamageBlockedByCharacterRequirement NewRequirement = new DamageBlockedByCharacterRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
