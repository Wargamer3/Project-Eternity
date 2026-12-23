using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // How a character stands while a condition weighs on it: stunned, afraid, sick or worn out. The clips are in Tools/Blender/create_condition_stances.py.
    public sealed class ConditionIdleMotion
    {
        private readonly PlayerCharacter Character;
        // The condition that shows the most comes first, each with the clip that shows it.
        private readonly List<string> ListConditionName;
        private readonly List<string> ListClipPrefix;
        private string IdleClip;

        public ConditionIdleMotion(PlayerCharacter Character)
        {
            this.Character = Character;
            ListConditionName = new List<string> { "Stunned", "Frightened", "Sickened", "Fatigued" };
            ListClipPrefix = new List<string> { "Stunned Stance ", "Frightened Stance ", "Sickened Stance ", "Fatigued Stance " };
        }

        public bool OwnsPose()
        {
            return IdleClip != null && Character.Animation.BodyModel != null && Character.Animation.BodyModel.ActiveAnimationName == IdleClip;
        }

        // Follows the conditions of a character that stands still. True while this motion picks the clip of its body.
        public bool PlayClip(string HandsName, bool StandsStill)
        {
            string FoundClip = null;
            if (StandsStill)
            {
                FoundClip = GetConditionClip(HandsName);
            }

            if (FoundClip == null)
            {
                bool WasPosing = OwnsPose();
                IdleClip = null;
                if (WasPosing)
                {
                    Character.Animation.StartCombatTransition();
                }

                return false;
            }

            IdleClip = FoundClip;
            Character.Animation.HoldFightClip(IdleClip);
            return true;
        }

        private string GetConditionClip(string HandsName)
        {
            for (int C = 0; C < ListConditionName.Count; C++)
            {
                if (Character.Combat.FindCondition(ListConditionName[C]) != null)
                {
                    return CharacterAnimation.FindClip(Character.Animation.BodyModel, ListClipPrefix[C] + HandsName);
                }
            }

            return null;
        }
    }
}
