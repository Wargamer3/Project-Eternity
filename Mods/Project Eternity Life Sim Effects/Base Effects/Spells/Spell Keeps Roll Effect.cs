using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Each creature the spell affects rolls a d20 as each of its turns starts, which it can use instead of the roll of one check until its next one (Life Sim Spell Uses
    // Kept Roll). The computer uses the good ones. The spell ends when a turn starts without the last one used. Added at the Spell Cast moment.
    public sealed class SpellKeepsRollEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Keeps Roll";

        private int _MaximumBonus = 2;

        public SpellKeepsRollEffect()
            : base(Name, false)
        {
        }

        public SpellKeepsRollEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _MaximumBonus = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_MaximumBonus);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            ActiveSpell LastingSpell = Params.SpellCastContext.LastingSpell;
            LastingSpell.KeptRoll = new SpellKeptRoll(_MaximumBonus);
            return "Keeps a roll";
        }

        protected override BaseEffect DoCopy()
        {
            SpellKeepsRollEffect NewEffect = new SpellKeepsRollEffect(Params);
            NewEffect._MaximumBonus = _MaximumBonus;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellKeepsRollEffect CopyEffect = (SpellKeepsRollEffect)Copy;
            _MaximumBonus = CopyEffect._MaximumBonus;
        }

        #region Properties

        [Category("Roll")]
        [Description("The most the status bonus of the check that uses the roll grows to: 0 the first time, 1 more each turn.")]
        [DefaultValue(2)]
        public int MaximumBonus
        {
            get
            {
                return _MaximumBonus;
            }

            set
            {
                _MaximumBonus = value;
            }
        }

        #endregion
    }
}
