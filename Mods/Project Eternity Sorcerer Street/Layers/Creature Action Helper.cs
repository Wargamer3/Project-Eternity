using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>The board actions playing on the board's creatures. A creature with no action left is drawn at its normal size.</summary>
    public sealed class CreatureActionHelper
    {
        private readonly Dictionary<CreatureCard, CreatureAction> DicActionByCreature;

        public CreatureActionHelper()
        {
            DicActionByCreature = new Dictionary<CreatureCard, CreatureAction>();
        }

        public void StartAction(CreatureCard ActingCreature, CreatureAction Action)
        {
            DicActionByCreature[ActingCreature] = Action;
        }

        public void Update(GameTime GameTime)
        {
            List<CreatureCard> ListFinishedCreature = new List<CreatureCard>();
            foreach (KeyValuePair<CreatureCard, CreatureAction> ActiveActionEntry in DicActionByCreature)
            {
                ActiveActionEntry.Value.Update(GameTime);
                if (ActiveActionEntry.Value.IsFinished && !ActiveActionEntry.Value.LeavesCreatureHidden)
                {
                    ListFinishedCreature.Add(ActiveActionEntry.Key);
                }
            }

            foreach (CreatureCard FinishedCreature in ListFinishedCreature)
            {
                DicActionByCreature.Remove(FinishedCreature);
            }
        }

        public void StopAction(CreatureCard ActingCreature)
        {
            DicActionByCreature.Remove(ActingCreature);
        }

        public bool IsPlayingAction(CreatureCard ActingCreature)
        {
            CreatureAction ActiveAction;
            if (!DicActionByCreature.TryGetValue(ActingCreature, out ActiveAction))
            {
                return false;
            }

            return !ActiveAction.IsFinished;
        }

        public Vector3 GetScale(CreatureCard DrawnCreature)
        {
            CreatureAction DrawnAction;
            if (!DicActionByCreature.TryGetValue(DrawnCreature, out DrawnAction))
            {
                return Vector3.One;
            }

            return DrawnAction.GetScale();
        }
    }
}
