using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The save that triggered the reaction gains a circumstance bonus when the check of the reaction has one of these results. Runs at the Spell Cast moment, once for each
    // result that gives another bonus.
    public sealed class SpellAidsTriggeringSaveEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Aids Triggering Save";

        private string _When = "Success";
        private int _CircumstanceBonus = 1;

        public SpellAidsTriggeringSaveEffect()
            : base(Name, false)
        {
        }

        public SpellAidsTriggeringSaveEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _When = BR.ReadString();
            _CircumstanceBonus = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_When);
            BW.Write(_CircumstanceBonus);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.Outcome.ListSaveAid.Add(new SaveAid(Params.SaveContext.UsedReaction, _When, _CircumstanceBonus));
            return "Aids the save";
        }

        protected override BaseEffect DoCopy()
        {
            SpellAidsTriggeringSaveEffect NewEffect = new SpellAidsTriggeringSaveEffect(Params);
            NewEffect._When = _When;
            NewEffect._CircumstanceBonus = _CircumstanceBonus;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellAidsTriggeringSaveEffect CopyEffect = (SpellAidsTriggeringSaveEffect)Copy;
            _When = CopyEffect._When;
            _CircumstanceBonus = CopyEffect._CircumstanceBonus;
        }

        #region Properties

        [Category("Reaction")]
        [Description("The results of the check that give the bonus: Success, Critical, Hit for both, or CriticalFailure.")]
        [DefaultValue("Success")]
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

        [Category("Reaction")]
        [Description("The circumstance bonus, or a penalty when it is negative.")]
        [DefaultValue(1)]
        public int CircumstanceBonus
        {
            get
            {
                return _CircumstanceBonus;
            }

            set
            {
                _CircumstanceBonus = value;
            }
        }

        #endregion
    }
}
