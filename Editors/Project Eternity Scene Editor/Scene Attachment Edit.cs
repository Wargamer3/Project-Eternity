using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.Editors.SceneEditor
{
    /// <summary>
    /// Changes who holds an object without moving it on screen.
    /// </summary>
    public static class SceneAttachmentEdit
    {
        // Enough for the eye, and short enough to read.
        private const int PlaceDecimals = 4;

        /// <summary>
        /// Leaves the object where it is in the scene, in the space of the node that holds it from now on.
        /// </summary>
        private static void KeepPlace(SceneAttachment Attachment, Matrix ObjectWorld, Matrix HolderWorld)
        {
            Matrix Place = ObjectWorld * Matrix.Invert(HolderWorld);
            if (Place.Decompose(out Vector3 PlaceScale, out Quaternion PlaceRotation, out Vector3 PlacePosition))
            {
                Attachment.SetPlace(Round(PlacePosition), PlaceRotation, Round(PlaceScale));
                Attachment.Yaw = Round(Attachment.Yaw);
                Attachment.Pitch = Round(Attachment.Pitch);
                Attachment.Roll = Round(Attachment.Roll);
            }
        }

        private static Vector3 Round(Vector3 Coordinates)
        {
            return new Vector3(Round(Coordinates.X), Round(Coordinates.Y), Round(Coordinates.Z));
        }

        private static float Round(float Value)
        {
            // Adding zero takes the sign of a negative zero away.
            return MathF.Round(Value, PlaceDecimals) + 0f;
        }

        /// <summary>
        /// The attachment of an object on that frame of a timeline; null when it has none.
        /// </summary>
        public static SceneAttachment GetAttachment(CinematicScene Timeline, string ObjectName, int Frame)
        {
            SceneAttachment FoundAttachment = null;
            foreach (SceneAttachment Attachment in Timeline.ListAttachment)
            {
                if (Attachment.ObjectName == ObjectName && Attachment.Frame == Frame)
                {
                    FoundAttachment = Attachment;
                }
            }

            return FoundAttachment;
        }

        /// <summary>
        /// How many keys of its timeline still move the object after an attachment, before the next one.
        /// </summary>
        private static int CountLaterKeys(CinematicScene Timeline, SceneAttachment Attachment)
        {
            int NextFrame = int.MaxValue;
            foreach (SceneAttachment NextAttachment in Timeline.ListAttachment)
            {
                if (NextAttachment.ObjectName == Attachment.ObjectName && NextAttachment.Frame > Attachment.Frame)
                {
                    NextFrame = Math.Min(NextFrame, NextAttachment.Frame);
                }
            }

            List<SceneMovingKey> ListObjectKey = new List<SceneMovingKey>(Timeline.ListPosition);
            ListObjectKey.AddRange(Timeline.ListRotation);
            ListObjectKey.AddRange(Timeline.ListScale);
            int KeyCount = 0;
            foreach (SceneMovingKey ObjectKey in ListObjectKey)
            {
                if (ObjectKey.GetMovedName() == Attachment.ObjectName && ObjectKey.Frame > Attachment.Frame && ObjectKey.Frame < NextFrame)
                {
                    KeyCount++;
                }
            }

            return KeyCount;
        }

        /// <summary>
        /// Starts an attachment with what holds an object there already, where it already is. The preview shows that frame, without the attachment.
        /// </summary>
        public static void TakeHolder(CinematicPreview Preview, SceneAttachment NewAttachment, string ObjectName)
        {
            NewAttachment.HolderName = Preview.GetHolderName(ObjectName, out int HolderNodeIndex);
            NewAttachment.HolderNodeIndex = HolderNodeIndex;
            KeepPlace(NewAttachment, Preview.GetObjectPlace(ObjectName), Matrix.Identity);
        }

        /// <summary>
        /// Gives the object to another model or bone, without moving it on screen. The preview shows the frame of the attachment.
        /// </summary>
        public static void ChangeHolder(CinematicPreview Preview, SceneAttachment Attachment, string HolderName, int HolderNodeIndex)
        {
            Matrix ObjectWorld = Preview.GetObjectPlace(Attachment.ObjectName) * Preview.GetNodeWorld(Attachment.HolderName, Attachment.HolderNodeIndex);
            Attachment.HolderName = HolderName;
            Attachment.HolderNodeIndex = HolderNodeIndex;
            KeepPlace(Attachment, ObjectWorld, Preview.GetNodeWorld(HolderName, HolderNodeIndex));
        }

        /// <summary>
        /// The bone that holds the object, as the preview shows the holder; empty when the object follows the whole model.
        /// </summary>
        public static string GetHoldingBoneName(CinematicPreview Preview, SceneAttachment Attachment)
        {
            return GetBoneName(Preview, Attachment.HolderName, Attachment.HolderNodeIndex);
        }

        /// <summary>
        /// The name of a node of a model; empty for none.
        /// </summary>
        public static string GetBoneName(CinematicPreview Preview, string ModelName, int NodeIndex)
        {
            if (NodeIndex >= 0)
            {
                foreach (string BoneName in Preview.GetModelBoneNames(ModelName))
                {
                    if (Preview.GetModelNodeIndex(ModelName, BoneName) == NodeIndex)
                    {
                        return BoneName;
                    }
                }
            }

            return string.Empty;
        }

        /// <summary>
        /// The bone of the holder as the preview marks those of a gesture; null for an object let go.
        /// </summary>
        public static SceneGesture GetHolderMark(CinematicPreview Preview, SceneAttachment Attachment)
        {
            if (Attachment.HolderName.Length == 0)
            {
                return null;
            }

            SceneGesture HolderMark = new SceneGesture();
            HolderMark.ModelName = Attachment.HolderName;
            HolderMark.Bones = GetHoldingBoneName(Preview, Attachment);
            return HolderMark;
        }

        /// <summary>
        /// Says that a held object will not stay still in the hand: its keys go on moving it. Empty when it will.
        /// </summary>
        public static string GetWarning(CinematicScene Timeline, SceneAttachment Attachment)
        {
            if (Attachment.HolderName.Length == 0 || !Timeline.ListAttachment.Contains(Attachment))
            {
                return string.Empty;
            }

            int KeyCount = CountLaterKeys(Timeline, Attachment);
            if (KeyCount == 0)
            {
                return string.Empty;
            }

            return Attachment.ObjectName + " has " + KeyCount + " later keys that move it on its holder. Delete them to keep it still.";
        }

        /// <summary>
        /// Gives each object another model holds since an attachment one of its own on the first frame of a box, so it starts there in the same hands wherever the box goes.
        /// Returns the names of those objects.
        /// </summary>
        public static HashSet<string> FixStart(SceneMotion Motion, float StoryStart, CinematicScene BoxTimeline)
        {
            HashSet<string> SetHeldName = new HashSet<string>();
            foreach (SceneAttachment StoryAttachment in Motion.GetOrderedAttachments())
            {
                SceneAttachment ActiveAttachment = Motion.GetAttachment(StoryAttachment.ObjectName, StoryStart);
                if (ActiveAttachment == null || !SetHeldName.Add(StoryAttachment.ObjectName) || GetAttachment(BoxTimeline, StoryAttachment.ObjectName, 0) != null)
                {
                    continue;
                }

                SceneAttachment StartAttachment = ActiveAttachment.CopyTo(0);
                Vector4 StartPosition = StartAttachment.GetPositionKey().SamplePose(Motion, StoryStart);
                Vector4 StartScale = StartAttachment.GetScaleKey().SamplePose(Motion, StoryStart);
                Vector4 StartRotation = StartAttachment.GetRotationKey().SamplePose(Motion, StoryStart);
                StartAttachment.SetPlace(new Vector3(StartPosition.X, StartPosition.Y, StartPosition.Z), new Quaternion(StartRotation), new Vector3(StartScale.X, StartScale.Y, StartScale.Z));
                StartAttachment.AddToScene(BoxTimeline);
            }

            return SetHeldName;
        }
    }
}
