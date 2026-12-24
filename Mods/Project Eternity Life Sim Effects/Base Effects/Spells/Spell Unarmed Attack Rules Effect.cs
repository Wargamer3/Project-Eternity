using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Changes how an attack the spell gives is used, as a rope the spell lashes at its user's foes. Runs at the Spell Cast moment, after the effect that gives the attack.
    public sealed class SpellUnarmedAttackRulesEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Unarmed Attack Rules";

        private string _AttackName = "";
        private bool _IsSpellAttack = false;
        private bool _StrikesOnlyWithSpell = false;
        private bool _IsLostOnFailedTrip = false;

        public SpellUnarmedAttackRulesEffect()
            : base(Name, false)
        {
        }

        public SpellUnarmedAttackRulesEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _AttackName = BR.ReadString();
            _IsSpellAttack = BR.ReadBoolean();
            _StrikesOnlyWithSpell = BR.ReadBoolean();
            _IsLostOnFailedTrip = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_AttackName);
            BW.Write(_IsSpellAttack);
            BW.Write(_StrikesOnlyWithSpell);
            BW.Write(_IsLostOnFailedTrip);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            foreach (GivenUnarmedAttack GivenAttack in Params.SpellCastContext.LastingSpell.ListUnarmedAttack)
            {
                if (GivenAttack.Rules.Name == _AttackName)
                {
                    GivenAttack.Rules.IsSpellAttack = _IsSpellAttack;
                    GivenAttack.Rules.StrikesOnlyWithSpell = _StrikesOnlyWithSpell;
                    GivenAttack.Rules.IsLostOnFailedTrip = _IsLostOnFailedTrip;
                }
            }

            return _AttackName;
        }

        protected override BaseEffect DoCopy()
        {
            SpellUnarmedAttackRulesEffect NewEffect = new SpellUnarmedAttackRulesEffect(Params);
            NewEffect._AttackName = _AttackName;
            NewEffect._IsSpellAttack = _IsSpellAttack;
            NewEffect._StrikesOnlyWithSpell = _StrikesOnlyWithSpell;
            NewEffect._IsLostOnFailedTrip = _IsLostOnFailedTrip;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellUnarmedAttackRulesEffect CopyEffect = (SpellUnarmedAttackRulesEffect)Copy;
            _AttackName = CopyEffect._AttackName;
            _IsSpellAttack = CopyEffect._IsSpellAttack;
            _StrikesOnlyWithSpell = CopyEffect._StrikesOnlyWithSpell;
            _IsLostOnFailedTrip = CopyEffect._IsLostOnFailedTrip;
        }

        #region Properties

        [Category("Attack")]
        [Description("Name of the attack, as its Spell Unarmed Attack effect names it.")]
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

        [Category("Attack")]
        [Description("True when its Strikes are spell attacks: rolled with the spell attack modifier, without an attribute on their damage.")]
        [DefaultValue(false)]
        public bool IsSpellAttack
        {
            get
            {
                return _IsSpellAttack;
            }
            set
            {
                _IsSpellAttack = value;
            }
        }

        [Category("Use")]
        [Description("True when its creature Strikes with it only as part of the spell (Spell Strike), but can still Trip and make its Strike reactions with it.")]
        [DefaultValue(false)]
        public bool StrikesOnlyWithSpell
        {
            get
            {
                return _StrikesOnlyWithSpell;
            }
            set
            {
                _StrikesOnlyWithSpell = value;
            }
        }

        [Category("Use")]
        [Description("True when a critical failure to Trip with it keeps its creature from using it until the start of its next turn, instead of making it fall.")]
        [DefaultValue(false)]
        public bool IsLostOnFailedTrip
        {
            get
            {
                return _IsLostOnFailedTrip;
            }
            set
            {
                _IsLostOnFailedTrip = value;
            }
        }

        #endregion
    }
}
