using System;
using System.ComponentModel;
using System.Numerics;
using System.Text.Json.Nodes;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A link of a race track, the native reach spec: the way from one track object to another, as wide as its four widths, in simulation units,
    /// at each end on each side. As in the native reach specs, the Left widths are on the side of Perpendicular, (Direction.Y, -Direction.X) seen from above.
    /// Its shape is its span, from its start's anchor to its end's, and the direction, perpendicular and whole distance the native reach spec derives from it.
    /// An end that moves shifts the span by as much, so that a native span keeps the offset it has from the objects' locations.
    /// </summary>
    public class RaceTrackLink
    {
        public readonly RaceTrackObject StartObject;
        public readonly RaceTrackObject EndObject;
        public readonly JsonObject LinkContent;
        private float _StartLeftWidth;
        private float _StartRightWidth;
        private float _EndLeftWidth;
        private float _EndRightWidth;
        private Vector3 Span;

        public RaceTrackLink(RaceTrackObject StartObject, RaceTrackObject EndObject, JsonObject LinkContent)
        {
            this.StartObject = StartObject;
            this.EndObject = EndObject;
            this.LinkContent = LinkContent;

            _StartLeftWidth = LinkContent["startLeftWidth"].GetValue<float>();
            _StartRightWidth = LinkContent["startRightWidth"].GetValue<float>();
            _EndLeftWidth = LinkContent["endLeftWidth"].GetValue<float>();
            _EndRightWidth = LinkContent["endRightWidth"].GetValue<float>();
            Span = RaceTrackLayout.ReadSimulationVector(LinkContent["span"].AsArray());
        }

        /// <summary>
        /// The horizontal unit vector on the Left widths' side.
        /// </summary>
        public Vector3 GetPerpendicular()
        {
            return Vector3.Normalize(new Vector3(Span.Y, -Span.X, 0f));
        }

        /// <summary>
        /// The straight line between the objects, which the path costs add up, in simulation units.
        /// </summary>
        public float GetLength()
        {
            return Vector3.Distance(StartObject.Location, EndObject.Location);
        }

        /// <summary>
        /// The native distance is the span's length cut to a whole number.
        /// </summary>
        public void SetSpan(Vector3 NewSpan)
        {
            Span = NewSpan;
            LinkContent["distance"] = MathF.Floor(Span.Length());
            LinkContent["perpendicular"] = RaceTrackLayout.CreateSceneVector(GetPerpendicular());
            LinkContent["span"] = RaceTrackLayout.CreateSceneVector(Span);
            LinkContent["direction"] = RaceTrackLayout.CreateSceneVector(Vector3.Normalize(Span));
        }

        public void ShiftSpan(Vector3 Shift)
        {
            SetSpan(Span + Shift);
        }

        #region Properties

        [Category("Widths"),
        Description("Width on the Left side at the link's start, in simulation units.")]
        public float StartLeftWidth
        {
            get
            {
                return _StartLeftWidth;
            }
            set
            {
                _StartLeftWidth = value;
                LinkContent["startLeftWidth"] = value;
            }
        }

        [Category("Widths"),
        Description("Width on the Right side at the link's start, in simulation units.")]
        public float StartRightWidth
        {
            get
            {
                return _StartRightWidth;
            }
            set
            {
                _StartRightWidth = value;
                LinkContent["startRightWidth"] = value;
            }
        }

        [Category("Widths"),
        Description("Width on the Left side at the link's end, in simulation units.")]
        public float EndLeftWidth
        {
            get
            {
                return _EndLeftWidth;
            }
            set
            {
                _EndLeftWidth = value;
                LinkContent["endLeftWidth"] = value;
            }
        }

        [Category("Widths"),
        Description("Width on the Right side at the link's end, in simulation units.")]
        public float EndRightWidth
        {
            get
            {
                return _EndRightWidth;
            }
            set
            {
                _EndRightWidth = value;
                LinkContent["endRightWidth"] = value;
            }
        }

        #endregion
    }
}
