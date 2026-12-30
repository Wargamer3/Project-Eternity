using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What it takes to open a gate without its key: Thievery to pick its lock, pin after pin, or Athletics to lift it, which makes a noise.
    public static class DungeonLockRules
    {
        public const int PinCount = 2;
        const string PickSkill = "Thievery";
        const string LiftSkill = "Athletics";
        const string PickTools = "Thieves' Toolkit";
        const string LiftTools = "Crowbar";
        const int MissingToolsPenalty = 2;
        // Iron is harder to lift than a lock is to pick.
        const int LiftAdjustment = 2;
        const int BotchPenalty = 2;

        // Someone trained can, until the picks break in the lock.
        public static bool CanPick(PlayerCharacter Character, DungeonLock GateLock)
        {
            ProficiencyLink Training;
            return !GateLock.IsJammed && Character.DicProficiencyLevelByName.TryGetValue(PickSkill, out Training) && Training.ProficiencyRank >= Proficiency.ProficiencyRanks.Trained;
        }

        public static bool IsPicked(DungeonLock GateLock)
        {
            return GateLock.LiftedPins >= PinCount;
        }

        // Tries the pins one after the other, as many times as the character can in one go, until the lock opens or a pick breaks in it.
        public static void WorkOnLock(PlayerCharacter Character, DungeonLock GateLock)
        {
            for (int T = 0; T < Character.Combat.LockTries && !IsPicked(GateLock) && CanPick(Character, GateLock); T++)
            {
                Character.Logs.AddLog(Pick(Character, GateLock));
            }
        }

        // Returns what to tell the player.
        public static string Pick(PlayerCharacter Character, DungeonLock GateLock)
        {
            switch (Roll(Character, PickSkill, PickTools, Character.Combat.GetSkillCheckModifier(PickSkill) + GateLock.SpellBonus, 0, CounteractRules.GetLevelDifficulty(GateLock.Level)))
            {
                case StrikeDegree.CriticalSuccess:
                    GateLock.LiftedPins = PinCount;
                    break;

                case StrikeDegree.Success:
                    GateLock.LiftedPins++;
                    break;

                case StrikeDegree.Failure:
                    return Character.Name + " can't lift a pin of the lock.";

                default:
                    GateLock.IsJammed = true;
                    return Character.Name + " breaks a pick in the lock. Nobody can pick it any more.";
            }

            if (IsPicked(GateLock))
            {
                return Character.Name + " picks the lock of the gate.";
            }

            return Character.Name + " lifts a pin of the lock. One more to go.";
        }

        // A spell works the pins from afar: it needs no picks, breaks none, and its user adds its level even untrained. Returns what to tell the player.
        public static string PickByMagic(PlayerCharacter SpellUser, DungeonLock GateLock)
        {
            int Bonus = SpellUser.Combat.GetSkillCheckModifier(PickSkill) + GateLock.SpellBonus;
            ProficiencyLink Training;
            if (!SpellUser.DicProficiencyLevelByName.TryGetValue(PickSkill, out Training) || Training.ProficiencyRank < Proficiency.ProficiencyRanks.Trained)
            {
                Bonus += SpellUser.Level;
            }

            StrikeDegree Degree = LifeSimCombatOperations.RollCheck(SpellUser, CheckEvent.CheckKinds.Skill, PickSkill, Core.RandomHelper.Next(20) + 1, Bonus, 0,
                CounteractRules.GetLevelDifficulty(GateLock.Level));
            if (Degree == StrikeDegree.CriticalSuccess)
            {
                GateLock.LiftedPins = PinCount;
            }
            else if (Degree == StrikeDegree.Success)
            {
                GateLock.LiftedPins++;
            }

            if (IsPicked(GateLock))
            {
                return "The lock of the gate clicks open.";
            }

            if (Degree == StrikeDegree.Success)
            {
                return "A pin of the lock lifts by itself. One more to go.";
            }

            return "The lock rattles, but it holds. It is easier to open now.";
        }

        // Whether the gate goes up.
        public static bool Lift(PlayerCharacter Character, DungeonLock GateLock)
        {
            int Difficulty = CounteractRules.GetLevelDifficulty(GateLock.Level) + LiftAdjustment;
            // Forcing something open is an attack, which the armor doesn't hinder.
            StrikeDegree Degree = Roll(Character, LiftSkill, LiftTools, Character.Combat.GetSkillAttackModifier(LiftSkill) + GateLock.SpellBonus, GateLock.LiftPenalty, Difficulty);
            if (Degree == StrikeDegree.CriticalFailure)
            {
                GateLock.LiftPenalty += BotchPenalty;
            }

            return Degree >= StrikeDegree.Success;
        }

        static StrikeDegree Roll(PlayerCharacter Character, string SkillName, string ToolsName, int Bonus, int Penalty, int Difficulty)
        {
            if (!Character.Inventory.IsCarrying(ToolsName))
            {
                Bonus -= MissingToolsPenalty;
            }

            Penalty += Math.Max(0, Character.Combat.CircumstancePenalty(SkillName));
            return LifeSimCombatOperations.RollCheck(Character, CheckEvent.CheckKinds.Skill, SkillName, Core.RandomHelper.Next(20) + 1, Bonus, Penalty, Difficulty);
        }
    }
}
