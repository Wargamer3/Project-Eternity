using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell being cast deals more damage, whatever its rank, as a fire spell in a place full of fire. Goes with the Casts A Spell moment.
    public sealed class TriggeringSpellFlatDamageBonusEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Triggering Spell Flat Damage Bonus";

        private int _Bonus = 2;
        private int _BonusPerHeighten = 0;

        public TriggeringSpellFlatDamageBonusEffect()
            : base(Name, false)
        {
        }

        public TriggeringSpellFlatDamageBonusEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Bonus = BR.ReadInt32();
            _BonusPerHeighten = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Bonus);
            BW.Write(_BonusPerHeighten);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            TriggeringSpell EmpoweredSpell = Params.SpellCastContext.Trigger.Spell;
            EmpoweredSpell.DamageBonus += _Bonus + _BonusPerHeighten * Params.SpellCastContext.HeightenSteps;
            return "Damage bonus " + EmpoweredSpell.DamageBonus;
        }

        protected override BaseEffect DoCopy()
        {
            TriggeringSpellFlatDamageBonusEffect NewEffect = new TriggeringSpellFlatDamageBonusEffect(Params);
            NewEffect._Bonus = _Bonus;
            NewEffect._BonusPerHeighten = _BonusPerHeighten;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            TriggeringSpellFlatDamageBonusEffect CopyEffect = (TriggeringSpellFlatDamageBonusEffect)Copy;
            _Bonus = CopyEffect._Bonus;
            _BonusPerHeighten = CopyEffect._BonusPerHeighten;
        }

        #region Properties

        [Category("Damage")]
        [Description("The damage added.")]
        [DefaultValue(2)]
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

        [Category("Damage")]
        [Description("The damage added for each step this spell is heightened.")]
        [DefaultValue(0)]
        public int BonusPerHeighten
        {
            get
            {
                return _BonusPerHeighten;
            }

            set
            {
                _BonusPerHeighten = value;
            }
        }

        #endregion
    }
}
