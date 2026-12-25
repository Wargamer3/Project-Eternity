using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The multiple attack penalty of the spell attack leaves out some of the attacks its user made last, as a ray that goes on from the blow that struck. Runs at the Spell
    // Cast moment.
    public sealed class SpellAttackIgnoresLastAttacksEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Attack Ignores Last Attacks";

        private int _Count = 1;

        public SpellAttackIgnoresLastAttacksEffect()
            : base(Name, false)
        {
        }

        public SpellAttackIgnoresLastAttacksEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Count = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Count);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.IgnoredAttacks = _Count;
            return "Ignores the last attacks";
        }

        protected override BaseEffect DoCopy()
        {
            SpellAttackIgnoresLastAttacksEffect NewEffect = new SpellAttackIgnoresLastAttacksEffect(Params);
            NewEffect._Count = _Count;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellAttackIgnoresLastAttacksEffect CopyEffect = (SpellAttackIgnoresLastAttacksEffect)Copy;
            _Count = CopyEffect._Count;
        }

        #region Properties

        [Category("Attack")]
        [Description("How many attacks it leaves out.")]
        [DefaultValue(1)]
        public int Count
        {
            get
            {
                return _Count;
            }

            set
            {
                _Count = value;
            }
        }

        #endregion
    }
}
