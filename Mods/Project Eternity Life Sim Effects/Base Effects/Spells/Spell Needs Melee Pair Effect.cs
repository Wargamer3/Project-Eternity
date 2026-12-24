using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell lasts only while its user wields two melee weapons, one in each hand, as a parry made with both. Added at the Spell Cast moment.
    public sealed class SpellNeedsMeleePairEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Needs Melee Pair";

        public SpellNeedsMeleePairEffect()
            : base(Name, false)
        {
        }

        public SpellNeedsMeleePairEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.LastingSpell.NeedsMeleePair = true;
            return "Needs two weapons";
        }

        protected override BaseEffect DoCopy()
        {
            SpellNeedsMeleePairEffect NewEffect = new SpellNeedsMeleePairEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
