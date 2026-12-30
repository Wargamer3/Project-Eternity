using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The speaker chats with the person in front of them, and with those around when they are good at it.
    public sealed class MakeImpressionStep : ConversationStep
    {
        private readonly ImpressionRules Rules;
        private readonly double Seconds;
        // How long the speaker talks for a second check, once a quick one failed.
        private readonly double UsualSeconds;

        public MakeImpressionStep(Conversation Talk, ImpressionRules Rules, double Seconds, double UsualSeconds)
            : base(MakeImpressionEffect.ActionName, Talk, Seconds)
        {
            this.Rules = Rules;
            this.Seconds = Seconds;
            this.UsualSeconds = UsualSeconds;
        }

        protected override void Conclude()
        {
            SocialCheck Check = Rules.CreateCheck(Owner);
            List<PlayerCharacter> ListListener = Rules.GetListeners(Talk);
            StrikeDegree FirstDegree = Check.GetDegree(Talk.Listener);
            if (FirstDegree < StrikeDegree.Success && Seconds < UsualSeconds && Owner.SocialTraining.TriesAgain(MakeImpressionEffect.ActionName))
            {
                Owner.Logs.AddLog(Owner.Name + " takes the time to talk with " + Talk.Listener.Name + ".");
                Conversation LongerTalk = new Conversation(Owner, Talk.Listener);
                ConversationOrder.Give(MakeImpressionEffect.ActionName, LongerTalk, new MakeImpressionStep(LongerTalk, Rules, UsualSeconds, UsualSeconds), UsualSeconds);
                return;
            }

            Rules.Apply(Owner, Talk.Listener, FirstDegree);
            for (int L = 1; L < ListListener.Count; L++)
            {
                Rules.Apply(Owner, ListListener[L], Check.GetDegree(ListListener[L]));
            }
        }

        protected override AutomatedAction Copy()
        {
            return new MakeImpressionStep(Talk, Rules, Seconds, UsualSeconds);
        }
    }
}
