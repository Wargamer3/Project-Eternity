using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character can attempt the actions that ask for training in a skill it isn't trained in, as to Disarm or to Treat Wounds.
    public sealed class PassiveUntrainedActionsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Untrained Actions";

        private int _CircumstanceBonus = 0;

        public PassiveUntrainedActionsEffect()
            : base(Name, false)
        {
        }

        public PassiveUntrainedActionsEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _CircumstanceBonus = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_CircumstanceBonus);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            CharacterCombat Combat = Params.BattleContext.Self.Combat;
            Combat.UsesUntrainedActions = true;
            Combat.UntrainedActionBonus = Math.Max(Combat.UntrainedActionBonus, _CircumstanceBonus);
            return "Untrained actions";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveUntrainedActionsEffect NewEffect = new PassiveUntrainedActionsEffect(Params);
            NewEffect._CircumstanceBonus = _CircumstanceBonus;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveUntrainedActionsEffect CopyEffect = (PassiveUntrainedActionsEffect)Copy;
            _CircumstanceBonus = CopyEffect._CircumstanceBonus;
        }

        #region Properties

        [Category("Check")]
        [Description("The circumstance bonus it has to those checks.")]
        [DefaultValue(0)]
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
