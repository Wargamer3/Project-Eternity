using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The creatures the Strikes of the spell hit save against what it does, instead of taking it by the degree of the Strike. Runs at the Spell Cast moment.
    public sealed class SpellStrikeSaveEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Strike Save";

        public SpellStrikeSaveEffect()
            : base(Name, false)
        {
        }

        public SpellStrikeSaveEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.SavesAfterStrike = true;
            return "Save after the Strike";
        }

        protected override BaseEffect DoCopy()
        {
            SpellStrikeSaveEffect NewEffect = new SpellStrikeSaveEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
