using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A spell a Strike delivers fills its area, around the creature struck or toward it, instead of reaching that creature alone. Runs at the Shapes Spell moment, before Life
    // Sim Spell Delivered By Strike.
    public sealed class SpellStrikeKeepsAreaEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Strike Keeps Area";

        public SpellStrikeKeepsAreaEffect()
            : base(Name, false)
        {
        }

        public SpellStrikeKeepsAreaEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.StrikeDelivery.KeepsArea = true;
            return "Keeps its area";
        }

        protected override BaseEffect DoCopy()
        {
            SpellStrikeKeepsAreaEffect NewEffect = new SpellStrikeKeepsAreaEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
