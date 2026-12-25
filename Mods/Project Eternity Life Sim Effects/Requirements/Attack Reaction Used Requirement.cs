using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Once an attack missed, valid when the character used this reaction against it, as one that follows the arrow it deflected.
    public sealed class AttackReactionUsedRequirement : LifeSimRequirement
    {
        private string _ReactionName = "";

        public AttackReactionUsedRequirement()
            : this(null)
        {
        }

        public AttackReactionUsedRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Attack Reaction Used", Params)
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
            AttackReactions UsedReactions = Params.TargetedAttackContext.Reactions;
            if (UsedReactions == null)
            {
                return false;
            }

            foreach (TargetedAttackReaction UsedReaction in UsedReactions.ListUsedReaction)
            {
                if (UsedReaction.Reactor == Params.BattleContext.Self && UsedReaction.Name == _ReactionName)
                {
                    return true;
                }
            }

            return false;
        }

        public override BaseSkillRequirement Copy()
        {
            AttackReactionUsedRequirement NewRequirement = new AttackReactionUsedRequirement(Params);
            NewRequirement._ReactionName = _ReactionName;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            AttackReactionUsedRequirement CopyRequirement = (AttackReactionUsedRequirement)Copy;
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
