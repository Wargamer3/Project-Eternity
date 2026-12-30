using System.Collections.Generic;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.Editors.SceneEditor
{
    /// <summary>
    /// Writes the faces the scene gives its models: what a new one starts with, and what a face looks at.
    /// </summary>
    public static class SceneFaceEdit
    {
        /// <summary>
        /// Starts a face with the one its model has there already: nothing changes on screen until it is given another.
        /// </summary>
        public static void TakeFace(CinematicPreview Preview, SceneFace NewFace, string ModelName)
        {
            SceneFace ShownFace = Preview.GetShownFace(ModelName);
            if (ShownFace == null)
            {
                return;
            }

            NewFace.Expression = ShownFace.Expression;
            NewFace.ClosedBrows = ShownFace.ClosedBrows;
            NewFace.ClosedEyes = ShownFace.ClosedEyes;
            NewFace.ClosedMouth = ShownFace.ClosedMouth;
            NewFace.Blinks = ShownFace.Blinks;
            NewFace.LookAtName = ShownFace.LookAtName;
            NewFace.LookAtNodeIndex = ShownFace.LookAtNodeIndex;
            NewFace.LookYaw = ShownFace.LookYaw;
            NewFace.LookPitch = ShownFace.LookPitch;
            NewFace.LookAtPosition = ShownFace.LookAtPosition;
            NewFace.HeadTurn = ShownFace.HeadTurn;
        }

        /// <summary>
        /// Turns the eyes to a model clicked on the picture. Returns why it can't be, or an empty text.
        /// </summary>
        public static string LookAt(CinematicScene Scene, SceneFace Face, string ObjectName)
        {
            if (ObjectName.Length == 0)
            {
                return "Nothing there. Click a character or an object, or press Escape.";
            }

            if (ObjectName == Face.ModelName)
            {
                return Face.ModelName + " can't look at itself. Click another character or object, or press Escape.";
            }

            if (!SceneNames.GetStageModelNames(Scene).Contains(ObjectName))
            {
                return "The eyes follow a model or a camera, and " + ObjectName + " is an animation. Click a model, or press Escape.";
            }

            Face.LookAtName = ObjectName;
            Face.LookAtNodeIndex = -1;
            return string.Empty;
        }

        /// <summary>
        /// Gives each model the face it has there already on the first frame of a box, so it starts with it wherever the box goes. Returns the names of those models.
        /// </summary>
        public static List<string> FixStart(SceneMotion Motion, float StoryStart, CinematicScene BoxTimeline)
        {
            Dictionary<string, SceneFace> DicFaceByModelName = new Dictionary<string, SceneFace>();
            foreach (SceneFace StoryFace in Motion.GetOrderedFaces())
            {
                if (StoryFace.Frame <= StoryStart)
                {
                    DicFaceByModelName[StoryFace.ModelName] = StoryFace;
                }
            }

            foreach (SceneFace BoxFace in BoxTimeline.ListFace)
            {
                if (BoxFace.Frame == 0)
                {
                    DicFaceByModelName.Remove(BoxFace.ModelName);
                }
            }

            foreach (SceneFace ActiveFace in DicFaceByModelName.Values)
            {
                SceneFace StartFace = ActiveFace.CopyTo(0);
                StartFace.BlendFrames = 0;
                StartFace.AddToScene(BoxTimeline);
            }

            return new List<string>(DicFaceByModelName.Keys);
        }
    }
}
