using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Recall Knowledge once each round with the skills a feat was taken for, whose check isn't rolled (AssuredChecks): the user chooses a creature one of them tells about, then its question.
    /// </summary>
    public sealed class EncounterAssuredKnowledgeEffect : ActionEffect
    {
        public const string Name = "Encounter Assured Knowledge";

        private string _FeatPath = "";
        private List<KnowledgeSkill> _ListKnowledgeSkill;
        private int _LoreDifficultyAdjustment = -2;

        public EncounterAssuredKnowledgeEffect()
            : base(Name)
        {
            _ListKnowledgeSkill = new List<KnowledgeSkill>();
        }

        private RecallKnowledgeRules CreateRules()
        {
            return new RecallKnowledgeRules(_ListKnowledgeSkill, _LoreDifficultyAdjustment, Params.Owner.GetFeatSubjects(_FeatPath));
        }

        public override bool CanActivate(CharacterCapability Capability)
        {
            PlayerCharacter User = Params.Owner;
            OverworldEncounter Encounter = User.Combat.CombatEncounter;
            return Encounter != null && Encounter.CanAct(User) && GetTargets(Encounter, Capability).Count > 0;
        }

        // The creatures its skills tell about, or once it used it this round only the one it can ask one more question about.
        private List<PlayerCharacter> GetTargets(OverworldEncounter Encounter, CharacterCapability Capability)
        {
            PlayerCharacter User = Params.Owner;
            RecallKnowledgeRules Rules = CreateRules();
            bool IsSpent = User.Combat.HasSpentOncePerRound(Capability.RelativePath, Encounter.Fight.Round);
            List<PlayerCharacter> ListTarget = new List<PlayerCharacter>();
            foreach (PlayerCharacter StudiedCreature in EncounterRecallKnowledge.GetTargets(Encounter.Fight, User, Capability))
            {
                bool IsAskedMore = User.Combat.GetFreeActionOffer(Capability, StudiedCreature) != null;
                if (IsAskedMore || (!IsSpent && Rules.TellsAbout(User, StudiedCreature)))
                {
                    ListTarget.Add(StudiedCreature);
                }
            }

            return ListTarget;
        }

        public override void ActivateFromMenu(CharacterCapability Capability)
        {
            PlayerCharacter User = Params.Owner;
            OverworldEncounter Encounter = User.Combat.CombatEncounter;
            List<ActionPanel> ListTargetChoice = new List<ActionPanel>();
            foreach (PlayerCharacter StudiedCreature in GetTargets(Encounter, Capability))
            {
                ListTargetChoice.Add(new ActionPanelOverworldEncounterKnowledgeTarget(Params.User, Params.RootMapContainer, Params.User.ActionHolder, Encounter, User, Capability,
                    CreateRules(), StudiedCreature));
            }

            Params.User.ActionHolder.AddToPanelListAndSelect(new ActionPanelOverworldEncounterChoice(Params.User, Params.RootMapContainer, Params.User.ActionHolder,
                Encounter, User, Capability.Name + "    Choose a creature", ListTargetChoice));
        }

        // The answers are for a player: the AI has no use for them.
        public override void ActivateAutomatedAction()
        {
        }

        public override void OnEquip()
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_FeatPath);
            BW.Write(_ListKnowledgeSkill.Count);
            foreach (KnowledgeSkill ListedSkill in _ListKnowledgeSkill)
            {
                ListedSkill.Write(BW);
            }

            BW.Write(_LoreDifficultyAdjustment);
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            EncounterAssuredKnowledgeEffect NewEffect = new EncounterAssuredKnowledgeEffect();
            NewEffect._FeatPath = BR.ReadString();
            int SkillCount = BR.ReadInt32();
            for (int S = 0; S < SkillCount; S++)
            {
                NewEffect._ListKnowledgeSkill.Add(new KnowledgeSkill(BR));
            }

            NewEffect._LoreDifficultyAdjustment = BR.ReadInt32();
            return NewEffect;
        }

        #region Properties

        [Category("Knowledge")]
        [Description("Path of the feat whose subjects are the skills it uses, under Life Sim/Feats, without the extension.")]
        [DefaultValue("")]
        public string FeatPath
        {
            get
            {
                return _FeatPath;
            }

            set
            {
                _FeatPath = value;
            }
        }

        [Category("Knowledge")]
        [Description("The skills that tell about creatures and the creature traits each one tells about, as for Recall Knowledge.")]
        public List<KnowledgeSkill> ListKnowledgeSkill
        {
            get
            {
                return _ListKnowledgeSkill;
            }

            set
            {
                _ListKnowledgeSkill = value;
            }
        }

        [Category("Knowledge")]
        [Description("What the DC changes by with a Lore named after a trait of the creature, such as Dragon Lore.")]
        [DefaultValue(-2)]
        public int LoreDifficultyAdjustment
        {
            get
            {
                return _LoreDifficultyAdjustment;
            }

            set
            {
                _LoreDifficultyAdjustment = value;
            }
        }

        #endregion
    }
}
