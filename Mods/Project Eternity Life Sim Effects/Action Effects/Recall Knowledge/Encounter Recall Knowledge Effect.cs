using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Recall Knowledge: the user chooses a creature it perceives, then what it asks about it (EncounterRecallKnowledge). The skills listed here tell which one the check uses.
    public sealed class EncounterRecallKnowledgeEffect : ActionEffect
    {
        public const string Name = "Encounter Recall Knowledge";

        private List<KnowledgeSkill> _ListKnowledgeSkill;
        private int _LoreDifficultyAdjustment = -2;

        public EncounterRecallKnowledgeEffect()
            : base(Name)
        {
            _ListKnowledgeSkill = new List<KnowledgeSkill>();
        }

        public RecallKnowledgeRules CreateRules()
        {
            return new RecallKnowledgeRules(_ListKnowledgeSkill, _LoreDifficultyAdjustment);
        }

        public override bool CanActivate(CharacterCapability Capability)
        {
            PlayerCharacter User = Params.Owner;
            OverworldEncounter Encounter = User.Combat.CombatEncounter;
            return Encounter != null && Encounter.CanAct(User) && GetAffordableTargets(Encounter, User, Capability).Count > 0;
        }

        public override void ActivateFromMenu(CharacterCapability Capability)
        {
            PlayerCharacter User = Params.Owner;
            OverworldEncounter Encounter = User.Combat.CombatEncounter;
            List<ActionPanel> ListTargetChoice = new List<ActionPanel>();
            foreach (PlayerCharacter StudiedCreature in GetAffordableTargets(Encounter, User, Capability))
            {
                ListTargetChoice.Add(new ActionPanelOverworldEncounterKnowledgeTarget(Params.User, Params.RootMapContainer, Params.User.ActionHolder, Encounter, User, Capability,
                    CreateRules(), StudiedCreature));
            }

            Params.User.ActionHolder.AddToPanelListAndSelect(new ActionPanelOverworldEncounterChoice(Params.User, Params.RootMapContainer, Params.User.ActionHolder,
                Encounter, User, Capability.Name + "    Choose a creature", ListTargetChoice));
        }

        private static List<PlayerCharacter> GetAffordableTargets(OverworldEncounter Encounter, PlayerCharacter User, CharacterCapability Capability)
        {
            List<PlayerCharacter> ListTarget = new List<PlayerCharacter>();
            foreach (PlayerCharacter StudiedCreature in EncounterRecallKnowledge.GetTargets(Encounter.Fight, User, Capability))
            {
                if (User.Combat.ActionsLeft >= Encounter.GetActionCostOn(User, Capability, StudiedCreature))
                {
                    ListTarget.Add(StudiedCreature);
                }
            }

            return ListTarget;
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
            BW.Write(_ListKnowledgeSkill.Count);
            foreach (KnowledgeSkill ListedSkill in _ListKnowledgeSkill)
            {
                ListedSkill.Write(BW);
            }

            BW.Write(_LoreDifficultyAdjustment);
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            EncounterRecallKnowledgeEffect NewEffect = new EncounterRecallKnowledgeEffect();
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
        [Description("The skills the check can use and the creature traits each one tells about. The easiest one is used. Any of them tells about a creature without a listed trait.")]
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
