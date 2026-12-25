using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The companion the spell affects can go as far as it wants from the master it lives by. Runs at the Spell Cast moment.
    public sealed class SpellFreesFromTetherEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Frees From Tether";

        public SpellFreesFromTetherEffect()
            : base(Name, false)
        {
        }

        public SpellFreesFromTetherEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.LastingSpell.FreesFromTether = true;
            return "No tether";
        }

        protected override BaseEffect DoCopy()
        {
            SpellFreesFromTetherEffect NewEffect = new SpellFreesFromTetherEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
