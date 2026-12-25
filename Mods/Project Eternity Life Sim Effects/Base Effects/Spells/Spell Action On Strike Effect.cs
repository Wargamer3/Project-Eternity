using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Once the Strikes that deliver the spell are over, its user goes on with another action on each creature they struck, at the rank of the spell. Runs at the Shapes Spell
    // moment.
    public sealed class SpellActionOnStrikeEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Action On Strike";

        private string _ActionPath = "";
        private string _When = "Always";
        private bool _TakesSpellDamageType = false;
        private bool _TakesStrikeDamageType = false;

        public SpellActionOnStrikeEffect()
            : base(Name, false)
        {
        }

        public SpellActionOnStrikeEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ActionPath = BR.ReadString();
            _When = BR.ReadString();
            _TakesSpellDamageType = BR.ReadBoolean();
            _TakesStrikeDamageType = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_ActionPath);
            BW.Write(_When);
            BW.Write(_TakesSpellDamageType);
            BW.Write(_TakesStrikeDamageType);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.ListFollowUp.Add(new SpellStrikeActionFollowUp(_ActionPath, _When, _TakesSpellDamageType, _TakesStrikeDamageType));
            return "Goes on with an action";
        }

        protected override BaseEffect DoCopy()
        {
            SpellActionOnStrikeEffect NewEffect = new SpellActionOnStrikeEffect(Params);
            NewEffect._ActionPath = _ActionPath;
            NewEffect._When = _When;
            NewEffect._TakesSpellDamageType = _TakesSpellDamageType;
            NewEffect._TakesStrikeDamageType = _TakesStrikeDamageType;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellActionOnStrikeEffect CopyEffect = (SpellActionOnStrikeEffect)Copy;
            _ActionPath = CopyEffect._ActionPath;
            _When = CopyEffect._When;
            _TakesSpellDamageType = CopyEffect._TakesSpellDamageType;
            _TakesStrikeDamageType = CopyEffect._TakesStrikeDamageType;
        }

        #region Properties

        [Category("Action")]
        [Description("The path of the action under Life Sim/Spells.")]
        [DefaultValue("")]
        public string ActionPath
        {
            get
            {
                return _ActionPath;
            }

            set
            {
                _ActionPath = value;
            }
        }

        [Category("Action")]
        [Description("The degree of the Strike that calls for the action: Success, Critical, Hit for both, Failure, or Always.")]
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

        [Category("Action")]
        [Description("The option of the action is the type of damage of the spell, such as Fire.")]
        [DefaultValue(false)]
        public bool TakesSpellDamageType
        {
            get
            {
                return _TakesSpellDamageType;
            }

            set
            {
                _TakesSpellDamageType = value;
            }
        }

        [Category("Action")]
        [Description("The option of the action is the type of damage of the Strike, such as Slashing.")]
        [DefaultValue(false)]
        public bool TakesStrikeDamageType
        {
            get
            {
                return _TakesStrikeDamageType;
            }

            set
            {
                _TakesStrikeDamageType = value;
            }
        }

        #endregion
    }
}
