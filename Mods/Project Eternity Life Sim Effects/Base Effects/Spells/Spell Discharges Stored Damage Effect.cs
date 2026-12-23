using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell deals the damage it stored to a creature adjacent to the one it affects, which chooses it, then stores nothing (EncounterSpellDischarge). Runs at the
    // moments of the turn of the creature.
    public sealed class SpellDischargesStoredDamageEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Discharges Stored Damage";

        private string _DamageType = "Sonic";

        public SpellDischargesStoredDamageEffect()
            : base(Name, false)
        {
        }

        public SpellDischargesStoredDamageEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DamageType = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DamageType);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.Outcome.DischargedDamageType = _DamageType;
            return "Discharges " + _DamageType;
        }

        protected override BaseEffect DoCopy()
        {
            SpellDischargesStoredDamageEffect NewEffect = new SpellDischargesStoredDamageEffect(Params);
            NewEffect._DamageType = _DamageType;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellDischargesStoredDamageEffect CopyEffect = (SpellDischargesStoredDamageEffect)Copy;
            _DamageType = CopyEffect._DamageType;
        }

        #region Properties

        [Category("Damage")]
        [Description("Type of the damage.")]
        [DefaultValue("Sonic")]
        public string DamageType
        {
            get
            {
                return _DamageType;
            }
            set
            {
                _DamageType = value;
            }
        }

        #endregion
    }
}
