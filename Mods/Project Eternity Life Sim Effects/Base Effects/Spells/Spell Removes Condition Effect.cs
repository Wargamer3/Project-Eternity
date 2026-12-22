using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The creature of the spell loses a condition, as the penalty of a web it gets out of. It keeps the other conditions the spell gave it. Persistent damage isn't one of them.
    public sealed class SpellRemovesConditionEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Removes Condition";

        private string _ConditionName = "";

        public SpellRemovesConditionEffect()
            : base(Name, false)
        {
        }

        public SpellRemovesConditionEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.Target.Combat.RemoveCondition(_ConditionName);

            return Name;
        }

        protected override BaseEffect DoCopy()
        {
            SpellRemovesConditionEffect NewEffect = new SpellRemovesConditionEffect(Params);

            NewEffect._ConditionName = _ConditionName;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellRemovesConditionEffect CopyEffect = (SpellRemovesConditionEffect)Copy;

            _ConditionName = CopyEffect._ConditionName;
        }

        #region Properties

        [Category("Condition")]
        [Description("The condition the creature loses, whatever gave it.")]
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
