using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when something the opponent can Escape from holds it: a creature that grabbed it, or a condition with an Escape DC.
    public sealed class OpponentCanEscapeRequirement : LifeSimRequirement
    {
        public OpponentCanEscapeRequirement()
            : this(null)
        {
        }

        public OpponentCanEscapeRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Can Escape", Params)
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
            return Opponent != null && EscapeRules.IsHeld(Opponent);
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentCanEscapeRequirement NewRequirement = new OpponentCanEscapeRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
