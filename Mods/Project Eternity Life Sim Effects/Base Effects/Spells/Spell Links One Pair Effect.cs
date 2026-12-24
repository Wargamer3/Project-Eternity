using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A creature is part of only one such spell at a time, as its user or its target: the new cast ends the others.
    public sealed class SpellLinksOnePairEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Links One Pair";

        public SpellLinksOnePairEffect()
            : base(Name, false)
        {
        }

        public SpellLinksOnePairEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.LastingSpell.LinksOnePair = true;
            return "Links one pair";
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellLinksOnePairEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
