using System.Collections.Generic;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What the leader of a group means to the others in an action fight. The strongest one leads, when nobody else is as strong as it. Once it falls, each of the others makes a Will
    // save: those who fail are frightened, recoil, and fight with less heart for a while.
    public sealed class ActionMorale
    {
        private const double ShakenSeconds = 9d;
        private const double RecoilSeconds = .7d;
        private const string SaveName = "Will";

        private static readonly string[] ArrayFearTraitName = new string[] { "Fear", "Emotion", "Mental" };

        private readonly OverworldEncounter Encounter;
        // The leaders still on their feet.
        private readonly List<PlayerCharacter> ListLeader;
        // Each group has its own leader: the one that comes from another room leads those it came with.
        private readonly Dictionary<PlayerCharacter, PlayerCharacter> DicLeaderByFollower;
        private readonly Dictionary<PlayerCharacter, double> DicShakenSecondsByCreature;
        // The groups know who leads them from the first moment of the fight.
        private bool HasLeaders;

        public ActionMorale(OverworldEncounter Encounter)
        {
            this.Encounter = Encounter;
            ListLeader = new List<PlayerCharacter>();
            DicLeaderByFollower = new Dictionary<PlayerCharacter, PlayerCharacter>();
            DicShakenSecondsByCreature = new Dictionary<PlayerCharacter, double>();
        }

        public bool IsLeader(PlayerCharacter Combatant)
        {
            return ListLeader.Contains(Combatant);
        }

        // True for a while after the leader of the creature fell, for one that took it badly.
        public bool IsShaken(PlayerCharacter Creature)
        {
            return DicShakenSecondsByCreature.ContainsKey(Creature);
        }

        // Others come together into the fight: those who were shaken take heart again as they see them.
        public void WelcomeArrival(List<PlayerCharacter> ListArrival)
        {
            foreach (PlayerCharacter Creature in new List<PlayerCharacter>(DicShakenSecondsByCreature.Keys))
            {
                if (Encounter.Fight.Relations.IsAllied(ListArrival[0], Creature))
                {
                    DicShakenSecondsByCreature.Remove(Creature);
                }
            }

            if (HasLeaders)
            {
                FindLeaders(ListArrival);
            }
        }

        // The creature is out of the fight: it leads nobody there anymore, and nobody's fall shakes it.
        public void Forget(PlayerCharacter Leaver)
        {
            ListLeader.Remove(Leaver);
            DicLeaderByFollower.Remove(Leaver);
            DicShakenSecondsByCreature.Remove(Leaver);
        }

        public void Update(double Seconds)
        {
            if (!HasLeaders)
            {
                HasLeaders = true;
                FindLeaders(Encounter.Fight.Bodies);
            }

            foreach (PlayerCharacter Creature in new List<PlayerCharacter>(DicShakenSecondsByCreature.Keys))
            {
                DicShakenSecondsByCreature[Creature] -= Seconds;
                if (DicShakenSecondsByCreature[Creature] <= 0d)
                {
                    DicShakenSecondsByCreature.Remove(Creature);
                }
            }

            for (int L = ListLeader.Count - 1; L >= 0; L--)
            {
                if (ListLeader[L].CurrentHP <= 0)
                {
                    PlayerCharacter FallenLeader = ListLeader[L];
                    ListLeader.RemoveAt(L);
                    BreakGroup(FallenLeader);
                }
            }
        }

        // Among those who came together. The group of a player has no other leader than the player.
        private void FindLeaders(List<PlayerCharacter> ListTogether)
        {
            foreach (PlayerCharacter Combatant in ListTogether)
            {
                if (Combatant.CurrentHP > 0 && !Encounter.Action.IsOnPlayersSide(Combatant) && LeadsGroup(Combatant, ListTogether))
                {
                    ListLeader.Add(Combatant);
                    TakeFollowers(Combatant, ListTogether);
                }
            }
        }

        private void TakeFollowers(PlayerCharacter Leader, List<PlayerCharacter> ListTogether)
        {
            foreach (PlayerCharacter Creature in ListTogether)
            {
                if (Creature != Leader && Encounter.Fight.Relations.IsAlly(Leader, Creature))
                {
                    DicLeaderByFollower[Creature] = Leader;
                }
            }
        }

        private bool LeadsGroup(PlayerCharacter Combatant, List<PlayerCharacter> ListTogether)
        {
            int FollowerCount = 0;
            foreach (PlayerCharacter OtherCreature in ListTogether)
            {
                // A minion follows its master, and nobody else.
                if (!Encounter.Fight.Relations.IsAllied(Combatant, OtherCreature) || OtherCreature.Combat.Owner != null)
                {
                    continue;
                }

                FollowerCount++;
                if (OtherCreature.Level >= Combatant.Level)
                {
                    return false;
                }
            }

            return FollowerCount > 0 && Combatant.Combat.Owner == null;
        }

        private void BreakGroup(PlayerCharacter FallenLeader)
        {
            Encounter.Fight.Report(new CombatLogLine().AddCombatant(FallenLeader).AddText(" was the leader of the others."));
            foreach (KeyValuePair<PlayerCharacter, PlayerCharacter> LedCreature in DicLeaderByFollower)
            {
                if (LedCreature.Value == FallenLeader && LedCreature.Key.CurrentHP > 0 && !KnowsNoFear(LedCreature.Key))
                {
                    Shake(LedCreature.Key, FallenLeader);
                }
            }
        }

        private static bool KnowsNoFear(PlayerCharacter Creature)
        {
            foreach (string FearTraitName in ArrayFearTraitName)
            {
                if (Creature.Combat.IsImmune(FearTraitName))
                {
                    return true;
                }
            }

            return false;
        }

        // It frightens the creature as much as the leader was strong: by its level.
        private void Shake(PlayerCharacter Creature, PlayerCharacter FallenLeader)
        {
            int Modifier = Creature.Combat.GetSaveModifier(SaveName, 0);
            int DifficultyClass = CounteractRules.GetLevelDifficulty(FallenLeader.Level);
            StrikeDegree Degree = Creature.Combat.GetSaveResult(SaveName, RandomHelper.Next(20) + 1, Modifier, 0, DifficultyClass).Degree;
            Encounter.Fight.Report(new CombatLogLine().AddCombatant(Creature).AddText(" rolled ").AddAction(SaveName).AddText(" to keep its nerve: ").AddDegree(Degree).AddText("."));
            switch (Degree)
            {
                case StrikeDegree.CriticalSuccess:
                    return;

                case StrikeDegree.Success:
                    Frighten(Creature, 1);
                    return;

                case StrikeDegree.Failure:
                    Frighten(Creature, 2);
                    break;

                default:
                    Frighten(Creature, 3);
                    break;
            }

            DicShakenSecondsByCreature[Creature] = ShakenSeconds;
            Encounter.Action.ShowHit(Creature, "Shaken", ActionHitText.Kinds.Defense);
            Encounter.Action.GetFighter(Creature).Stagger(RecoilSeconds);
            Encounter.Action.GetBrain(Creature).HastenDecision();
        }

        private static void Frighten(PlayerCharacter Creature, int Value)
        {
            RollCondition FrightenedCondition = new RollCondition();
            FrightenedCondition.Name = "Frightened";
            FrightenedCondition.Value = Value;
            Creature.Combat.TakeCondition(FrightenedCondition, null);
        }
    }
}
