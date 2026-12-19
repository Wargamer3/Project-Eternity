using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Sets the defense of the moment it runs at, such as a Fortitude save for the creatures starting their turn in a zone of a spell cast with a Reflex save.
    public sealed class SpellDefenseEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Defense";

        private Spell.Defenses _Defense = Spell.Defenses.None;

        public SpellDefenseEffect()
            : base(Name, false)
        {
        }

        public SpellDefenseEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Defense = (Spell.Defenses)BR.ReadByte();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write((byte)_Defense);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.Defense = _Defense;
            return _Defense.ToString();
        }

        protected override BaseEffect DoCopy()
        {
            SpellDefenseEffect NewEffect = new SpellDefenseEffect(Params);
            NewEffect._Defense = _Defense;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellDefenseEffect CopyEffect = (SpellDefenseEffect)Copy;
            _Defense = CopyEffect._Defense;
        }

        #region Properties

        [Category("Spell")]
        [Description("What the creature defends with at this moment: a save, its Armor Class against a spell attack, or None for an effect without a roll.")]
        [DefaultValue(Spell.Defenses.None)]
        public Spell.Defenses Defense
        {
            get
            {
                return _Defense;
            }
            set
            {
                _Defense = value;
            }
        }

        #endregion
    }
}
