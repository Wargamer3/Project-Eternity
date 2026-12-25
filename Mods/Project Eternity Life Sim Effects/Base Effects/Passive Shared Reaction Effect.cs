using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character has one more reaction, for any one of these. Runs at the Refresh Passive Bonuses moment, while something lasts that gives it.
    public sealed class PassiveSharedReactionEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Shared Reaction";

        private string _ReactionNames = "";

        public PassiveSharedReactionEffect()
            : base(Name, false)
        {
        }

        public PassiveSharedReactionEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ReactionNames = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_ReactionNames);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            ExtraReactions OwnReactions = Params.BattleContext.Self.Combat.ExtraReactions;
            foreach (string ReactionName in _ReactionNames.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                OwnReactions.GrantShared(ReactionName);
            }

            return "One more reaction";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveSharedReactionEffect NewEffect = new PassiveSharedReactionEffect(Params);
            NewEffect._ReactionNames = _ReactionNames;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveSharedReactionEffect CopyEffect = (PassiveSharedReactionEffect)Copy;
            _ReactionNames = CopyEffect._ReactionNames;
        }

        #region Properties

        [Category("Reaction")]
        [Description("The names of the reactions, separated by |.")]
        [DefaultValue("")]
        public string ReactionNames
        {
            get
            {
                return _ReactionNames;
            }
            set
            {
                _ReactionNames = value;
            }
        }

        #endregion
    }
}
