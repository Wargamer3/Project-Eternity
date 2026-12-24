using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At the start of the turn of each of its foes, the character gains a reaction it can only use during that turn, for one of the reactions named.
    public sealed class PassiveFoeTurnReactionEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Foe Turn Reaction";

        private string _ReactionNames = "";

        public PassiveFoeTurnReactionEffect()
            : base(Name, false)
        {
        }

        public PassiveFoeTurnReactionEffect(LifeSimCharacterParams Params)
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
            foreach (string ReactionName in _ReactionNames.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                Params.BattleContext.Self.Combat.ExtraReactions.GrantInFoeTurns(ReactionName);
            }

            return "Reaction in each foe's turn";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveFoeTurnReactionEffect NewEffect = new PassiveFoeTurnReactionEffect(Params);
            NewEffect._ReactionNames = _ReactionNames;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveFoeTurnReactionEffect CopyEffect = (PassiveFoeTurnReactionEffect)Copy;
            _ReactionNames = CopyEffect._ReactionNames;
        }

        #region Properties

        [Category("Reaction")]
        [Description("The names of the reactions it can be used for, separated by |.")]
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
