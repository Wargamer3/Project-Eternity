using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell's damage is nonlethal, as for a spell with the nonlethal trait: a creature it brings to 0 Hit Points is knocked out instead of dying.
    public sealed class SpellNonlethalEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Nonlethal";

        public SpellNonlethalEffect()
            : base(Name, false)
        {
        }

        public SpellNonlethalEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.DealsNonlethalDamage = true;
            return Name;
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellNonlethalEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
