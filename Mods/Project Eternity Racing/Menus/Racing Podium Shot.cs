using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A camera of the podium's matinee, one of InterpData_0's camera groups: the director cuts to it at its cut time, and its move track places it
    /// along its keys in Unreal's coordinates and turns it by its pitch and yaw in degrees, the euler track's Y and Z. Its field of view is the
    /// FOVAngle track's, in degrees across the camera's 16:9 frame.
    /// </summary>
    public class RacingPodiumShot
    {
        public readonly float CutTime;
        private readonly RacingMenuCurve XCurve;
        private readonly RacingMenuCurve YCurve;
        private readonly RacingMenuCurve ZCurve;
        private readonly RacingMenuCurve PitchCurve;
        private readonly RacingMenuCurve YawCurve;
        private readonly RacingMenuCurve FieldOfViewCurve;

        public RacingPodiumShot(float CutTime, RacingMenuCurve FieldOfViewCurve)
        {
            this.CutTime = CutTime;
            this.FieldOfViewCurve = FieldOfViewCurve;
            XCurve = new RacingMenuCurve();
            YCurve = new RacingMenuCurve();
            ZCurve = new RacingMenuCurve();
            PitchCurve = new RacingMenuCurve();
            YawCurve = new RacingMenuCurve();
        }

        public RacingPodiumShot AddKey(float KeyTime, Vector3 Location, float Pitch, float Yaw)
        {
            XCurve.AddKey(KeyTime, Location.X);
            YCurve.AddKey(KeyTime, Location.Y);
            ZCurve.AddKey(KeyTime, Location.Z);
            PitchCurve.AddKey(KeyTime, Pitch);
            YawCurve.AddKey(KeyTime, Yaw);
            return this;
        }

        /// <summary>
        /// A CIM_CurveUser or CIM_CurveBreak key, with the tangents it leaves with.
        /// </summary>
        public RacingPodiumShot AddUserKey(float KeyTime, Vector3 Location, float Pitch, float Yaw, Vector3 LocationTangent, float PitchTangent, float YawTangent)
        {
            XCurve.AddUserKey(KeyTime, Location.X, LocationTangent.X);
            YCurve.AddUserKey(KeyTime, Location.Y, LocationTangent.Y);
            ZCurve.AddUserKey(KeyTime, Location.Z, LocationTangent.Z);
            PitchCurve.AddUserKey(KeyTime, Pitch, PitchTangent);
            YawCurve.AddUserKey(KeyTime, Yaw, YawTangent);
            return this;
        }

        public Vector3 GetLocation(float ShotTime)
        {
            return new Vector3(XCurve.GetValue(ShotTime), YCurve.GetValue(ShotTime), ZCurve.GetValue(ShotTime));
        }

        public float GetPitch(float ShotTime)
        {
            return MathHelper.ToRadians(PitchCurve.GetValue(ShotTime));
        }

        public float GetYaw(float ShotTime)
        {
            return MathHelper.ToRadians(YawCurve.GetValue(ShotTime));
        }

        public float GetFieldOfView(float ShotTime)
        {
            return MathHelper.ToRadians(FieldOfViewCurve.GetValue(ShotTime));
        }
    }
}
