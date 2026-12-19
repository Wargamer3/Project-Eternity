using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The bot turns to the facing and puts the deployable down in front of it, paid by its team, once the short use is over.
    public class ArenaPlaceDeployableStep : LifeSimStep
    {
        const double UseSeconds = 0.3d;

        private readonly ArenaMatch Match;
        private readonly ArenaFighter Bot;
        private readonly ArenaDeployable Deployable;
        private readonly Vector2 Facing;

        public ArenaPlaceDeployableStep(PlayerCharacter Owner, ArenaMatch Match, ArenaFighter Bot, ArenaDeployable Deployable, Vector2 Facing)
            : base("Arena Place Deployable", Owner, UseSeconds)
        {
            this.Match = Match;
            this.Bot = Bot;
            this.Deployable = Deployable;
            this.Facing = Facing;
        }

        protected override void OnFinished()
        {
            Owner.RotationMatrix = Matrix.CreateRotationY(MathF.Atan2(Facing.X, Facing.Y));
            Match.PlaceDeployable(Bot, Deployable);
        }

        protected override AutomatedAction Copy()
        {
            return new ArenaPlaceDeployableStep(Owner, Match, Bot, Deployable, Facing);
        }
    }
}
