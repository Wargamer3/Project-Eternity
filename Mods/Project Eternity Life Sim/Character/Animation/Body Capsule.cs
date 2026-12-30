using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A limb or the trunk of a body, as thick all along, which what swings around it does not go through.
    public sealed class BodyCapsule
    {
        private readonly Vector3 First;
        private readonly Vector3 Last;
        private readonly float Radius;

        public BodyCapsule(Vector3 First, Vector3 Last, float Radius)
        {
            this.First = First;
            this.Last = Last;
            this.Radius = Radius;
        }

        // The nearest place out of it. The same place when it isn't in it.
        public Vector3 PushOut(Vector3 Place)
        {
            Vector3 Line = Last - First;
            float Share = Math.Clamp(Vector3.Dot(Place - First, Line) / Math.Max(.0001f, Line.LengthSquared()), 0f, 1f);
            Vector3 Nearest = First + Line * Share;
            Vector3 Out = Place - Nearest;
            float Distance = Out.Length();
            if (Distance >= Radius || Distance < .0001f)
            {
                return Place;
            }

            return Nearest + Out * (Radius / Distance);
        }
    }
}
