using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the opponent hears the character and understands its language.
    public sealed class OpponentUnderstandsCharacterRequirement : LifeSimRequirement
    {
        public OpponentUnderstandsCharacterRequirement()
            : this(null)
        {
        }

        public OpponentUnderstandsCharacterRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Understands Character", Params)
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
            // A cast is prepared without a target to know what it needs, before its user chooses one.
            if (Params.BattleContext.Opponent == null)
            {
                return false;
            }

            return SpokenLanguage.IsUnderstood(Params.BattleContext.Self, Params.BattleContext.Opponent);
        }

        public override BaseSkillRequirement Copy()
        {
            return new OpponentUnderstandsCharacterRequirement(Params);
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
