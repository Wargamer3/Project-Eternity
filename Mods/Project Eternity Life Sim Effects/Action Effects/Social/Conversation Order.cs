using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Sends someone to talk to a person, who waits for them.
    public static class ConversationOrder
    {
        // Returns false when the speaker can't get to the person.
        public static bool Give(string OrderName, Conversation Talk, ConversationStep Words, double Seconds)
        {
            PlayerCharacter Speaker = Talk.Speaker;
            List<AutomatedAction> ListStep = new List<AutomatedAction>();
            if (!Talk.AppendTravel(ListStep))
            {
                Speaker.Logs.AddLog(Speaker.Name + " can't get to " + Talk.Listener.Name + ".");
                return false;
            }

            ListStep.Add(Words);
            Talk.Begin(Seconds);
            Speaker.Orders.GiveOrder(OrderName, StanceSequence.Splice(Speaker.Movement.CurrentPose, ListStep));
            return true;
        }
    }
}
