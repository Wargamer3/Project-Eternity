using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character has a reaction left, for what happens at a moment that asks nothing. Goes with the Spends Reaction effect.
    public sealed class CharacterHasReactionRequirement : LifeSimRequirement
    {
        private string _ReactionName = "";

        public CharacterHasReactionRequirement()
            : this(null)
        {
        }

        public CharacterHasReactionRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character Has Reaction", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _ReactionName = BR.ReadString();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_ReactionName);
        }

        public override bool CanActivatePassive()
        {
            return Params.BattleContext.Fight.HasReaction(Params.BattleContext.Self, _ReactionName);
        }

        public override BaseSkillRequirement Copy()
        {
            CharacterHasReactionRequirement NewRequirement = new CharacterHasReactionRequirement(Params);
            NewRequirement._ReactionName = _ReactionName;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            CharacterHasReactionRequirement CopyRequirement = (CharacterHasReactionRequirement)Copy;
            _ReactionName = CopyRequirement._ReactionName;
        }

        #region Properties

        [Category("Character")]
        [Description("The name the reaction is spent under.")]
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

        #endregion
    }
}
