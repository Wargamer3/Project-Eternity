using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell attempts to counteract each teleportation that would move a creature it affects or, with a zone, that would take a creature into its zone or out of it.
    // Added at the Spell Cast moment.
    public sealed class SpellBarsTeleportsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Bars Teleports";

        private bool _BarsSummonings = false;

        public SpellBarsTeleportsEffect()
            : base(Name, false)
        {
        }

        public SpellBarsTeleportsEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _BarsSummonings = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_BarsSummonings);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            ActiveSpell LastingSpell = Params.SpellCastContext.LastingSpell;
            LastingSpell.BarsTeleports = true;
            LastingSpell.BarsSummonings = _BarsSummonings;
            return "Bars teleportations";
        }

        protected override BaseEffect DoCopy()
        {
            SpellBarsTeleportsEffect NewEffect = new SpellBarsTeleportsEffect(Params);
            NewEffect._BarsSummonings = _BarsSummonings;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellBarsTeleportsEffect CopyEffect = (SpellBarsTeleportsEffect)Copy;
            _BarsSummonings = CopyEffect._BarsSummonings;
        }

        #region Properties

        [Category("Counteract")]
        [Description("True when the zone also attempts to counteract the summoning of a creature inside.")]
        [DefaultValue(false)]
        public bool BarsSummonings
        {
            get
            {
                return _BarsSummonings;
            }

            set
            {
                _BarsSummonings = value;
            }
        }

        #endregion
    }
}
