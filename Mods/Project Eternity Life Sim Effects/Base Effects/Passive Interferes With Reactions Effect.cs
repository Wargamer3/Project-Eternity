using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character foils the reaction a foe beside it begins to use, with its own reaction. One a player controls only does while it is ready to. Runs at the Refresh Passive
    // Bonuses moment.
    public sealed class PassiveInterferesWithReactionsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Interferes With Reactions";

        private string _ReactionName = "";
        private bool _IsReady = false;

        public PassiveInterferesWithReactionsEffect()
            : base(Name, false)
        {
        }

        public PassiveInterferesWithReactionsEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ReactionName = BR.ReadString();
            _IsReady = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_ReactionName);
            BW.Write(_IsReady);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            CharacterCombat OwnCombat = Params.BattleContext.Self.Combat;
            OwnCombat.InterferingReactionName = _ReactionName;
            OwnCombat.IsReadyToInterfere |= _IsReady;
            return "Interferes with reactions";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveInterferesWithReactionsEffect NewEffect = new PassiveInterferesWithReactionsEffect(Params);
            NewEffect._ReactionName = _ReactionName;
            NewEffect._IsReady = _IsReady;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveInterferesWithReactionsEffect CopyEffect = (PassiveInterferesWithReactionsEffect)Copy;
            _ReactionName = CopyEffect._ReactionName;
            _IsReady = CopyEffect._IsReady;
        }

        #region Properties

        [Category("Reaction")]
        [Description("The name the character uses this reaction under, for what gives it more reactions.")]
        [DefaultValue("")]
        public string ReactionName
        {
            get
            {
                return _ReactionName;
            }
            set
            {
                _ReactionName = value;
            }
        }

        [Category("Reaction")]
        [Description("The character watches for these reactions, even when a player controls it.")]
        [DefaultValue(false)]
        public bool IsReady
        {
            get
            {
                return _IsReady;
            }
            set
            {
                _IsReady = value;
            }
        }

        #endregion
    }
}
