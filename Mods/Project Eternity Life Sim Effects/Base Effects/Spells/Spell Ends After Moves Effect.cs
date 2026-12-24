using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What the spell gives ends once the moves that are part of its cast are made (Spell Move), as a bonus to Speed or a resistance for those moves only. Added at the Spell Cast
    // moment with a duration.
    public sealed class SpellEndsAfterMovesEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Ends After Moves";

        public SpellEndsAfterMovesEffect()
            : base(Name, false)
        {
        }

        public SpellEndsAfterMovesEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.LastingSpell.EndsAfterMoves = true;

            return "Ends after the moves";
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellEndsAfterMovesEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
