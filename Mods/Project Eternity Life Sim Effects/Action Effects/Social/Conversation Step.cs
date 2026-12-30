using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The minutes someone talks to the person in front of them, and what comes out of it at the end.
    public abstract class ConversationStep : LifeSimStep
    {
        protected readonly Conversation Talk;
        private bool IsConcluded;

        protected ConversationStep(string Name, Conversation Talk, double Seconds)
            : base(Name, Talk.Speaker, Seconds)
        {
            this.Talk = Talk;
        }

        protected abstract void Conclude();

        public override bool Update(GameTime gameTime)
        {
            if (IsConcluded)
            {
                return false;
            }

            if (!Talk.GoesOn() || !Talk.IsInReach())
            {
                Owner.Logs.AddLog(Talk.Listener.Name + " is gone.");
                Talk.End();
                IsConcluded = true;
                return false;
            }

            Conversation.TurnTo(Owner, Talk.Listener, gameTime.ElapsedGameTime.TotalSeconds);
            return base.Update(gameTime);
        }

        protected override void OnFinished()
        {
            if (!IsConcluded)
            {
                IsConcluded = true;
                Talk.End();
                Conclude();
            }
        }

        public override void OnCancel()
        {
            Talk.End();
            IsConcluded = true;
        }
    }
}
