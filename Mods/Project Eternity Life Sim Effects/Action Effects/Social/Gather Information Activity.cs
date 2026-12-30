using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The hours someone asks around about a subject. A critical failure gives them wrong information that looks like any other.
    public sealed class GatherInformationActivity : TimedActivity
    {
        private const double RecallHours = 24d;
        private const double PointedOutHours = .5d;

        public readonly CharacterCapability Topic;
        private readonly string SkillPath;
        private readonly int Difficulty;

        public GatherInformationActivity(CharacterCapability Topic, string SkillPath, double Hours, int Difficulty)
            : base("Gathering information", Hours)
        {
            this.Topic = Topic;
            this.SkillPath = SkillPath;
            this.Difficulty = Difficulty;
        }

        public override bool CanGoOn(PlayerCharacter Character)
        {
            return TownLife.GetTownAround(Character) >= 0;
        }

        // What the character remembers of having thought about the subject already.
        public static string GetRecallMemory(CharacterCapability Topic)
        {
            return "Recalled " + Topic.Name;
        }

        // Someone the town looks for doesn't ask around for long without being pointed out.
        private static void WarnGuards(PlayerCharacter Character)
        {
            TownRecord Town = TownLife.Book.Towns[TownLife.GetTownAround(Character)];
            if (GuardRules.GetFine(Town, Character.Disguise.IsWorn) > 0 && !Character.SocialTraining.IsDiscreet)
            {
                Town.Law.AlertHours = PointedOutHours;
            }
        }

        public override void Complete(PlayerCharacter Character)
        {
            if (Hours == 0d)
            {
                Character.Combat.RememberedCreatures.Remember(GetRecallMemory(Topic), Character, Character.SimHour + RecallHours);
            }

            WarnGuards(Character);
            FavorEffect.Prepare(Topic, Character, null);
            EffectActivationContext Context = Character.SharedMapContex.ActivationContext;
            StrikeDegree Degree = FightRoll.RollCheck(Character, null, CheckEvent.CheckKinds.Skill, SkillPath, RandomHelper.Next(20) + 1, Character.Combat.GetSkillCheckModifier(SkillPath),
                Character.Combat.CircumstancePenalty(SkillPath), Difficulty + Context.FavorTerms.Difficulty, GatherInformationEffect.GatherInformationEffectName);
            if (Degree == StrikeDegree.Failure || !Topic.ListActionEffect[0].CanActivate(Topic))
            {
                Character.Logs.AddLog("Nobody tells " + Character.Name + " anything new about it.");
                TownLife.ShowMessage(Character, "You learn nothing new.");
                return;
            }

            Context.IsInformationTrue = Degree >= StrikeDegree.Success;
            if (Context.IsInformationTrue && Character.SocialTraining.InsightSkill == SkillPath)
            {
                Character.ActiveSpells.AddNextRollModifier(new NextRollModifier(new ActiveSpellModifier("Circumstance", Character.SocialTraining.InsightBonus, RollNames.RecallKnowledge), null));
            }

            foreach (ActionEffect ActiveEffect in Topic.ListActionEffect)
            {
                ActiveEffect.ActivateAutomatedAction();
            }

            WorldStream.Slot.Logic.FireInformationGathered(Character, Topic.Name, Context.IsInformationTrue);
            Context.IsInformationTrue = true;
        }
    }
}
