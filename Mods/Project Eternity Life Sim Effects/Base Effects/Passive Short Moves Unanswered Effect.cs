using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moves of the character of half its Speed or less trigger no reaction, whether it Strides, swims, climbs or flies. Runs at the Refresh Passive Bonuses moment.
    public sealed class PassiveShortMovesUnansweredEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Short Moves Unanswered";

        public PassiveShortMovesUnansweredEffect()
            : base(Name, false)
        {
        }

        public PassiveShortMovesUnansweredEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
        }

        protected override void Save(BinaryWriter BW)
        {
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.BattleContext.Self.Combat.MovesShortWithoutOpening = true;
            return "Short moves unanswered";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveShortMovesUnansweredEffect NewEffect = new PassiveShortMovesUnansweredEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
