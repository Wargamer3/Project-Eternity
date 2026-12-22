using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A dying creature the spell reaches loses the dying condition and stays unconscious at 0 Hit Points. Added at the Spell Cast moment.
    public sealed class SpellStabilizesEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Stabilizes";

        public SpellStabilizesEffect()
            : base(Name, false)
        {
        }

        public SpellStabilizesEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.Outcome.Stabilizes = true;

            return "Stabilizes";
        }

        protected override BaseEffect DoCopy()
        {
            SpellStabilizesEffect NewEffect = new SpellStabilizesEffect(Params);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
