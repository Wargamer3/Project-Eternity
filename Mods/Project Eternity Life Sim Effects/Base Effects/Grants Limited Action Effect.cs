using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character has one more action this turn, only for a capability with the trait, as one last press.
    public sealed class GrantsLimitedActionEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Grants Limited Action";

        private string _TraitPath = "";
        private bool _LosesReactions = false;

        public GrantsLimitedActionEffect()
            : base(Name, false)
        {
        }

        public GrantsLimitedActionEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _TraitPath = BR.ReadString();
            _LosesReactions = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_TraitPath);
            BW.Write(_LosesReactions);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            CharacterCombat OwnCombat = Params.BattleContext.Self.Combat;
            OwnCombat.ActionsLeft = 1;
            OwnCombat.OnlyActionTraitPath = _TraitPath;
            if (_LosesReactions)
            {
                OwnCombat.ReactionLeft = 0;
                OwnCombat.ExtraReactions.LoseAll();
            }

            return "One more action";
        }

        // The AI uses the reaction whenever its trigger is met.
        public override bool PreviewForAI()
        {
            return true;
        }

        protected override BaseEffect DoCopy()
        {
            GrantsLimitedActionEffect NewEffect = new GrantsLimitedActionEffect(Params);
            NewEffect._TraitPath = _TraitPath;
            NewEffect._LosesReactions = _LosesReactions;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            GrantsLimitedActionEffect CopyEffect = (GrantsLimitedActionEffect)Copy;
            _TraitPath = CopyEffect._TraitPath;
            _LosesReactions = CopyEffect._LosesReactions;
        }

        #region Properties

        [Category("Action")]
        [Description("Path of the trait under Life Sim/Traits, without the extension, the capability must have.")]
        [DefaultValue("")]
        public string TraitPath
        {
            get
            {
                return _TraitPath;
            }
            set
            {
                _TraitPath = value;
            }
        }

        [Category("Action")]
        [Description("The character has no reaction left until its next turn.")]
        [DefaultValue(false)]
        public bool LosesReactions
        {
            get
            {
                return _LosesReactions;
            }
            set
            {
                _LosesReactions = value;
            }
        }

        #endregion
    }
}
