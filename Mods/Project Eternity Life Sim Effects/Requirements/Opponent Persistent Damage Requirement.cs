using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the opponent takes persistent damage of one of the types, as one that bleeds.
    public sealed class OpponentPersistentDamageRequirement : LifeSimRequirement
    {
        private string _DamageTypes = "Bleed";
        private bool _Excluded = false;

        public OpponentPersistentDamageRequirement()
            : this(null)
        {
        }

        public OpponentPersistentDamageRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Persistent Damage", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DamageTypes = BR.ReadString();
            _Excluded = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_DamageTypes);
            BW.Write(_Excluded);
        }

        public override bool CanActivatePassive()
        {
            // A cast is prepared without a target to know what it needs, before its user chooses one.
            if (Params.BattleContext.Opponent == null)
            {
                return false;
            }

            bool TakesListedDamage = false;
            foreach (DamagePacket PersistentDamage in Params.BattleContext.Opponent.Combat.Persistent)
            {
                TakesListedDamage |= DamageTypeGroups.CoversAny(_DamageTypes, PersistentDamage.Type);
            }

            return TakesListedDamage != _Excluded;
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentPersistentDamageRequirement NewRequirement = new OpponentPersistentDamageRequirement(Params);
            NewRequirement._DamageTypes = _DamageTypes;
            NewRequirement._Excluded = _Excluded;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            OpponentPersistentDamageRequirement CopyRequirement = (OpponentPersistentDamageRequirement)Copy;
            _DamageTypes = CopyRequirement._DamageTypes;
            _Excluded = CopyRequirement._Excluded;
        }

        #region Properties

        [Category("Opponent")]
        [Description("The types of damage, separated by |, or All.")]
        [DefaultValue("Bleed")]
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

        [Category("Opponent")]
        [Description("True when the opponent must not be so.")]
        [DefaultValue(false)]
        public bool Excluded
        {
            get
            {
                return _Excluded;
            }
            set
            {
                _Excluded = value;
            }
        }

        #endregion
    }
}
