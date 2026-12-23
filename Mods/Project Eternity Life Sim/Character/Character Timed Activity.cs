using Microsoft.Xna.Framework;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The activity a character spends minutes or hours on, one at a time. It stops when the character fights, falls, leaves, moves, gets busy elsewhere or no longer has
    // what the activity needs, and gives nothing then.
    public sealed class CharacterTimedActivity
    {
        private readonly PlayerCharacter Character;
        // Null while the character does none.
        private TimedActivity CurrentActivity;
        private Vector3 StartPosition;
        private MapInfo StartMap;
        private double EndHour;

        public CharacterTimedActivity(PlayerCharacter Character)
        {
            this.Character = Character;
        }

        public bool CanBegin()
        {
            return CurrentActivity == null && IsFree();
        }

        private bool IsFree()
        {
            return Character.Combat.CombatEncounter == null && Character.CurrentHP > 0 && !Character.Life.Away.Busy;
        }

        public void Begin(TimedActivity StartedActivity)
        {
            CurrentActivity = StartedActivity;
            StartPosition = Character.Position;
            StartMap = Character.SharedMapContex.CurrentMapInfo;
            EndHour = Character.SimHour + StartedActivity.Hours;
            Character.Logs.AddLog(StartedActivity.Name + " for " + WorldTimeText.GetText(StartedActivity.Hours) + ".");
        }

        public void Update()
        {
            if (CurrentActivity == null)
            {
                return;
            }

            bool HasMoved = Character.SharedMapContex.CurrentMapInfo != StartMap || Vector3.DistanceSquared(StartPosition, Character.Position) > 1f;
            if (HasMoved || !IsFree() || !CurrentActivity.CanGoOn(Character))
            {
                Interrupt();
                return;
            }

            if (Character.SimHour >= EndHour)
            {
                TimedActivity CompletedActivity = CurrentActivity;
                CurrentActivity = null;
                CompletedActivity.Complete(Character);
            }
        }

        public void Interrupt()
        {
            if (CurrentActivity != null)
            {
                Character.Logs.AddLog(CurrentActivity.Name + " interrupted.");
                CurrentActivity = null;
            }
        }

        // What the character does and the time it still takes, for the character page. Empty while it does nothing.
        public string GetProgress()
        {
            if (CurrentActivity == null)
            {
                return string.Empty;
            }

            return CurrentActivity.Name + ", " + WorldTimeText.GetText(EndHour - Character.SimHour) + " left";
        }
    }
}
