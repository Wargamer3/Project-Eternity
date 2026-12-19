using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class SceneTransformInspector
    {
        SceneTransformEdit Edit;
        readonly SceneGroup Group;
        readonly MapInfo Chunk;
        readonly PlaySession Session;
        Vector3 Pivot;
        readonly double OriginX;
        readonly double OriginZ;
        readonly float StartYaw;
        readonly string StartYawText;
        readonly string LocalOrigin;
        // Pitch and roll fields appear only in full rotation, so the field arrays are rebuilt when the rotation choice changes.
        string[] ArrayLabels;
        string[] ArrayValues;
        readonly bool Resizable;
        readonly float StartPitch;
        readonly float StartRoll;
        readonly string StartPitchText;
        readonly string StartRollText;
        // Whether every selected piece is decorative, so the dialog offers full rotation besides the heading.
        readonly bool TiltAllowed;
        // Full rotation edits pitch and roll as well as the heading. Heading alone levels the pieces on apply.
        public bool FullRotation;
        bool ReplaceValue;
        Task<string> Keypad;
        readonly EditorTextPrompt TextPrompt;
        internal readonly bool GroupSelected;
        internal bool ReferencePivot;
        internal float GridSpacing;
        internal float AngleDegrees;
        internal bool Accepted;
        internal int FieldCount
        {
            get
            {
                return ArrayValues.Length;
            }
        }
        internal bool Absolute;
        internal bool Local;
        internal int Field;
        internal string Message;

        internal SceneTransformInspector(SceneGroup Group, MapInfo Chunk, PlaySession Session, float GridSpacing, float AngleDegrees, bool ReferencePivot, EditorTextPrompt TextPrompt)
        {
            this.TextPrompt = TextPrompt;
            this.Group = Group;
            this.Chunk = Chunk;
            this.Session = Session;
            this.GridSpacing = GridSpacing;
            this.AngleDegrees = AngleDegrees;
            this.ReferencePivot = ReferencePivot;
            GroupSelected = Group.DicSelected.Count > 1;
            Edit = CreateEdit();
            PlacedPiece Reference = Group.Reference;
            StartYaw = Reference.Angle;
            StartYawText = (StartYaw * 180d / Math.PI).ToString("0.######", CultureInfo.InvariantCulture);
            StartPitch = Reference.Pitch;
            StartRoll = Reference.Roll;
            StartPitchText = (StartPitch * 180d / Math.PI).ToString("0.######", CultureInfo.InvariantCulture);
            StartRollText = (StartRoll * 180d / Math.PI).ToString("0.######", CultureInfo.InvariantCulture);
            // A single piece shows its own position, unless it turns around the placed pivot like a group.
            bool OwnPosition = Group.DicSelected.Count == 1 && !Group.HasPivotPoint;
            if (OwnPosition && Reference.Structure != null)
            {
                LocalOrigin = "Structure origin";
                OriginX = Reference.Structure.OriginX;
                OriginZ = Reference.Structure.OriginY;
                Pivot = Reference.Position;
            }
            else
            {
                LocalOrigin = "Chunk origin";
                if (Chunk.MapMapContainer != null)
                {
                    OriginX = Chunk.MapMapContainer.OffsetX;
                    OriginZ = Chunk.MapMapContainer.OffsetY;
                }
                if (OwnPosition)
                {
                    Pivot = Reference.Position;
                }
                else
                {
                    Pivot = Group.TransformPivot(Chunk, PivotPiece());
                }
            }
            Resizable = Edit.CanResize();
            TiltAllowed = Edit.SupportsFullRotation();
            FullRotation = TiltAllowed && Reference.Body.HasTilt();
            ArrayLabels = BuildLabels();
            ArrayValues = new string[ArrayLabels.Length];
            if (Resizable)
            {
                ArrayValues[4] = Reference.Width.ToString("R", CultureInfo.InvariantCulture);
                ArrayValues[5] = Reference.Length.ToString("R", CultureInfo.InvariantCulture);
                ArrayValues[6] = Reference.Height.ToString("R", CultureInfo.InvariantCulture);
            }
            ArrayValues[FieldCount - 2] = GridSpacing.ToString("R", CultureInfo.InvariantCulture);
            ArrayValues[FieldCount - 1] = AngleDegrees.ToString("R", CultureInfo.InvariantCulture);
            ResetValues();
        }

        // X, Y and Z, yaw, the dimensions of a resizable piece, pitch and roll in full rotation, then grid step and snap angle last.
        string[] BuildLabels()
        {
            List<string> ListLabels = new List<string>();
            ListLabels.Add("X");
            ListLabels.Add("Y (up)");
            ListLabels.Add("Z");
            ListLabels.Add("Yaw (deg)");
            if (Resizable)
            {
                ListLabels.Add("Width");
                ListLabels.Add("Depth");
                ListLabels.Add("Height");
            }
            if (FullRotation)
            {
                ListLabels.Add("Pitch (deg)");
                ListLabels.Add("Roll (deg)");
            }
            ListLabels.Add("Grid step");
            ListLabels.Add("Snap angle (deg)");
            return ListLabels.ToArray();
        }

        // The pitch field follows yaw and the dimensions. Roll follows pitch.
        int PitchField()
        {
            if (Resizable)
            {
                return 7;
            }
            return 4;
        }

        public bool SupportsFullRotation()
        {
            return TiltAllowed;
        }

        public void SelectRotation(bool FullRotation)
        {
            if (!TiltAllowed || this.FullRotation == FullRotation)
            {
                return;
            }

            string[] ArrayPreviousValues = ArrayValues;
            this.FullRotation = FullRotation;
            ArrayLabels = BuildLabels();
            ArrayValues = new string[ArrayLabels.Length];
            for (int V = 0; V < PitchField(); V++)
            {
                ArrayValues[V] = ArrayPreviousValues[V];
            }
            ArrayValues[FieldCount - 2] = ArrayPreviousValues[ArrayPreviousValues.Length - 2];
            ArrayValues[FieldCount - 1] = ArrayPreviousValues[ArrayPreviousValues.Length - 1];
            Message = DefaultMessage();
            if (FullRotation)
            {
                ResetTiltValues();
                Focus(PitchField(), false);
            }
            else
            {
                Focus(0, false);
            }
        }

        void ResetTiltValues()
        {
            string PitchText = "0";
            string RollText = "0";
            if (Absolute)
            {
                PitchText = StartPitchText;
                RollText = StartRollText;
            }
            ArrayValues[PitchField()] = PitchText;
            ArrayValues[PitchField() + 1] = RollText;
        }

        string DefaultMessage()
        {
            string DefaultHint = "Tab changes field. Enter applies. Grid step and snap angle are used when Snap is on.";
            if (TiltAllowed && !FullRotation && Edit.HasTiltedPiece())
            {
                DefaultHint += " Heading levels the tilted pieces.";
            }
            return DefaultHint;
        }

        PlacedPiece PivotPiece()
        {
            if (GroupSelected && ReferencePivot)
            {
                return Group.Reference;
            }
            return null;
        }

        SceneTransformEdit CreateEdit()
        {
            return new SceneTransformEdit(Group, Chunk, Session, "exact scene transform", PivotPiece());
        }

        internal void SelectPivot(bool UseReference)
        {
            if (GroupSelected && ReferencePivot != UseReference)
            {
                ReferencePivot = UseReference;
                Edit = CreateEdit();
                Pivot = Group.TransformPivot(Chunk, PivotPiece());
                if (Absolute)
                {
                    ResetValues();
                }
            }
        }

        internal string Context()
        {
            if (Local)
            {
                if (Absolute)
                {
                    return LocalOrigin + " | world axes";
                }
                return "Selection axes | Y up";
            }
            return "World axes | Y up";
        }

        void ResetValues()
        {
            double X = 0d;
            double Z = 0d;
            double Height = 0d;
            string Yaw = "0";
            if (Absolute)
            {
                X = Pivot.X;
                Z = Pivot.Y;
                Height = Pivot.Z;
                Yaw = StartYawText;
                if (!Local)
                {
                    X += OriginX;
                    Z += OriginZ;
                }
            }
            ArrayValues[0] = X.ToString("R", CultureInfo.InvariantCulture);
            ArrayValues[1] = Height.ToString("R", CultureInfo.InvariantCulture);
            ArrayValues[2] = Z.ToString("R", CultureInfo.InvariantCulture);
            ArrayValues[3] = Yaw;
            if (FullRotation)
            {
                ResetTiltValues();
            }
            Message = DefaultMessage();
            Focus(0, false);
        }

        internal void SelectMode(bool Absolute)
        {
            if (this.Absolute != Absolute)
            {
                this.Absolute = Absolute;
                ResetValues();
            }
        }

        internal void SelectSpace(bool Local)
        {
            if (this.Local != Local)
            {
                this.Local = Local;
                ResetValues();
            }
        }

        internal string FieldText(int Index)
        {
            string Value = ArrayValues[Index];
            if (Index == Field)
            {
                Value += "|";
            }
            return ArrayLabels[Index] + "   " + Value;
        }

        internal void Focus(int Index, bool OpenKeypad)
        {
            Field = Index;
            ReplaceValue = true;
            if (OpenKeypad && !TextPrompt.IsShowing())
            {
                Keypad = TextPrompt.ShowNumber(ArrayLabels[Index], "Enter a signed number. Use a decimal point.", ArrayValues[Index]);
            }
        }

        internal void MoveFocus(bool Backward)
        {
            int Step = 1;
            if (Backward)
            {
                Step = -1;
            }
            Focus((Field + Step + ArrayValues.Length) % ArrayValues.Length, false);
        }

        internal bool ReadKeypad()
        {
            if (Keypad == null)
            {
                return false;
            }
            if (Keypad.IsCompleted)
            {
                if (Keypad.IsCompletedSuccessfully && Keypad.Result != null)
                {
                    ArrayValues[Field] = Keypad.Result;
                }
                Keypad = null;
            }
            return true;
        }

        internal void ReadKey(Keys Key, bool Control)
        {
            if (Control && Key == Keys.A)
            {
                ReplaceValue = true;
                return;
            }
            if (Control)
            {
                return;
            }
            string Value = ArrayValues[Field];
            if (Key == Keys.Back || Key == Keys.Delete)
            {
                if (ReplaceValue || Key == Keys.Delete)
                {
                    ArrayValues[Field] = "";
                }
                else if (Value.Length > 0)
                {
                    ArrayValues[Field] = Value.Substring(0, Value.Length - 1);
                }
                ReplaceValue = false;
                return;
            }
            string Character = NumberKey(Key);
            if (Character.Length == 0)
            {
                return;
            }
            if (ReplaceValue)
            {
                Value = "";
                ReplaceValue = false;
            }
            if (Value.Length < 32)
            {
                ArrayValues[Field] = Value + Character;
            }
        }

        static string NumberKey(Keys Key)
        {
            if (Key >= Keys.D0 && Key <= Keys.D9)
            {
                return (Key - Keys.D0).ToString(CultureInfo.InvariantCulture);
            }
            if (Key >= Keys.NumPad0 && Key <= Keys.NumPad9)
            {
                return (Key - Keys.NumPad0).ToString(CultureInfo.InvariantCulture);
            }
            switch (Key)
            {
                case Keys.OemMinus:
                case Keys.Subtract:
                    return "-";

                case Keys.OemPlus:
                case Keys.Add:
                    return "+";

                case Keys.OemPeriod:
                case Keys.Decimal:
                    return ".";

                case Keys.E:
                    return "e";

                default:
                    return "";
            }
        }

        static double WorldOffset(double Destination, float Start, double Origin)
        {
            if (Destination == Origin + Start)
            {
                return 0d;
            }
            return Destination - Origin - Start;
        }

        // Heading levels the pieces. Full rotation adds the entered tilt in Offset mode and sets it in Absolute mode.
        void SetTiltDestination(double PitchDegrees, double RollDegrees)
        {
            if (!FullRotation)
            {
                Edit.SetTilt(0f, 0f);
                return;
            }

            float Pitch = MathHelper.WrapAngle(Convert.ToSingle(PitchDegrees % 360d * Math.PI / 180d));
            float Roll = MathHelper.WrapAngle(Convert.ToSingle(RollDegrees % 360d * Math.PI / 180d));
            if (!Absolute)
            {
                Edit.AddTilt(Pitch, Roll);
                return;
            }

            bool PitchKept = PitchDegrees == double.Parse(StartPitchText, CultureInfo.InvariantCulture);
            bool RollKept = RollDegrees == double.Parse(StartRollText, CultureInfo.InvariantCulture);
            if (PitchKept && RollKept)
            {
                Edit.AddTilt(0f, 0f);
                return;
            }

            if (PitchKept)
            {
                Pitch = StartPitch;
            }
            if (RollKept)
            {
                Roll = StartRoll;
            }
            Edit.SetTilt(Pitch, Roll);
        }

        internal SceneTransformEdit Apply()
        {
            double[] ArrayNumbers = new double[ArrayValues.Length];
            for (int F = 0; F < ArrayValues.Length; F++)
            {
                if (!double.TryParse(ArrayValues[F], NumberStyles.Float, CultureInfo.InvariantCulture, out ArrayNumbers[F]) || !double.IsFinite(ArrayNumbers[F]))
                {
                    Message = "Enter a finite number for " + ArrayLabels[F] + ".";
                    Focus(F, false);
                    return null;
                }
            }
            int GridField = FieldCount - 2;
            int AngleField = FieldCount - 1;
            float Spacing = Convert.ToSingle(ArrayNumbers[GridField]);
            float Degrees = Convert.ToSingle(ArrayNumbers[AngleField]);
            if (!float.IsFinite(Spacing) || Spacing <= 0f)
            {
                Message = "Enter a positive grid step.";
                Focus(GridField, false);
                return null;
            }
            if (Degrees <= 0f || Degrees > 360f || MathHelper.ToRadians(Degrees) <= 0f)
            {
                Message = "Enter a snap angle greater than zero and at most 360 degrees.";
                Focus(AngleField, false);
                return null;
            }
            double X = ArrayNumbers[0];
            double Height = ArrayNumbers[1];
            double Z = ArrayNumbers[2];
            double Yaw = ArrayNumbers[3] % 360d * Math.PI / 180d;
            if (Absolute)
            {
                if (Local)
                {
                    X -= Pivot.X;
                    Z -= Pivot.Y;
                }
                else
                {
                    X = WorldOffset(X, Pivot.X, OriginX);
                    Z = WorldOffset(Z, Pivot.Y, OriginZ);
                }
                Height -= Pivot.Z;
                float DestinationYaw = MathHelper.WrapAngle(Convert.ToSingle(Yaw));
                Yaw = Convert.ToDouble(DestinationYaw) - MathHelper.WrapAngle(StartYaw);
                if (ArrayNumbers[3] == double.Parse(StartYawText, CultureInfo.InvariantCulture))
                {
                    Yaw = 0d;
                }
            }
            else if (Local)
            {
                double Cos = Math.Cos(StartYaw);
                double Sin = Math.Sin(StartYaw);
                double LocalX = X;
                X = LocalX * Cos - Z * Sin;
                Z = LocalX * Sin + Z * Cos;
            }
            if (!double.IsFinite(X) || !double.IsFinite(Height) || !double.IsFinite(Z))
            {
                Message = "The requested position is outside the scene coordinate range.";
                return null;
            }
            double Turn = Math.IEEERemainder(Yaw, 2d * Math.PI);
            Edit.SetNumericDestination(X, Z, Height, Turn);
            if (Resizable)
            {
                Vector3 Dimensions = new Vector3(Convert.ToSingle(ArrayNumbers[4]), Convert.ToSingle(ArrayNumbers[5]), Convert.ToSingle(ArrayNumbers[6]));
                if (!Edit.SetDimensions(Dimensions))
                {
                    Message = "Each changed dimension must be finite and at least one world unit.";
                    Focus(4, false);
                    return null;
                }
            }
            if (TiltAllowed)
            {
                SetTiltDestination(ArrayNumbers[PitchField()], ArrayNumbers[PitchField() + 1]);
            }
            bool Changed = Edit.HasChanges();
            if (Changed && !Edit.Switch())
            {
                Message = "The selection changed or a destination is unavailable.";
                return null;
            }
            GridSpacing = Spacing;
            AngleDegrees = Degrees;
            Accepted = true;
            if (Changed)
            {
                return Edit;
            }
            return null;
        }
    }
}
