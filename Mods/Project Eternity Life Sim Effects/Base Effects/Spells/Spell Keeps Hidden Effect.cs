using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell or the action leaves its user as hidden and undetected as it is. Runs at the Spell Cast moment.
    public sealed class SpellKeepsHiddenEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Keeps Hidden";

        public SpellKeepsHiddenEffect()
            : base(Name, false)
        {
        }

        public SpellKeepsHiddenEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.KeepsUserHidden = true;
            return "Keeps hidden";
        }

        protected override BaseEffect DoCopy()
        {
            SpellKeepsHiddenEffect NewEffect = new SpellKeepsHiddenEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
