using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The sheet of a stance: what it gives lasts as long as its user stays in the stance.
    public sealed class SpellLastsWithStanceEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Lasts With Stance";

        public SpellLastsWithStanceEffect()
            : base(Name, false)
        {
        }

        public SpellLastsWithStanceEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.LastingSpell.LastsWithStance = true;
            return "Ends with the stance";
        }

        protected override BaseEffect DoCopy()
        {
            SpellLastsWithStanceEffect NewEffect = new SpellLastsWithStanceEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
