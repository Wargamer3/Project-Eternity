using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Online;
using ProjectEternity.GameScreens.LifeSimScreen;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// The steps of a creature along its way, as long as it is in the world. The way changes under its feet, so it never plans them.
    /// The walk of Life Sim compares each step of a planned path with all the buildings of the city, which is far too slow here.
    /// </summary>
    public sealed class WalkAlongWay : AutomatedAction
    {
        private const string StepName = "Walk Along Way";
        // A point of the way is behind it from this near.
        private const float ReachedDistance = 0.4f * PracticeMath.UnitsPerMeter;
        // Shares of the speed of a walk.
        private const float SlowestStrength = 0.6f;
        private const float FastestStrength = 9f;

        private readonly WalkedWay Way;

        public WalkAlongWay(PlayerCharacter Owner, WalkedWay Way)
            : base(StepName, Owner)
        {
            this.Way = Way;
        }

        public override void OnStarted()
        {
        }

        public override void OnCancel()
        {
        }

        public override bool Update(GameTime gameTime)
        {
            Vector3 ToNextPoint = GetNextPointOffset();
            float Strength = 0f;
            if (Way.ListPoint.Count > 0)
            {
                Strength = Math.Clamp(Way.Speed / Owner.Movement.BaseMoveSpeed, SlowestStrength, FastestStrength);
                ToNextPoint.Normalize();
            }

            Owner.Movement.Move(ToNextPoint, Strength, gameTime.ElapsedGameTime.TotalSeconds);
            return true;
        }

        // Zero at the end of the way.
        private Vector3 GetNextPointOffset()
        {
            Vector3 OwnPoint = ArenaGround.GetWorldPosition(Owner);
            while (Way.ListPoint.Count > 0)
            {
                Vector3 Offset = Way.ListPoint[0] - OwnPoint;
                Offset.Z = 0f;
                if (Offset.Length() > ReachedDistance)
                {
                    return Offset;
                }

                Way.ListPoint.RemoveAt(0);
            }

            return Vector3.Zero;
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override AutomatedAction Copy()
        {
            return new WalkAlongWay(Owner, Way);
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }

        public override void DrawIcon(CustomSpriteBatch g, Vector2 Position)
        {
        }
    }
}
