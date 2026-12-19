using System;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;
using SharpGLTF.Runtime;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The arrow of a bow Strike: it leaves the bow at full draw and flies to the target's chest, where it stays a moment on a hit,
    /// or flies past the target on a miss. Its ends are found where the bodies are drawn, so it follows the target that it struck.
    /// </summary>
    public sealed class ArrowFlight
    {
        // The arrow model points along -Z with a length of 1.
        public const string ModelPath = "Arrow.glb";
        const float ArrowLength = 0.75f * PracticeMath.UnitsPerMeter;
        // The share of the arrow behind its head when it stands in the target.
        const float StuckDepth = 0.15f;
        const float StuckSeconds = 1.5f;
        // A missed arrow flies this many times the distance to the target, aside from it.
        const float MissReach = 1.8f;
        const float MissAside = 0.5f * PracticeMath.UnitsPerMeter;
        // The rise of the arc at its middle, as a share of the distance flown.
        const float ArcRise = 0.03f;

        static readonly WeaponVisual ArrowVisual = new WeaponVisual { ModelPath = ModelPath };

        private readonly Weapon Bow;
        private readonly PlayerCharacter Target;
        private readonly bool HitsTarget;
        private readonly float ReleaseSeconds;
        private readonly float FlightSeconds;
        private float ElapsedSeconds;
        // Where the arrow left the bow and, for a miss, where it flies to, in absolute space, set where it is first drawn after its release.
        private bool IsReleased;
        private Vector3 StartAbsolute;
        private Vector3 MissEndAbsolute;

        public ArrowFlight(Weapon Bow, PlayerCharacter Target, bool HitsTarget, float ReleaseSeconds, float FlightSeconds)
        {
            this.Bow = Bow;
            this.Target = Target;
            this.HitsTarget = HitsTarget;
            this.ReleaseSeconds = ReleaseSeconds;
            this.FlightSeconds = FlightSeconds;
        }

        public void Advance(float Seconds)
        {
            ElapsedSeconds += Seconds;
        }

        public bool HasEnded()
        {
            if (HitsTarget)
            {
                return ElapsedSeconds >= ReleaseSeconds + FlightSeconds + StuckSeconds;
            }

            return ElapsedSeconds >= ReleaseSeconds + FlightSeconds * MissReach;
        }

        // Draws the arrow once it has left the bow, in the render frame of the bodies being drawn.
        public void Draw(PlayerCharacter Shooter, LifeSimRenderResources Resources, Matrix View, Matrix Projection, ModelLight Light)
        {
            if (ElapsedSeconds < ReleaseSeconds || HasEnded())
            {
                return;
            }

            Vector3 TargetChest = GetChest(Target);
            if (!IsReleased)
            {
                IsReleased = true;
                Vector3 Start = GetChest(Shooter);
                if (Bow.Visual != null && !string.IsNullOrWhiteSpace(Bow.Visual.ModelPath))
                {
                    Start = Shooter.Movement.TraversalEquipment.AttachmentWorld(Shooter, Bow.Visual, Shooter.WorldMatrix).Translation;
                }

                StartAbsolute = WorldAnchor.Absolute(Start);
                Vector3 Across = Vector3.Cross(TargetChest - Start, Vector3.Up);
                if (Across.LengthSquared() > 0.0001f)
                {
                    Across.Normalize();
                }
                MissEndAbsolute = WorldAnchor.Absolute(Start + (TargetChest - Start) * MissReach + Across * MissAside);
            }

            Vector3 From = WorldAnchor.Render(StartAbsolute);
            Vector3 To = TargetChest;
            float Share = Math.Min(1f, (ElapsedSeconds - ReleaseSeconds) / FlightSeconds);
            if (!HitsTarget)
            {
                To = WorldAnchor.Render(MissEndAbsolute);
                Share = Math.Min(1f, (ElapsedSeconds - ReleaseSeconds) / (FlightSeconds * MissReach));
            }

            float Rise = Vector3.Distance(From, To) * ArcRise;
            Vector3 Head = Vector3.Lerp(From, To, Share) + Vector3.Up * (4f * Rise * Share * (1f - Share));
            Vector3 Heading = To - From + Vector3.Up * (4f * Rise * (1f - 2f * Share));
            if (Heading.LengthSquared() < 0.0001f)
            {
                return;
            }

            Heading.Normalize();
            Vector3 Side = Vector3.Up;
            if (Math.Abs(Vector3.Dot(Heading, Vector3.Up)) > 0.99f)
            {
                Side = Vector3.Forward;
            }

            float BackShare = 0.5f;
            if (HitsTarget && Share >= 1f)
            {
                BackShare = 0.5f - StuckDepth;
            }

            Vector3 Center = Head - Heading * (ArrowLength * BackShare);
            ArrowVisual.DrawAt(Resources, View, Projection, Matrix.CreateScale(ArrowLength) * Matrix.CreateWorld(Center, Heading, Side), Light);
        }

        // The chest where the body was last drawn, from its upper spine bone, in the render frame of that body.
        static Vector3 GetChest(PlayerCharacter Body)
        {
            Vector3 Fallback = Body.WorldMatrix.Translation + Vector3.Up * (SpeechBubbles.HeadClearance * 0.7f);
            if (Body.Animation.BodyModel == null)
            {
                return Fallback;
            }

            foreach (NodeInstance ActiveNode in Body.Animation.BodyModel.Armature.LogicalNodes)
            {
                if (ActiveNode.Name == "Spine2" || (ActiveNode.Name != null && ActiveNode.Name.EndsWith(":Spine2", StringComparison.Ordinal)))
                {
                    System.Numerics.Vector3 BonePosition = ActiveNode.ModelMatrix.Translation;
                    return Vector3.Transform(new Vector3(BonePosition.X, BonePosition.Y, BonePosition.Z), Body.WorldMatrix);
                }
            }

            return Fallback;
        }
    }
}
