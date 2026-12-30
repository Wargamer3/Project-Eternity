using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spells the character casts are harder to recognize, as those whose gestures look like something else.
    public sealed class PassiveDisguisedCastingEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Disguised Casting";

        private int _Penalty = 2;

        public PassiveDisguisedCastingEffect()
            : base(Name, false)
        {
        }

        public PassiveDisguisedCastingEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Penalty = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Penalty);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            CharacterCombat Combat = Params.BattleContext.Self.Combat;
            Combat.SpellRecognitionPenalty = Math.Max(Combat.SpellRecognitionPenalty, _Penalty);
            return "Its spells are hard to recognize";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveDisguisedCastingEffect NewEffect = new PassiveDisguisedCastingEffect(Params);
            NewEffect._Penalty = _Penalty;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveDisguisedCastingEffect CopyEffect = (PassiveDisguisedCastingEffect)Copy;
            _Penalty = CopyEffect._Penalty;
        }

        #region Properties

        [Category("Recognition")]
        [Description("The circumstance penalty to a check to recognize them.")]
        [DefaultValue(2)]
        public int Penalty
        {
            get
            {
                return _Penalty;
            }

            set
            {
                _Penalty = value;
            }
        }

        #endregion
    }
}
