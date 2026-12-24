using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The line of the spell ends at the point or the creature it is aimed at when that is closer than its length, as a line of up to 120 feet. Runs at the Spell Cast moment.
    public sealed class SpellAreaEndsAtPointEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Area Ends At Point";

        public SpellAreaEndsAtPointEffect()
            : base(Name, false)
        {
        }

        public SpellAreaEndsAtPointEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.AreaEndsAtPoint = true;
            return "Area ends where it is aimed";
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellAreaEndsAtPointEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
