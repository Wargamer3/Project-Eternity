using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The user of the spell rolls its counteract check twice and takes the better result, a fortune effect.
    public sealed class SpellCounteractsWithFortuneEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Counteracts With Fortune";

        public SpellCounteractsWithFortuneEffect()
            : base(Name, false)
        {
        }

        public SpellCounteractsWithFortuneEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.Counteract.RollsTwice = true;
            return "Counteracts with fortune";
        }

        protected override BaseEffect DoCopy()
        {
            SpellCounteractsWithFortuneEffect NewEffect = new SpellCounteractsWithFortuneEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
