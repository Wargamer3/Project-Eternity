using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell helps the creature against one persistent damage, the worst it takes among the types: the damage ends, or the creature attempts a flat check against it at once.
    public sealed class SpellPersistentRecoveryEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Persistent Recovery";

        private string _When = "Always";
        private string _DamageTypes = "All";
        private int _DifficultyClass = 0;
        private bool _DealsDamage = false;

        public SpellPersistentRecoveryEffect()
            : base(Name, false)
        {
        }

        public SpellPersistentRecoveryEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _When = BR.ReadString();
            _DamageTypes = BR.ReadString();
            _DifficultyClass = BR.ReadInt32();
            _DealsDamage = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_When);
            BW.Write(_DamageTypes);
            BW.Write(_DifficultyClass);
            BW.Write(_DealsDamage);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.Outcome.ListPersistentRecovery.Add(new SpellPersistentRecovery(_When, _DamageTypes, _DifficultyClass, _DealsDamage));
            return "Recovers from persistent " + _DamageTypes;
        }

        protected override BaseEffect DoCopy()
        {
            SpellPersistentRecoveryEffect NewEffect = new SpellPersistentRecoveryEffect(Params);
            NewEffect._When = _When;
            NewEffect._DamageTypes = _DamageTypes;
            NewEffect._DifficultyClass = _DifficultyClass;
            NewEffect._DealsDamage = _DealsDamage;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellPersistentRecoveryEffect CopyEffect = (SpellPersistentRecoveryEffect)Copy;
            _When = CopyEffect._When;
            _DamageTypes = CopyEffect._DamageTypes;
            _DifficultyClass = CopyEffect._DifficultyClass;
            _DealsDamage = CopyEffect._DealsDamage;
        }

        #region Properties

        [Category("Result")]
        [Description("The degree of the result it needs, or several separated by |. Always for a spell without a save or an attack.")]
        [DefaultValue("Always")]
        public string When
        {
            get
            {
                return _When;
            }
            set
            {
                _When = value;
            }
        }

        [Category("Persistent Damage")]
        [Description("The types of damage, separated by |, or All.")]
        [DefaultValue("All")]
        public string DamageTypes
        {
            get
            {
                return _DamageTypes;
            }
            set
            {
                _DamageTypes = value;
            }
        }

        [Category("Persistent Damage")]
        [Description("The DC of the flat check, 10 for effective help. 0 when the damage ends without a check.")]
        [DefaultValue(0)]
        public int DifficultyClass
        {
            get
            {
                return _DifficultyClass;
            }
            set
            {
                _DifficultyClass = value;
            }
        }

        [Category("Persistent Damage")]
        [Description("True when the damage is dealt once more first.")]
        [DefaultValue(false)]
        public bool DealsDamage
        {
            get
            {
                return _DealsDamage;
            }
            set
            {
                _DealsDamage = value;
            }
        }

        #endregion
    }
}
