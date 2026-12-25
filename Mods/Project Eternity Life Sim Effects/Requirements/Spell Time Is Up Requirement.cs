using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At the Spell End moment, valid when the spell lasted as long as it could, instead of being dismissed or ended by something else.
    public sealed class SpellTimeIsUpRequirement : LifeSimRequirement
    {
        public SpellTimeIsUpRequirement()
            : this(null)
        {
        }

        public SpellTimeIsUpRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Spell Time Is Up", Params)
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
            return Params.SpellCastContext.LastingSpell.RoundsLeft <= 0;
        }

        public override BaseSkillRequirement Copy()
        {
            SpellTimeIsUpRequirement NewRequirement = new SpellTimeIsUpRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
