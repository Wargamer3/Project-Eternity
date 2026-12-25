using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // An attack of the battle form the spell gives deals another type of damage, as jaws that drip acid. Added at the Spell Cast or the Shapes Spell moment, once the form is
    // given.
    public sealed class SpellBattleFormAttackTypeEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Battle Form Attack Type";

        private string _DamageType = "Acid";
        private string _AttackName = "";

        public SpellBattleFormAttackTypeEffect()
            : base(Name, false)
        {
        }

        public SpellBattleFormAttackTypeEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DamageType = BR.ReadString();
            _AttackName = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DamageType);
            BW.Write(_AttackName);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            BattleForm Form = Params.SpellCastContext.LastingSpell.Form;
            if (Form == null)
            {
                return "No form";
            }

            foreach (SpellUnarmedAttack FormAttack in Form.ListAttack)
            {
                if (_AttackName.Length == 0 || FormAttack.Name == _AttackName)
                {
                    FormAttack.DamageType = _DamageType;
                    return FormAttack.Name + " deals " + _DamageType;
                }
            }

            return "No such attack";
        }

        protected override BaseEffect DoCopy()
        {
            SpellBattleFormAttackTypeEffect NewEffect = new SpellBattleFormAttackTypeEffect(Params);
            NewEffect._DamageType = _DamageType;
            NewEffect._AttackName = _AttackName;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellBattleFormAttackTypeEffect CopyEffect = (SpellBattleFormAttackTypeEffect)Copy;
            _DamageType = CopyEffect._DamageType;
            _AttackName = CopyEffect._AttackName;
        }

        #region Properties

        [Category("Battle Form")]
        [Description("The type of damage of the attack, such as Acid.")]
        [DefaultValue("Acid")]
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

        [Category("Battle Form")]
        [Description("Name of the attack. Empty for the first one of the form.")]
        [DefaultValue("")]
        public string AttackName
        {
            get
            {
                return _AttackName;
            }

            set
            {
                _AttackName = value;
            }
        }

        #endregion
    }
}
