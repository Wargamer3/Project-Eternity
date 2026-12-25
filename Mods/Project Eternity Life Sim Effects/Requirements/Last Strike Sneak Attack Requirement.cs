using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the last action of the character made a Strike that dealt precision damage to an off-guard target.
    public sealed class LastStrikeSneakAttackRequirement : LifeSimRequirement
    {
        public LastStrikeSneakAttackRequirement()
            : this(null)
        {
        }

        public LastStrikeSneakAttackRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Last Strike Sneak Attack", Params)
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
            StrikeContext LastStrike = Params.SpellCastContext.LastingSpell.SourceCastableSpell.FollowedStrike;
            return LastStrike != null && LastStrike.Roll.OffGuard && LastStrike.Roll.PrecisionDamage > 0;
        }

        public override BaseSkillRequirement Copy()
        {
            LastStrikeSneakAttackRequirement NewRequirement = new LastStrikeSneakAttackRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
