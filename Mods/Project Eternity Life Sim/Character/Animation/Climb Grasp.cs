using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Where a hand of a climber is and how it is turned, on the map: its palm against the wall with its fingers over the edge, or flat on the top of the edge as the body goes over it.
    public sealed class ClimbGrasp
    {
        // From the edge to the wrist of a hand that only has the tips of its fingers on it, in meters of the body the clips are authored on.
        public const float TipsDrop = .15f;
        private const float TipsOut = .055f;
        // From the bones of the hand to its skin: of the palm, of the fingers over the edge, and of the hand that lies on the top.
        private const float PalmOut = .036f;
        private const float FingersOver = .012f;
        private const float HandOver = .034f;
        // The heel of the hand is that far behind the edge then.
        private const float HeelIn = .02f;
        // How far around the edge the hand turns, away from it.
        private const float TurnOut = .03f;
        // How far the fingers are bent from the palm, in radians.
        private const float OverBend = 1.4f;
        private const float FlatBend = .06f;

        public readonly Vector3 Wrist;
        // From the wrist to the knuckles, and which way the palm faces.
        public readonly Vector3 Forward;
        public readonly Vector3 Palm;
        public readonly float FingerBend;
        // How much of it the hand takes, over the one of its clip.
        public readonly float Share;

        public ClimbGrasp(Vector3 Wrist, Vector3 Forward, Vector3 Palm, float FingerBend, float Share)
        {
            this.Wrist = Wrist;
            this.Forward = Forward;
            this.Palm = Palm;
            this.FingerBend = FingerBend;
            this.Share = Share;
        }

        // Meter: how much of the world a meter of the clips is for that body. PalmUnits: from its wrist to its knuckles. TopShare: how far it is from holding the edge to lying on its top.
        public static ClimbGrasp Hold(WallGrip Grip, Vector3 Normal, float TopShare, float Meter, float PalmUnits)
        {
            Vector3 Tips = Grip.Place + Normal * (TipsOut * Meter + Grip.WallOut) - Vector3.UnitZ * (TipsDrop * Meter);
            float Turn = TopShare * (MathHelper.PiOver2 - Grip.TopSlope);
            Vector3 Forward = Vector3.UnitZ * MathF.Cos(Turn) - Normal * MathF.Sin(Turn);
            Vector3 Palm = -Normal * MathF.Cos(Turn) - Vector3.UnitZ * MathF.Sin(Turn);
            float FlatIn = HeelIn * Meter + PalmUnits * MathF.Cos(Grip.TopSlope);
            Vector3 KnucklesOver = Normal * (PalmOut * Meter + Grip.WallOut) + Vector3.UnitZ * (FingersOver * Meter);
            Vector3 KnucklesFlat = -Normal * FlatIn + Vector3.UnitZ * (HandOver * Meter + FlatIn * MathF.Tan(Grip.TopSlope));
            Vector3 Around = (Normal + Vector3.UnitZ) * (TurnOut * Meter * MathF.Sin(MathHelper.Pi * TopShare));
            Vector3 Wrist = Grip.Place + Vector3.Lerp(KnucklesOver, KnucklesFlat, TopShare) + Around - Forward * PalmUnits;
            float FingerBend = MathHelper.Lerp(Math.Max(FlatBend, OverBend - Grip.TopSlope), FlatBend, TopShare);
            return new ClimbGrasp(Vector3.Lerp(Tips, Wrist, Grip.FingerRoom), Forward, Palm, FingerBend, Grip.FingerRoom);
        }

        // The same hand elsewhere, with that much less of its turn.
        public ClimbGrasp MoveTo(Vector3 NewWrist, float KeptShare)
        {
            return new ClimbGrasp(NewWrist, Forward, Palm, FingerBend, Share * KeptShare);
        }
    }
}
