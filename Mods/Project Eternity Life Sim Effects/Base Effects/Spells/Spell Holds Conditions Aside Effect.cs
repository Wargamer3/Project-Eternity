using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The creatures the spell affects suffer nothing from some of the conditions they have while it lasts. They come back once it ends. Added at the Spell Cast moment.
    public sealed class SpellHoldsConditionsAsideEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Holds Conditions Aside";

        private string _ConditionNames = "";

        public SpellHoldsConditionsAsideEffect()
            : base(Name, false)
        {
        }

        public SpellHoldsConditionsAsideEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ConditionNames = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_ConditionNames);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            ActiveSpell LastingSpell = Params.SpellCastContext.LastingSpell;
            foreach (string ConditionName in _ConditionNames.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                LastingSpell.ListConditionAside.Add(ConditionName);
            }

            return "Holds conditions aside";
        }

        protected override BaseEffect DoCopy()
        {
            SpellHoldsConditionsAsideEffect NewEffect = new SpellHoldsConditionsAsideEffect(Params);
            NewEffect._ConditionNames = _ConditionNames;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SpellHoldsConditionsAsideEffect CopyEffect = (SpellHoldsConditionsAsideEffect)Copy;
            _ConditionNames = CopyEffect._ConditionNames;
        }

        #region Properties

        [Category("Effects")]
        [Description("The conditions, separated by |.")]
        [DefaultValue("")]
        public string ConditionNames
        {
            get
            {
                return _ConditionNames;
            }

            set
            {
                _ConditionNames = value;
            }
        }

        #endregion
    }
}
