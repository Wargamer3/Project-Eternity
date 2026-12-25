using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell deals more damage or restores more Hit Points for each of its ranks, as magic that runs in the blood of its user: the first damage it deals at once, or the
    // damage of a type, which it deals even when the spell has none, and each healing. Runs at the Spell Cast or the Shapes Spell moment.
    public sealed class SpellRankBonusEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Rank Bonus";

        private bool _RaisesDamage = true;
        private string _DamageType = "";
        private bool _RaisesHealing = true;
        private int _BonusPerRank = 1;
        private int _Bonus = 0;

        public SpellRankBonusEffect()
            : base(Name, false)
        {
        }

        public SpellRankBonusEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _RaisesDamage = BR.ReadBoolean();
            _DamageType = BR.ReadString();
            _RaisesHealing = BR.ReadBoolean();
            _BonusPerRank = BR.ReadInt32();
            _Bonus = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_RaisesDamage);
            BW.Write(_DamageType);
            BW.Write(_RaisesHealing);
            BW.Write(_BonusPerRank);
            BW.Write(_Bonus);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            int RankBonus = _Bonus + _BonusPerRank * SpellCastContext.CastRank;
            if (_RaisesDamage)
            {
                RaiseDamage(SpellCastContext, RankBonus);
            }

            if (_RaisesHealing)
            {
                for (int H = 0; H < SpellCastContext.ListHealing.Count; H++)
                {
                    DamageExpression RaisedHealing = SpellCastContext.ListHealing[H];
                    RaisedHealing.Bonus += RankBonus;
                    SpellCastContext.ListHealing[H] = RaisedHealing;
                }
            }

            return "Bonus " + RankBonus;
        }

        private void RaiseDamage(LifeSimSpellCastContext SpellCastContext, int RankBonus)
        {
            foreach (DamagePacket SpellDamage in SpellCastContext.ListDamage)
            {
                if (SpellDamage.When != "Persistent" && (_DamageType.Length == 0 || SpellDamage.Type == _DamageType))
                {
                    SpellDamage.Flat += RankBonus;
                    return;
                }
            }

            if (_DamageType.Length > 0)
            {
                DamagePacket AddedDamage = new DamagePacket();
                AddedDamage.Type = _DamageType;
                AddedDamage.Flat = RankBonus;
                AddedDamage.When = "Hit";
                AddedDamage.Basic = true;
                AddedDamage.IsMagical = true;
                SpellCastContext.ListDamage.Add(AddedDamage);
            }
        }

        protected override BaseEffect DoCopy()
        {
            SpellRankBonusEffect NewEffect = new SpellRankBonusEffect(Params);
            NewEffect._RaisesDamage = _RaisesDamage;
            NewEffect._DamageType = _DamageType;
            NewEffect._RaisesHealing = _RaisesHealing;
            NewEffect._BonusPerRank = _BonusPerRank;
            NewEffect._Bonus = _Bonus;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellRankBonusEffect CopyEffect = (SpellRankBonusEffect)Copy;
            _RaisesDamage = CopyEffect._RaisesDamage;
            _DamageType = CopyEffect._DamageType;
            _RaisesHealing = CopyEffect._RaisesHealing;
            _BonusPerRank = CopyEffect._BonusPerRank;
            _Bonus = CopyEffect._Bonus;
        }

        #region Properties

        [Category("Bonus")]
        [Description("The damage of the spell has the bonus.")]
        [DefaultValue(true)]
        public bool RaisesDamage
        {
            get
            {
                return _RaisesDamage;
            }

            set
            {
                _RaisesDamage = value;
            }
        }

        [Category("Bonus")]
        [Description("The type of the damage that has the bonus, dealt even by a spell without any of it. Empty for the first damage of the spell, whatever its type.")]
        [DefaultValue("")]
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

        [Category("Bonus")]
        [Description("The healing of the spell has the bonus.")]
        [DefaultValue(true)]
        public bool RaisesHealing
        {
            get
            {
                return _RaisesHealing;
            }

            set
            {
                _RaisesHealing = value;
            }
        }

        [Category("Bonus")]
        [Description("The bonus for each rank of the spell.")]
        [DefaultValue(1)]
        public int BonusPerRank
        {
            get
            {
                return _BonusPerRank;
            }

            set
            {
                _BonusPerRank = value;
            }
        }

        [Category("Bonus")]
        [Description("Added to the bonus of the ranks.")]
        [DefaultValue(0)]
        public int Bonus
        {
            get
            {
                return _Bonus;
            }

            set
            {
                _Bonus = value;
            }
        }

        #endregion
    }
}
