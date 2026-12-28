using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // True when a type of damage harms the opponent more than another one, by its resistances, weaknesses and immunities, as divine fire that burns the spirit instead.
    public sealed class OpponentHarmedMoreRequirement : LifeSimRequirement
    {
        private string _DamageType = "Spirit";
        private string _ThanDamageType = "Fire";
        private int _AverageDamage = 30;
        private bool _Excluded = false;

        public OpponentHarmedMoreRequirement()
            : this(null)
        {
        }

        public OpponentHarmedMoreRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Harmed More", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DamageType = BR.ReadString();
            _ThanDamageType = BR.ReadString();
            _AverageDamage = BR.ReadInt32();
            _Excluded = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_DamageType);
            BW.Write(_ThanDamageType);
            BW.Write(_AverageDamage);
            BW.Write(_Excluded);
        }

        public override bool CanActivatePassive()
        {
            // A cast is prepared without a target to know what it needs, before its user chooses one.
            if (Params.BattleContext.Opponent == null)
            {
                return false;
            }

            PlayerCharacter Opponent = Params.BattleContext.Opponent;
            int Damage = LifeSimCombatOperations.GetDamageAfterResistance(Opponent, _DamageType, _AverageDamage);
            int OtherDamage = LifeSimCombatOperations.GetDamageAfterResistance(Opponent, _ThanDamageType, _AverageDamage);
            return (Damage > OtherDamage) != _Excluded;
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentHarmedMoreRequirement NewRequirement = new OpponentHarmedMoreRequirement(Params);
            NewRequirement._DamageType = _DamageType;
            NewRequirement._ThanDamageType = _ThanDamageType;
            NewRequirement._AverageDamage = _AverageDamage;
            NewRequirement._Excluded = _Excluded;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            OpponentHarmedMoreRequirement CopyRequirement = (OpponentHarmedMoreRequirement)Copy;
            _DamageType = CopyRequirement._DamageType;
            _ThanDamageType = CopyRequirement._ThanDamageType;
            _AverageDamage = CopyRequirement._AverageDamage;
            _Excluded = CopyRequirement._Excluded;
        }

        #region Properties

        [Category("Damage")]
        [Description("The type of damage.")]
        [DefaultValue("Spirit")]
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

        [Category("Damage")]
        [Description("The other type of damage.")]
        [DefaultValue("Fire")]
        public string ThanDamageType
        {
            get
            {
                return _ThanDamageType;
            }

            set
            {
                _ThanDamageType = value;
            }
        }

        [Category("Damage")]
        [Description("The damage both types are compared with, about what the spell deals.")]
        [DefaultValue(30)]
        public int AverageDamage
        {
            get
            {
                return _AverageDamage;
            }

            set
            {
                _AverageDamage = value;
            }
        }

        [Category("Damage")]
        [Description("True when it must not harm the opponent more.")]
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
