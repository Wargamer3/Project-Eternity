using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell user makes a skill check as it shapes its next spell, against the standard DC of its level. The effects that shape the spell read the result with Shaping
    // Check Result. Added at the Spell Cast moment, with Spell Shapes Next Spell.
    public sealed class SpellRollsShapingCheckEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Rolls Shaping Check";

        private string _Skill = "Performance";
        private bool _ReturnsFocusOnFailure = true;

        public SpellRollsShapingCheckEffect()
            : base(Name, false)
        {
        }

        public SpellRollsShapingCheckEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Skill = BR.ReadString();
            _ReturnsFocusOnFailure = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Skill);
            BW.Write(_ReturnsFocusOnFailure);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            SpellOutcomeRules Outcome = Params.SpellCastContext.Outcome;
            Outcome.ShapingCheck = new ShapingCheck(_Skill, _ReturnsFocusOnFailure);
            return "Rolls " + _Skill;
        }

        protected override BaseEffect DoCopy()
        {
            SpellRollsShapingCheckEffect NewEffect = new SpellRollsShapingCheckEffect(Params);
            NewEffect._Skill = _Skill;
            NewEffect._ReturnsFocusOnFailure = _ReturnsFocusOnFailure;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellRollsShapingCheckEffect CopyEffect = (SpellRollsShapingCheckEffect)Copy;
            _Skill = CopyEffect._Skill;
            _ReturnsFocusOnFailure = CopyEffect._ReturnsFocusOnFailure;
        }

        #region Properties

        [Category("Check")]
        [Description("The skill rolled, by its path, such as Performance.")]
        [DefaultValue("Performance")]
        public string Skill
        {
            get
            {
                return _Skill;
            }

            set
            {
                _Skill = value;
            }
        }

        [Category("Check")]
        [Description("True when the spell user gets the Focus Point back after a failure.")]
        [DefaultValue(true)]
        public bool ReturnsFocusOnFailure
        {
            get
            {
                return _ReturnsFocusOnFailure;
            }

            set
            {
                _ReturnsFocusOnFailure = value;
            }
        }

        #endregion
    }
}
