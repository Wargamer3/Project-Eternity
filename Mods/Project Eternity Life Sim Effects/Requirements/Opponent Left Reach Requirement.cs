using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the move the trigger is about took the opponent out of the melee reach of the character. Read at the Opponent Moved moment.
    public sealed class OpponentLeftReachRequirement : LifeSimRequirement
    {
        public OpponentLeftReachRequirement()
            : this(null)
        {
        }

        public OpponentLeftReachRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Left Reach", Params)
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
            PlayerCharacter Self = Params.BattleContext.Self;
            PlayerCharacter Opponent = Params.BattleContext.Opponent;
            float ReachUnits = OverworldEncounter.GetReachUnits(Self, Opponent, MeleeReach.GetFeet(Self));
            return Params.SpellCastContext.Trigger.Move.StartedWithin(Self, ReachUnits) && CombatFrame.Distance(Self, Opponent) > ReachUnits;
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentLeftReachRequirement NewRequirement = new OpponentLeftReachRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
