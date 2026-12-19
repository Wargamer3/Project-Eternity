using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Anchors the spell to a condition it gives: the spell affects a creature, and gives it its battle form, only while the creature holds that condition from it,
    // and ends for the creature once the condition does, as a curse that keeps a creature a tree while it stays rooted.
    public sealed class SpellAnchorConditionEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Anchor Condition";

        private string _ConditionName = "";

        public SpellAnchorConditionEffect()
            : base(Name, false)
        {
        }

        public SpellAnchorConditionEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.LastingSpell.AnchorCondition = _ConditionName;
            return "Anchored to " + _ConditionName;
        }

        protected override BaseEffect DoCopy()
        {
            SpellAnchorConditionEffect NewEffect = new SpellAnchorConditionEffect(Params);
            NewEffect._ConditionName = _ConditionName;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellAnchorConditionEffect CopyEffect = (SpellAnchorConditionEffect)Copy;
            _ConditionName = CopyEffect._ConditionName;
        }

        #region Properties

        [Category("Spell")]
        [Description("The name of the condition the spell gives that anchors it, as a Spell Condition effect of the spell names it.")]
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
