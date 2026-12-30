using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Hours spent around a town to learn about one of the subjects of the Topics folder.
    /// </summary>
    public sealed class GatherInformationEffect : ActionEffect
    {
        public const string GatherInformationEffectName = "Gather Information";

        private string _Skill = "Diplomacy";
        private double _Hours = 2d;
        private int _Difficulty = 15;

        public GatherInformationEffect()
            : base(GatherInformationEffectName)
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_Skill);
            BW.Write(_Hours);
            BW.Write(_Difficulty);
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            GatherInformationEffect LoadedEffect = new GatherInformationEffect();
            LoadedEffect._Skill = BR.ReadString();
            LoadedEffect._Hours = BR.ReadDouble();
            LoadedEffect._Difficulty = BR.ReadInt32();
            return LoadedEffect;
        }

        public override void OnEquip()
        {
        }

        public override bool CanActivate(CharacterCapability ActionToExecute)
        {
            return Params.Owner.TimedActivity.CanBegin() && TownLife.GetTownAround(Params.Owner) >= 0;
        }

        public override void ActivateFromMenu(CharacterCapability ActionToExecute)
        {
            PlayerCharacter Asker = Params.Owner;
            PlayerOverseer Player = Params.User;
            NavMapGameManager MapManager = Params.RootMapContainer;
            List<ActionPanel> ListChoice = new List<ActionPanel>();
            foreach (CharacterCapability Topic in LifeSimCharacterParams.ListTopicCapability)
            {
                // A skill can be good for one subject only, as Occultism for the groups that hide.
                string SkillPath = SocialCheck.GetSkill(Asker, null, Topic.Name, SocialCheck.GetSkill(Asker, null, GatherInformationEffectName, _Skill));
                double Hours = _Hours * Asker.SocialTraining.GetTimePercent(GatherInformationEffectName, SkillPath) / 100d;
                GatherInformationActivity Inquiry = new GatherInformationActivity(Topic, SkillPath, Hours, _Difficulty);
                ListChoice.Add(new ActionPanelActivityChoice(Player, MapManager, Player.ActionHolder, Asker, Inquiry, Topic.Name));
            }

            AddKnownTopics(ListChoice, Player, MapManager, Asker);

            Player.ActionHolder.AddToPanelListAndSelect(new ActionPanelExplorationChoice(Player, MapManager, Player.ActionHolder, "What do you ask around about?", ListChoice));
        }

        // What someone who knows the town well can tell at once, once a day for each subject.
        private void AddKnownTopics(List<ActionPanel> ListChoice, PlayerOverseer Player, NavMapGameManager MapManager, PlayerCharacter Asker)
        {
            string KnowingSkill = Asker.SocialTraining.TownKnowledgeSkill;
            if (KnowingSkill.Length == 0)
            {
                return;
            }

            foreach (CharacterCapability Topic in LifeSimCharacterParams.ListTopicCapability)
            {
                if (!Asker.Combat.RememberedCreatures.Remembers(GatherInformationActivity.GetRecallMemory(Topic), Asker, Asker.SimHour))
                {
                    GatherInformationActivity Recall = new GatherInformationActivity(Topic, KnowingSkill, 0d, _Difficulty + Asker.SocialTraining.TownKnowledgeDifficulty);
                    ListChoice.Add(new ActionPanelActivityChoice(Player, MapManager, Player.ActionHolder, Asker, Recall, "Recall: " + Topic.Name));
                }
            }
        }

        public override void ActivateAutomatedAction()
        {
        }

        #region Properties

        [Category("Information")]
        [Description("The skill of the check at the end.")]
        [DefaultValue("Diplomacy")]
        public string Skill
        {
            get
            {
                return _Skill;
            }

            set
            {
                _Skill = value;
            }
        }

        [Category("Information")]
        [Description("How many hours of the world it takes.")]
        [DefaultValue(2d)]
        public double Hours
        {
            get
            {
                return _Hours;
            }

            set
            {
                _Hours = value;
            }
        }

        [Category("Information")]
        [Description("The DC of a subject everyone talks about. The difficulty of the topic is added to it.")]
        [DefaultValue(15)]
        public int Difficulty
        {
            get
            {
                return _Difficulty;
            }

            set
            {
                _Difficulty = value;
            }
        }

        #endregion
    }
}
