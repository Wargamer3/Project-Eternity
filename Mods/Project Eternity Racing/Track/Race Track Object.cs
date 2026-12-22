using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Numerics;
using System.Text.Json.Nodes;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// An object of a race track, read from its JSON object in the scenery's PE_race_tracks and written back into it as it is edited.
    /// Its location is in simulation units, and its rotation is Unreal's rotator, pitch, yaw and roll, 65536 to the turn.
    /// ObjectIndex is its place in its type's list, which the links and choices of the track name it by. The links leave the object toward
    /// its neighbors, the incoming links reach it from them, and the choices tell the bots which neighbor to take on the way to a checkpoint.
    /// Moving the object reshapes its links and the incoming ones.
    /// </summary>
    public class RaceTrackObject
    {
        public enum ObjectTypes { Checkpoint, WeaponGate, TrackGuide, PathNode, RepairBay, Beacon, PlayerStart, Camera }

        private const float RotatorUnitsPerRadian = 65536f / (2f * MathF.PI);
        /// <summary>
        /// Cosine of the pitch under which yaw and roll turn the object around the same axis.
        /// </summary>
        private const float VerticalCosPitch = 0.001f;

        public readonly ObjectTypes ObjectType;
        public readonly JsonObject ObjectContent;
        public readonly List<RaceTrackLink> ListLink;
        public readonly List<RaceTrackLink> ListIncomingLink;
        public readonly List<RaceTrackChoice> ListChoice;
        public int ObjectIndex;
        private Vector3 _Location;
        private int _Pitch;
        private int _Yaw;
        private int _Roll;
        private float _Scale;

        public Vector3 Location
        {
            get
            {
                return _Location;
            }
        }

        public RaceTrackObject(ObjectTypes ObjectType, int ObjectIndex, JsonObject ObjectContent)
        {
            this.ObjectType = ObjectType;
            this.ObjectIndex = ObjectIndex;
            this.ObjectContent = ObjectContent;

            ListLink = new List<RaceTrackLink>();
            ListIncomingLink = new List<RaceTrackLink>();
            ListChoice = new List<RaceTrackChoice>();
            _Location = RaceTrackLayout.ReadSimulationVector(ObjectContent["location"].AsArray());
            JsonArray ArrayRotation = ObjectContent["rotation"].AsArray();
            _Pitch = ArrayRotation[0].GetValue<int>();
            _Yaw = ArrayRotation[1].GetValue<int>();
            _Roll = ArrayRotation[2].GetValue<int>();
            _Scale = ObjectContent["scale"].GetValue<float>();
        }

        /// <summary>
        /// Moves the object, in simulation units, and shifts the spans of its links and the incoming ones by as much.
        /// </summary>
        public void SetLocation(Vector3 NewLocation)
        {
            Vector3 Movement = NewLocation - _Location;
            _Location = NewLocation;
            ObjectContent["location"] = RaceTrackLayout.CreateSceneVector(NewLocation);

            foreach (RaceTrackLink ActiveLink in ListLink)
            {
                ActiveLink.ShiftSpan(-Movement);
            }

            foreach (RaceTrackLink IncomingLink in ListIncomingLink)
            {
                IncomingLink.ShiftSpan(Movement);
            }
        }

        /// <summary>
        /// The text of a field of the object, or the default text when the object does not store it.
        /// </summary>
        public string GetText(string FieldName, string DefaultText)
        {
            if (!ObjectContent.ContainsKey(FieldName))
            {
                return DefaultText;
            }

            return ObjectContent[FieldName].GetValue<string>();
        }

        /// <summary>
        /// Whether a flag of the object is set, false when the object does not store it.
        /// </summary>
        public bool HasFlag(string FieldName)
        {
            if (!ObjectContent.ContainsKey(FieldName))
            {
                return false;
            }

            return ObjectContent[FieldName].GetValue<bool>();
        }

        /// <summary>
        /// The object's local axes in simulation space, as Unreal's FRotationMatrix builds them from the rotator: yaw about Z, then pitch, then roll about X.
        /// </summary>
        public void GetAxes(out Vector3 AxisX, out Vector3 AxisY, out Vector3 AxisZ)
        {
            float PitchAngle = _Pitch / RotatorUnitsPerRadian;
            float YawAngle = _Yaw / RotatorUnitsPerRadian;
            float RollAngle = _Roll / RotatorUnitsPerRadian;
            float SinPitch = MathF.Sin(PitchAngle);
            float CosPitch = MathF.Cos(PitchAngle);
            float SinYaw = MathF.Sin(YawAngle);
            float CosYaw = MathF.Cos(YawAngle);
            float SinRoll = MathF.Sin(RollAngle);
            float CosRoll = MathF.Cos(RollAngle);

            AxisX = new Vector3(CosPitch * CosYaw, CosPitch * SinYaw, SinPitch);
            AxisY = new Vector3(SinRoll * SinPitch * CosYaw - CosRoll * SinYaw, SinRoll * SinPitch * SinYaw + CosRoll * CosYaw, -SinRoll * CosPitch);
            AxisZ = new Vector3(-(CosRoll * SinPitch * CosYaw + SinRoll * SinYaw), CosYaw * SinRoll - CosRoll * SinPitch * SinYaw, CosRoll * CosPitch);
        }

        /// <summary>
        /// Turns the object so that GetAxes gives these local axes, in simulation space. An object facing straight up or down gets no roll.
        /// </summary>
        public void SetAxes(Vector3 AxisX, Vector3 AxisY, Vector3 AxisZ)
        {
            float CosPitch = MathF.Sqrt(AxisX.X * AxisX.X + AxisX.Y * AxisX.Y);
            float YawAngle = MathF.Atan2(AxisX.Y, AxisX.X);
            float RollAngle = MathF.Atan2(-AxisY.Z, AxisZ.Z);
            if (CosPitch < VerticalCosPitch)
            {
                YawAngle = MathF.Atan2(-AxisY.X, AxisY.Y);
                RollAngle = 0f;
            }

            _Pitch = GetRotatorUnits(MathF.Atan2(AxisX.Z, CosPitch));
            _Yaw = GetRotatorUnits(YawAngle);
            _Roll = GetRotatorUnits(RollAngle);
            WriteRotation();
        }

        private static int GetRotatorUnits(float Angle)
        {
            return (int)MathF.Round(Angle * RotatorUnitsPerRadian);
        }

        /// <summary>
        /// The horizontal direction of the object's yaw, in simulation space.
        /// </summary>
        public Vector3 GetYawDirection()
        {
            float YawAngle = _Yaw / RotatorUnitsPerRadian;

            return new Vector3(MathF.Cos(YawAngle), MathF.Sin(YawAngle), 0f);
        }

        /// <summary>
        /// The link from this object to the other one, or null when there is none.
        /// </summary>
        public RaceTrackLink GetLinkTo(RaceTrackObject EndObject)
        {
            foreach (RaceTrackLink ActiveLink in ListLink)
            {
                if (ActiveLink.EndObject == EndObject)
                {
                    return ActiveLink;
                }
            }

            return null;
        }

        private void WriteRotation()
        {
            JsonArray ArrayRotation = new JsonArray();
            ArrayRotation.Add(_Pitch);
            ArrayRotation.Add(_Yaw);
            ArrayRotation.Add(_Roll);
            ObjectContent["rotation"] = ArrayRotation;
        }

        #region Properties

        [Category("Location"),
        Description("Place of the object along Unreal's X axis, in simulation units.")]
        public float LocationX
        {
            get
            {
                return _Location.X;
            }
            set
            {
                SetLocation(new Vector3(value, _Location.Y, _Location.Z));
            }
        }

        [Category("Location"),
        Description("Place of the object along Unreal's Y axis, in simulation units.")]
        public float LocationY
        {
            get
            {
                return _Location.Y;
            }
            set
            {
                SetLocation(new Vector3(_Location.X, value, _Location.Z));
            }
        }

        [Category("Location"),
        Description("Height of the object, along Unreal's Z axis, in simulation units.")]
        public float LocationZ
        {
            get
            {
                return _Location.Z;
            }
            set
            {
                SetLocation(new Vector3(_Location.X, _Location.Y, value));
            }
        }

        [Category("Rotation"),
        Description("Unreal pitch of the object, 65536 to the turn. A checkpoint's gate turns with it."),
        DefaultValue(0)]
        public int Pitch
        {
            get
            {
                return _Pitch;
            }
            set
            {
                _Pitch = value;
                WriteRotation();
            }
        }

        [Category("Rotation"),
        Description("Unreal yaw of the object, 65536 to the turn. A player start's ship faces this way."),
        DefaultValue(0)]
        public int Yaw
        {
            get
            {
                return _Yaw;
            }
            set
            {
                _Yaw = value;
                WriteRotation();
            }
        }

        [Category("Rotation"),
        Description("Unreal roll of the object, 65536 to the turn."),
        DefaultValue(0)]
        public int Roll
        {
            get
            {
                return _Roll;
            }
            set
            {
                _Roll = value;
                WriteRotation();
            }
        }

        [Category("Scale"),
        Description("Scale of the object, times its class's draw scale. A checkpoint's gate and a trigger box grow with it."),
        DefaultValue(1f)]
        public float Scale
        {
            get
            {
                return _Scale;
            }
            set
            {
                _Scale = value;
                ObjectContent["scale"] = value;
            }
        }

        #endregion
    }
}
