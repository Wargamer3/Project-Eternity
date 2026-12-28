using System;
using Microsoft.Xna.Framework;
using ProjectEternity.GameScreens.LifeSimScreen;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// How someone who stands still turns to someone else, a little at each frame.
    /// </summary>
    public static class Turning
    {
        // The share of the turn made in a second.
        private const float TurnRate = 5f;

        public static void FacePerson(PlayerCharacter Body, PlayerCharacter FacedPerson, double Seconds)
        {
            Vector3 ToPerson = ArenaGround.GetWorldPosition(FacedPerson) - ArenaGround.GetWorldPosition(Body);
            float Yaw = MathF.Atan2(Body.RotationMatrix.M31, Body.RotationMatrix.M33);
            float Turn = MathHelper.WrapAngle(MathF.Atan2(ToPerson.X, ToPerson.Y) - Yaw);
            Body.RotationMatrix = Matrix.CreateRotationY(Yaw + Turn * Math.Min(1f, Convert.ToSingle(Seconds) * TurnRate));
        }
    }
}
