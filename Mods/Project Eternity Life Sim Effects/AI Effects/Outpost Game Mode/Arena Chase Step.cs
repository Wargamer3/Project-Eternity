using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Runs after an enemy until its weapon reaches it, then stands facing it while the match swings for the bot. Plans the
    // path again as the enemy moves. Ends when either body dies or after GiveUpSeconds, so the bot chooses again.
    public class ArenaChaseStep : AutomatedAction
    {
        const double ReplanSeconds = 0.5d;

        private readonly ArenaFighter Bot;
        private readonly ArenaFighter Enemy;
        private readonly double GiveUpSeconds;
        private double ElapsedSeconds;
        private double ReplanRemaining;
        private FollowPath Path;

        public ArenaChaseStep(PlayerCharacter Owner, ArenaFighter Bot, ArenaFighter Enemy, double GiveUpSeconds)
            : base("Arena Chase", Owner)
        {
            this.Bot = Bot;
            this.Enemy = Enemy;
            this.GiveUpSeconds = GiveUpSeconds;
            ElapsedSeconds = 0d;
            ReplanRemaining = 0d;
            Path = null;
        }

        public override void OnStarted()
        {
            ElapsedSeconds = 0d;
            ReplanRemaining = 0d;
        }

        public override bool Update(GameTime gameTime)
        {
            double Seconds = gameTime.ElapsedGameTime.TotalSeconds;
            ElapsedSeconds += Seconds;
            if (Bot.IsDead() || Enemy.IsDead() || ElapsedSeconds >= GiveUpSeconds)
            {
                StopPath();
                return false;
            }

            if (ArenaSwingArc.IsWithinReach(Owner, Bot.Weapon, Enemy.Character))
            {
                StopPath();
                ArenaSwingArc.Face(Owner, Enemy.Character);
                return true;
            }

            ReplanRemaining -= Seconds;
            if (Path == null || ReplanRemaining <= 0d)
            {
                StopPath();
                ReplanRemaining = ReplanSeconds;
                Vector3 Goal = ArenaGround.GetLocalPosition(Owner, ArenaGround.GetWorldPosition(Enemy.Character));
                Path = Owner.Navigation.PlanPath(Owner.SharedMapContex.CurrentMapInfo, Goal, true);
                if (Path == null || Path.Segments.Count == 0)
                {
                    Path = null;
                    return false;
                }

                Path.OnStarted();
            }

            if (!Path.Update(gameTime))
            {
                Path = null;
            }

            return true;
        }

        private void StopPath()
        {
            if (Path != null)
            {
                Path.OnCancel();
                Path = null;
            }
        }

        public override void OnCancel()
        {
            StopPath();
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override AutomatedAction Copy()
        {
            return new ArenaChaseStep(Owner, Bot, Enemy, GiveUpSeconds);
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }

        public override void DrawIcon(CustomSpriteBatch g, Vector2 Position)
        {
        }
    }
}
