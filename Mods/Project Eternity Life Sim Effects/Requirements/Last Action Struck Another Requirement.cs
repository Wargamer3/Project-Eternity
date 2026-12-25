using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the last Strike its user made, for what comes right after it, was made against another creature than the opponent, as energy that goes on from the one it
    // struck.
    public sealed class LastActionStruckAnotherRequirement : LifeSimRequirement
    {
        public LastActionStruckAnotherRequirement()
            : this(null)
        {
        }

        public LastActionStruckAnotherRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Last Action Struck Another", Params)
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
            StrikeContext FollowedStrike = Params.SpellCastContext.LastingSpell.SourceCastableSpell.FollowedStrike;
            return FollowedStrike != null && FollowedStrike.Target != Params.BattleContext.Opponent;
        }

        public override BaseSkillRequirement Copy()
        {
            LastActionStruckAnotherRequirement NewRequirement = new LastActionStruckAnotherRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
