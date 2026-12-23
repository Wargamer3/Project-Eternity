using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell stored an amount within limits, as wisps left to send.
    public sealed class SpellStoredDamageRequirement : LifeSimRequirement
    {
        private int _Minimum = 1;
        private int _Maximum = 0;

        public SpellStoredDamageRequirement()
            : this(null)
        {
        }

        public SpellStoredDamageRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Spell Stored Damage", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Minimum = BR.ReadInt32();
            _Maximum = BR.ReadInt32();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_Minimum);
            BW.Write(_Maximum);
        }

        public override bool CanActivatePassive()
        {
            int StoredDamage = Params.SpellCastContext.LastingSpell.StoredDamage;
            return StoredDamage >= _Minimum && (_Maximum == 0 || StoredDamage <= _Maximum);
        }

        public override BaseSkillRequirement Copy()
        {
            SpellStoredDamageRequirement NewRequirement = new SpellStoredDamageRequirement(Params);
            NewRequirement._Minimum = _Minimum;
            NewRequirement._Maximum = _Maximum;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            SpellStoredDamageRequirement CopyRequirement = (SpellStoredDamageRequirement)Copy;
            _Minimum = CopyRequirement._Minimum;
            _Maximum = CopyRequirement._Maximum;
        }

        #region Properties

        [Category("Stored Damage")]
        [Description("The least the spell stored.")]
        [DefaultValue(1)]
        public int Minimum
        {
            get
            {
                return _Minimum;
            }
            set
            {
                _Minimum = value;
            }
        }

        [Category("Stored Damage")]
        [Description("The most the spell stored. 0 for no limit.")]
        [DefaultValue(0)]
        public int Maximum
        {
            get
            {
                return _Maximum;
            }
            set
            {
                _Maximum = value;
            }
        }

        #endregion
    }
}
