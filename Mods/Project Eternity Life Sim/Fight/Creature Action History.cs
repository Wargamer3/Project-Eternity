using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What a creature did in the fight in progress: each action it used, and how far it moved by its own moves since its last turn started.
    public sealed class CreatureActionHistory
    {
        public readonly List<UsedAction> ListUsedAction;
        // Only the moves a spell on it watches count, from the moment the spell does.
        public float UnitsMovedThisRound;

        public CreatureActionHistory()
        {
            ListUsedAction = new List<UsedAction>();
        }

        // Its turn starts: a round counts the moves it makes from there, those of its reactions until its next turn included.
        public void StartRound()
        {
            UnitsMovedThisRound = 0f;
        }

        public void StartFight()
        {
            ListUsedAction.Clear();
            StartRound();
        }

        public void Note(CreatureAction StartedAction)
        {
            NamedAction NotedAction = NamedAction.CreateFrom(StartedAction);
            foreach (UsedAction EarlierAction in ListUsedAction)
            {
                if (EarlierAction.Action.Includes(NotedAction))
                {
                    EarlierAction.Uses++;
                    return;
                }
            }

            UsedAction FirstUse = new UsedAction(NotedAction);
            FirstUse.Uses = 1;
            ListUsedAction.Add(FirstUse);
        }

        // How many times it used the action, whatever the spell for one that names any of them.
        public int GetUses(NamedAction CountedAction)
        {
            int Uses = 0;
            foreach (UsedAction EarlierAction in ListUsedAction)
            {
                if (CountedAction.Includes(EarlierAction.Action))
                {
                    Uses += EarlierAction.Uses;
                }
            }

            return Uses;
        }
    }
}
