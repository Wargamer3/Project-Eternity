using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // While the spell lasts, a condition no longer keeps the creatures it affects from any action, as a moment of calm in a rage. Added at the Spell Cast moment.
    public sealed class SpellLiftsConditionRestrictionEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Lifts Condition Restriction";

        private string _ConditionName = "";

        public SpellLiftsConditionRestrictionEffect()
            : base(Name, false)
        {
        }

        public SpellLiftsConditionRestrictionEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ConditionName = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_ConditionName);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.LastingSpell.LiftedConditionName = _ConditionName;
            return _ConditionName + " forbids nothing";
        }

        protected override BaseEffect DoCopy()
        {
            SpellLiftsConditionRestrictionEffect NewEffect = new SpellLiftsConditionRestrictionEffect(Params);
            NewEffect._ConditionName = _ConditionName;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellLiftsConditionRestrictionEffect CopyEffect = (SpellLiftsConditionRestrictionEffect)Copy;
            _ConditionName = CopyEffect._ConditionName;
        }

        #region Properties

        [Category("Condition")]
        [Description("The condition that forbids nothing any more, as Raging.")]
        [DefaultValue("")]
        public string ConditionName
        {
            get
            {
                return _ConditionName;
            }
            set
            {
                _ConditionName = value;
            }
        }

        #endregion
    }
}
