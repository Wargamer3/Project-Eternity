using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The last condition the spell got lasts as many rounds as a die rolled for each creature. Added after the Spell Condition effect.
    public sealed class SpellConditionRolledDurationEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Condition Rolled Duration";

        private int _DieFaces = 4;

        public SpellConditionRolledDurationEffect()
            : base(Name, false)
        {
        }

        public SpellConditionRolledDurationEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DieFaces = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DieFaces);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            if (SpellCastContext.ListCondition.Count > 0)
            {
                SpellCastContext.ListCondition[SpellCastContext.ListCondition.Count - 1].RoundsDieFaces = _DieFaces;
            }

            return "Lasts 1d" + _DieFaces + " rounds";
        }

        protected override BaseEffect DoCopy()
        {
            SpellConditionRolledDurationEffect NewEffect = new SpellConditionRolledDurationEffect(Params);
            NewEffect._DieFaces = _DieFaces;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellConditionRolledDurationEffect CopyEffect = (SpellConditionRolledDurationEffect)Copy;
            _DieFaces = CopyEffect._DieFaces;
        }

        #region Properties

        [Category("Duration")]
        [Description("The faces of the die.")]
        [DefaultValue(4)]
        public int DieFaces
        {
            get
            {
                return _DieFaces;
            }
            set
            {
                _DieFaces = value;
            }
        }

        #endregion
    }
}
