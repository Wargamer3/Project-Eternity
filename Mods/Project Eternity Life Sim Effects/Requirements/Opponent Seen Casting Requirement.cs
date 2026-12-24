using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the character has seen the opponent Cast a Spell.
    public sealed class OpponentSeenCastingRequirement : LifeSimRequirement
    {
        public OpponentSeenCastingRequirement()
            : this(null)
        {
        }

        public OpponentSeenCastingRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Seen Casting", Params)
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
            PlayerCharacter Opponent = Params.BattleContext.Opponent;
            return Opponent != null && Opponent.Combat.WasSeenCasting(Params.BattleContext.Self);
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentSeenCastingRequirement NewRequirement = new OpponentSeenCastingRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
