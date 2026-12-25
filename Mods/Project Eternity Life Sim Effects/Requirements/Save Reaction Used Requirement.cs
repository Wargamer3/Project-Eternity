using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Once the result of a save is known, valid when the character used this reaction to help it, as one that rolls away from a blast it dodged.
    public sealed class SaveReactionUsedRequirement : LifeSimRequirement
    {
        private string _ReactionName = "";

        public SaveReactionUsedRequirement()
            : this(null)
        {
        }

        public SaveReactionUsedRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Save Reaction Used", Params)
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
            DefensiveSave HelpedSave = Params.SaveContext.Save;
            foreach (SaveReaction UsedReaction in HelpedSave.Effect.Reactions.ListUsedReaction)
            {
                if (UsedReaction.Reaches(HelpedSave.Defender) && UsedReaction.Reactor == Params.BattleContext.Self && UsedReaction.Name == _ReactionName)
                {
                    return true;
                }
            }

            return false;
        }

        public override BaseSkillRequirement Copy()
        {
            SaveReactionUsedRequirement NewRequirement = new SaveReactionUsedRequirement(Params);
            NewRequirement._ReactionName = _ReactionName;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            SaveReactionUsedRequirement CopyRequirement = (SaveReactionUsedRequirement)Copy;
            _ReactionName = CopyRequirement._ReactionName;
        }

        #region Properties

        [Category("Reaction")]
        [Description("The name of the reaction.")]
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
