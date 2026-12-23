using System;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The arrow of a bow shot until it flies: the right hand takes it behind the shoulder, lays it on the bow and pulls the string with it.
    public sealed class BowDrawMotion
    {
        // When the hand does it in the Standing Draw Arrow clip. Prone Draw Arrow has the same arms.
        private const float TakeSeconds = .35f;
        private const float TurnSeconds = .45f;
        private const float NockSeconds = .55f;
        // The fingers close on the string and start to pull it.
        private const float HookSeconds = .7f;
        private const float PullSeconds = .85f;
        // Where the arrow lies on the bow, in the units of the body: on top of the fist, beside the wood.
        private const float RestHeight = .75f;
        private const float RestAside = .8f;
        // The hand that lays it there holds it higher, up to this.
        private const float LaidHeight = 3.2f;
        // The bow turns back in the fist once the string is let go.
        private const float SettleSeconds = .2f;

        // Which way the arrow points when it leaves the quiver, and when it passes beside the shoulder: right, up and ahead of the body.
        private static readonly Vector3 QuiverHeading = Vector3.Normalize(new Vector3(-.3f, -1f, -.15f));
        private static readonly Vector3 ShoulderHeading = Vector3.Normalize(new Vector3(.8f, -.2f, .5f));

        private readonly PlayerCharacter Owner;
        // How the pull turned the bow when it was last drawn, and how long ago the arrow left.
        private Quaternion PulledTurn;
        private float LooseSeconds;

        public BowDrawMotion(PlayerCharacter Owner)
        {
            this.Owner = Owner;
            PulledTurn = Quaternion.Identity;
            LooseSeconds = SettleSeconds;
        }

        public void Advance(float Seconds)
        {
            LooseSeconds += Seconds;
        }

        // True from the moment the hand has an arrow until the arrow leaves.
        public bool HasArrow(Weapon ShownWeapon)
        {
            return RangedStrikeMotion.IsBow(ShownWeapon) && Owner.Animation.IsStrikingWith(ShownWeapon) && Owner.Animation.BodyModel.AnimationSeconds >= TakeSeconds;
        }

        // Where the bow is while it turns back in the fist after a shot. BowWorld: where the fist holds it.
        public Matrix GetLooseWorld(Weapon ShownWeapon, Matrix BowWorld)
        {
            if (LooseSeconds >= SettleSeconds || !RangedStrikeMotion.IsBow(ShownWeapon))
            {
                return BowWorld;
            }

            float Settled = MathHelper.SmoothStep(0f, 1f, LooseSeconds / SettleSeconds);
            return Matrix.CreateFromQuaternion(Quaternion.Slerp(PulledTurn, Quaternion.Identity, Settled)) * BowWorld;
        }

        // Draws the bow as its string is held, and the arrow. BowWorld: where the bow is drawn.
        public void Draw(LifeSimRenderResources Resources, Weapon Bow, Matrix BowWorld, Matrix View, Matrix Projection, ModelLight Light, float Opacity)
        {
            WeaponVisual Visual = Bow.GetShownVisual();
            if (!Visual.HasString(Resources))
            {
                Visual.DrawAt(Resources, View, Projection, BowWorld, Light, Opacity);
                return;
            }

            Vector3 Middle = Visual.GetStringMiddle(Resources);
            Vector3 Rest = new Vector3(0f, RestHeight, RestAside) / Visual.Scale;
            Vector3 Fingers = GetFingers();
            float Seconds = Convert.ToSingle(Owner.Animation.BodyModel.AnimationSeconds);
            float Hooked = MathHelper.SmoothStep(0f, 1f, (Seconds - HookSeconds) / (PullSeconds - HookSeconds));

            // The pull turns the bow in the fist, until its string is in line with the fingers.
            Vector3 FingersOnBow = Vector3.Transform(Fingers, Matrix.Invert(BowWorld));
            float HandHeight = MathHelper.Clamp(FingersOnBow.Y, Rest.Y, LaidHeight / Visual.Scale);
            PulledTurn = Quaternion.Slerp(Quaternion.Identity, GetTurnToFingers(FingersOnBow, Rest.Y), Hooked);
            LooseSeconds = 0f;
            BowWorld = Matrix.CreateFromQuaternion(PulledTurn) * BowWorld;
            FingersOnBow = Vector3.Transform(Fingers, Matrix.Invert(BowWorld));

            // The arrow is laid with its end on the string, which the fingers reach when they come back.
            Rest.Y = MathHelper.Lerp(HandHeight, Rest.Y, Hooked);
            Vector3 Nock = new Vector3(Middle.X, Rest.Y, 0f);
            if (Hooked > 0f && FingersOnBow.X > Middle.X)
            {
                Nock = Vector3.Lerp(Nock, FingersOnBow, Hooked);
                Nock.X = FingersOnBow.X;
                Visual.DrawPulled(Resources, View, Projection, BowWorld, Light, Opacity, Nock);
            }
            else
            {
                Visual.DrawAt(Resources, View, Projection, BowWorld, Light, Opacity);
            }

            Vector3 End = Vector3.Transform(Nock, BowWorld);
            Vector3 Heading = Vector3.Normalize(Vector3.Transform(Rest, BowWorld) - End);
            float Laid = MathHelper.SmoothStep(0f, 1f, (Seconds - TurnSeconds) / (NockSeconds - TurnSeconds));
            if (Laid < 1f)
            {
                float Shouldered = MathHelper.SmoothStep(0f, 1f, (Seconds - TakeSeconds) / (TurnSeconds - TakeSeconds));
                Vector3 CarriedHeading = Vector3.Normalize(Vector3.Lerp(GetBodyHeading(QuiverHeading), GetBodyHeading(ShoulderHeading), Shouldered));
                Heading = Vector3.Normalize(Vector3.Lerp(CarriedHeading, Heading, Laid));
                End = Vector3.Lerp(Fingers, End, Laid);
            }

            DrawArrow(Resources, RangedStrikeMotion.GetMotion(Bow).GetProjectile(Bow), End, Heading, View, Projection, Light, Opacity);
        }

        private void DrawArrow(LifeSimRenderResources Resources, StrikeProjectile Arrow, Vector3 End, Vector3 Heading, Matrix View, Matrix Projection, ModelLight Light, float Opacity)
        {
            Vector3 Center = End + Heading * (Arrow.GetWorldLength(Resources, Owner.Animation.BodyScale) * .5f);
            Matrix World = Arrow.GetModelMatrix(Resources, Owner.Animation.BodyScale) * Matrix.CreateWorld(Center, Heading, Owner.WorldMatrix.Forward);
            Arrow.Visual.DrawAt(Resources, View, Projection, World, Light, Opacity);
        }

        // The turn that brings the end of an arrow at that height on the bow to the fingers.
        private static Quaternion GetTurnToFingers(Vector3 FingersOnBow, float ArrowHeight)
        {
            float Reach = MathF.Sqrt(MathF.Max(0f, FingersOnBow.LengthSquared() - ArrowHeight * ArrowHeight));
            Vector3 From = Vector3.Normalize(new Vector3(Reach, ArrowHeight, 0f));
            Vector3 To = Vector3.Normalize(FingersOnBow);
            Vector3 Axis = Vector3.Cross(From, To);
            return Quaternion.Normalize(new Quaternion(Axis, 1f + Vector3.Dot(From, To)));
        }

        // Between the two fingers that hold the string.
        private Vector3 GetFingers()
        {
            if (!Owner.Animation.HasBone("RightHandIndex2") || !Owner.Animation.HasBone("RightHandMiddle2"))
            {
                return Owner.Animation.GetBonePosition("RightHand");
            }

            return (Owner.Animation.GetBonePosition("RightHandIndex2") + Owner.Animation.GetBonePosition("RightHandMiddle2")) * .5f;
        }

        // Heading: right, up and ahead. A body looks toward +Z, with its right hand toward -X.
        private Vector3 GetBodyHeading(Vector3 Heading)
        {
            return Vector3.Normalize(Vector3.TransformNormal(new Vector3(-Heading.X, Heading.Y, Heading.Z), Owner.WorldMatrix));
        }
    }
}
