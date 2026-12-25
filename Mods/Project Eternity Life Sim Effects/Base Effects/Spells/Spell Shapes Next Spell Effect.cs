using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The action shapes the next spell of its user, when that spell is the next thing it does: its skills for the Shapes Spell moment then add to it. Runs at the Spell Cast
    // moment.
    public sealed class SpellShapesNextSpellEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Shapes Next Spell";

        public SpellShapesNextSpellEffect()
            : base(Name, false)
        {
        }

        public SpellShapesNextSpellEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.Outcome.ShapesNextSpell = true;
            return "Shapes the next spell";
        }

        protected override BaseEffect DoCopy()
        {
            SpellShapesNextSpellEffect NewEffect = new SpellShapesNextSpellEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
