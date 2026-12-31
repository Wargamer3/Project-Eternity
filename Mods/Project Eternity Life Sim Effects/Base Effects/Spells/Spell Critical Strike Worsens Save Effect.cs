using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A creature a Strike of the spell hits critically gets a result one degree worse on its save against what the spell does (Spell Strike Save), as a blow at a vital
    // organ. Runs at the Spell Cast moment.
    public sealed class SpellCriticalStrikeWorsensSaveEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Critical Strike Worsens Save";

        public SpellCriticalStrikeWorsensSaveEffect()
            : base(Name, false)
        {
        }

        public SpellCriticalStrikeWorsensSaveEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.Outcome.WorsensSaveAfterCriticalStrike = true;
            return "Worse save after a critical hit";
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellCriticalStrikeWorsensSaveEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
