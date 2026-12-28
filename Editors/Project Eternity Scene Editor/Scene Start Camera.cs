using System.Collections.Generic;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.Editors.SceneEditor
{
    /// <summary>
    /// The camera a new scene starts with. It backs off to show everyone put on the stage, until it is moved by hand or the scene gets another one.
    /// </summary>
    public sealed class SceneStartCamera
    {
        private const string CameraName = "Camera 1";
        // The places it gave to the camera: anywhere else, someone moved it.
        private readonly HashSet<string> SetGivenPlace;

        public SceneStartCamera()
        {
            SetGivenPlace = new HashSet<string>();
            SetGivenPlace.Add(DescribePlace(CinematicScene.WriteVector(CinematicScene.DefaultCameraPosition), CinematicScene.WriteVector(CinematicScene.DefaultCameraTarget)));
        }

        /// <summary>
        /// Gives the first box of a new scene its camera.
        /// </summary>
        public static void AddTo(CinematicScene BoxTimeline)
        {
            SceneCameraPositionKey PositionKey = new SceneCameraPositionKey();
            PositionKey.ObjectName = CameraName;
            PositionKey.Coordinates = CinematicScene.WriteVector(CinematicScene.DefaultCameraPosition);
            PositionKey.AddToScene(BoxTimeline);
            SceneCameraTargetKey TargetKey = new SceneCameraTargetKey();
            TargetKey.ObjectName = CameraName;
            TargetKey.Coordinates = CinematicScene.WriteVector(CinematicScene.DefaultCameraTarget);
            TargetKey.AddToScene(BoxTimeline);
            SceneCameraCut CameraCut = new SceneCameraCut();
            CameraCut.CameraName = CameraName;
            CameraCut.AddToScene(BoxTimeline);
        }

        /// <summary>
        /// Whether the scene still only has that camera, where it was put.
        /// </summary>
        public bool IsUntouched(CinematicScene Scene)
        {
            int CutCount = 0;
            int KeyCount = 0;
            foreach (CinematicScene SceneTimeline in Scene.GetAllTimelines())
            {
                CutCount += SceneTimeline.ListCameraCut.Count;
                KeyCount += SceneTimeline.ListCameraPosition.Count + SceneTimeline.ListCameraTarget.Count;
            }

            CinematicScene FirstTimeline = Scene.ListBox[0].Timeline;
            if (CutCount != 1 || KeyCount != 2 || FirstTimeline.ListCameraPosition.Count != 1 || FirstTimeline.ListCameraTarget.Count != 1)
            {
                return false;
            }

            return SetGivenPlace.Contains(DescribePlace(FirstTimeline.ListCameraPosition[0].Coordinates, FirstTimeline.ListCameraTarget[0].Coordinates));
        }

        /// <summary>
        /// Moves the camera to a pose. It goes back to its first place with null, when nothing stands on the stage.
        /// </summary>
        public void Place(CinematicScene Scene, SceneCameraPose StagePose)
        {
            string Position = CinematicScene.WriteVector(CinematicScene.DefaultCameraPosition);
            string Target = CinematicScene.WriteVector(CinematicScene.DefaultCameraTarget);
            if (StagePose != null)
            {
                Position = CinematicScene.WriteVector(StagePose.Position);
                Target = CinematicScene.WriteVector(StagePose.Target);
            }

            CinematicScene FirstTimeline = Scene.ListBox[0].Timeline;
            FirstTimeline.ListCameraPosition[0].Coordinates = Position;
            FirstTimeline.ListCameraTarget[0].Coordinates = Target;
            SetGivenPlace.Add(DescribePlace(Position, Target));
        }

        private static string DescribePlace(string Position, string Target)
        {
            return Position + "\n" + Target;
        }
    }
}
