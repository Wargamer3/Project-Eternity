using System;
using System.Collections.Generic;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The check of someone who talks to people, for an action such as Make an Impression: rolled once, with the skill the action asks for or one the speaker uses instead of it,
    // and compared to the DC of each listener.
    public sealed class SocialCheck
    {
        // How the listeners defend themselves in the effects that change it, as Lie DC.
        private const string DefenseSuffix = " DC";

        private readonly PlayerCharacter Speaker;
        private readonly string ActionName;
        private readonly string UsualSkill;
        private readonly string Defense;
        private readonly Skirmish Field;
        private readonly int Natural;
        // What the check loses against everyone, as for a favor that is hard to ask.
        public int Penalty;
        // What a listener who remembers the speaker for this action adds to their DC, as after a lie that failed.
        public int WarinessBonus;

        public SocialCheck(PlayerCharacter Speaker, string ActionName, string UsualSkill, string Defense)
        {
            this.Speaker = Speaker;
            this.ActionName = ActionName;
            this.UsualSkill = Speaker.Combat.GetUsableSkill(UsualSkill);
            this.Defense = Defense;
            Field = new Skirmish(TownLife.Game.Encounters.Relations);
            Field.Add(Speaker);
            Natural = RandomHelper.Next(20) + 1;
        }

        public StrikeDegree GetDegree(PlayerCharacter Listener)
        {
            Field.Add(Listener);
            SocialSkill UsedSkill = GetUsedSkill(Speaker, Listener, ActionName, UsualSkill);
            SpellUserCheck Check = new SpellUserCheck(Speaker, GetSkillPath(UsedSkill, UsualSkill), PlayerCharacter.CharacterStats.CHA, Defense, GetDefenseSkill(Listener), false, false);
            Check.ActionName = ActionName;
            Check.UntypedPenalty = Penalty;
            Check.WarinessMemory = ActionName;
            Check.WarinessBonus = WarinessBonus;
            if (UsedSkill == null)
            {
                Check.CircumstanceBonus = GetUsualSkillBonus(Speaker, Listener, ActionName);
            }
            else
            {
                Check.CircumstanceBonus = UsedSkill.SkillBonus;
            }

            int RumorBonus = GetRumorBonus(Listener);
            Check.CircumstanceBonus = Math.Max(Check.CircumstanceBonus, RumorBonus);
            Check.UntypedPenalty += Math.Max(0, -RumorBonus);
            StrikeDegree Degree = Check.Roll(Listener, Field, Natural);
            if (Degree == StrikeDegree.CriticalFailure && UsedSkill != null && UsedSkill.SparesAttitude)
            {
                return StrikeDegree.Failure;
            }

            return Degree;
        }

        // What the household had said about it in the town of the listener counts, for better or worse.
        private static int GetRumorBonus(PlayerCharacter Listener)
        {
            TownPerson Resident = WorkSchedule.GetPerson(Listener);
            if (Resident == null || Resident.Town < 0)
            {
                return 0;
            }

            return TownLife.Book.Towns[Resident.Town].Law.RumorBonus;
        }

        // The skill the speaker uses for the action. Listener: null when nobody in particular is asked.
        public static string GetSkill(PlayerCharacter Speaker, PlayerCharacter Listener, string ActionName, string UsualSkill)
        {
            return GetSkillPath(GetUsedSkill(Speaker, Listener, ActionName, UsualSkill), UsualSkill);
        }

        private static string GetSkillPath(SocialSkill UsedSkill, string UsualSkill)
        {
            if (UsedSkill == null)
            {
                return UsualSkill;
            }

            return UsedSkill.SkillPath;
        }

        // The skill the speaker does better with than with the usual one, or null.
        private static SocialSkill GetUsedSkill(PlayerCharacter Speaker, PlayerCharacter Listener, string ActionName, string UsualSkill)
        {
            SocialSkill BestSkill = null;
            int BestModifier = Speaker.Combat.GetSkillCheckModifier(UsualSkill) + GetUsualSkillBonus(Speaker, Listener, ActionName);
            foreach (SocialSkill KnownSkill in Speaker.SocialTraining.ListSkill)
            {
                int Modifier = Speaker.Combat.GetSkillCheckModifier(KnownSkill.SkillPath) + KnownSkill.SkillBonus;
                if (Modifier > BestModifier && WorksOn(KnownSkill, Speaker, Listener, ActionName))
                {
                    BestModifier = Modifier;
                    BestSkill = KnownSkill;
                }
            }

            return BestSkill;
        }

        private static int GetUsualSkillBonus(PlayerCharacter Speaker, PlayerCharacter Listener, string ActionName)
        {
            int BestBonus = 0;
            foreach (SocialSkill KnownSkill in Speaker.SocialTraining.ListSkill)
            {
                if (WorksOn(KnownSkill, Speaker, Listener, ActionName))
                {
                    BestBonus = Math.Max(BestBonus, KnownSkill.UsualSkillBonus);
                }
            }

            return BestBonus;
        }

        private static bool WorksOn(SocialSkill KnownSkill, PlayerCharacter Speaker, PlayerCharacter Listener, string ActionName)
        {
            if (!KnownSkill.IsFor(ActionName))
            {
                return false;
            }

            if (Listener == null)
            {
                return KnownSkill.IsForEveryone();
            }

            return KnownSkill.IsUsedOn(Speaker, Listener);
        }

        // The skill a wary listener can defend with, as someone who sees through lies because they tell so many. Empty for the usual defense only.
        private string GetDefenseSkill(PlayerCharacter Listener)
        {
            List<string> ListDefenseSkill = Listener.Combat.GetSubstituteSkills(ActionName + DefenseSuffix);
            if (ListDefenseSkill.Count == 0)
            {
                return string.Empty;
            }

            return ListDefenseSkill[0];
        }
    }
}
