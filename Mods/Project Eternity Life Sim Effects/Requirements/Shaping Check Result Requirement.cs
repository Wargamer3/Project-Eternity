using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the check of the action that shapes the spell had one of the results. Read at the Shapes Spell moment.
    public sealed class ShapingCheckResultRequirement : LifeSimRequirement
    {
        private string _Results = "Success";

        public ShapingCheckResultRequirement()
            : this(null)
        {
        }

        public ShapingCheckResultRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Shaping Check Result", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Results = BR.ReadString();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_Results);
        }

        public override bool CanActivatePassive()
        {
            CastableSpell ShapingAction = Params.SpellCastContext.LastingSpell.SourceCastableSpell.Opening.Spellshape;
            return ShapingAction != null && FightRoll.ConditionMatches(_Results, ShapingAction.ShapingDegree);
        }

        public override BaseSkillRequirement Copy()
        {
            ShapingCheckResultRequirement NewRequirement = new ShapingCheckResultRequirement(Params);
            NewRequirement._Results = _Results;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            ShapingCheckResultRequirement CopyRequirement = (ShapingCheckResultRequirement)Copy;
            _Results = CopyRequirement._Results;
        }

        #region Properties

        [Category("Check")]
        [Description("The results, as Success, CriticalSuccess, FailureOnly or Failure for both failures, separated by |.")]
        [DefaultValue("Success")]
        public string Results
        {
            get
            {
                return _Results;
            }

            set
            {
                _Results = value;
            }
        }

        #endregion
    }
}
