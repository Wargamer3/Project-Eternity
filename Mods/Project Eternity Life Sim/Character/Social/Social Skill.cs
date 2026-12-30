using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A skill someone can talk people round with instead of the one the action asks for, as a priest who asks those of their faith with Religion.
    public sealed class SocialSkill
    {
        // OfBackground: the listener has the background named by AudienceName. Impressed: the listener still remembers a success of the speaker with the skill named by it.
        public enum Audiences { Everyone, SameFaith, OfBackground, Impressed }

        public readonly string SkillPath;
        // A circumstance bonus to the check with this skill, and one to the check with the usual skill of the action.
        public readonly int SkillBonus;
        public readonly int UsualSkillBonus;
        // A critical failure doesn't make the listener think less of the speaker.
        public readonly bool SparesAttitude;
        private readonly List<string> ListActionName;
        private readonly Audiences Audience;
        private readonly string AudienceName;

        // ActionNames: separated by |, as Request|Coerce.
        public SocialSkill(string SkillPath, string ActionNames, int SkillBonus, int UsualSkillBonus, Audiences Audience, string AudienceName, bool SparesAttitude)
        {
            this.SkillPath = SkillPath;
            this.SkillBonus = SkillBonus;
            this.UsualSkillBonus = UsualSkillBonus;
            this.Audience = Audience;
            this.AudienceName = AudienceName;
            this.SparesAttitude = SparesAttitude;
            ListActionName = new List<string>(ActionNames.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));
        }

        public bool IsFor(string ActionName)
        {
            return ListActionName.Contains(ActionName);
        }

        // Whether it works with anyone, as when no one in particular is asked.
        public bool IsForEveryone()
        {
            return Audience == Audiences.Everyone;
        }

        public bool IsUsedOn(PlayerCharacter Speaker, PlayerCharacter Listener)
        {
            switch (Audience)
            {
                case Audiences.SameFaith:
                    return Speaker.Deity.RelativePath.Length > 0 && Speaker.Deity.RelativePath == Listener.Deity.RelativePath;

                case Audiences.OfBackground:
                    return Listener.Background.Name == AudienceName;

                case Audiences.Impressed:
                    return Listener.Combat.RememberedCreatures.Remembers(SocialTraining.GetImpressionMemory(AudienceName), Speaker, Listener.SimHour);

                default:
                    return true;
            }
        }
    }
}
