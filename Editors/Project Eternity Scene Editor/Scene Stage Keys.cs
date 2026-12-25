using System.Collections.Generic;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.Editors.SceneEditor
{
    /// <summary>
    /// Finds and writes the keys of the shown frame for what the mouse moves on the stage: objects, their rotation and cameras. A key is made when there is none.
    /// </summary>
    public static class SceneStageKeys
    {
        public static bool HasRotationKey(CinematicScene Scene, string ObjectName)
        {
            foreach (CinematicScene SceneTimeline in Scene.GetAllTimelines())
            {
                foreach (SceneRotation RotationKey in SceneTimeline.ListRotation)
                {
                    if (RotationKey.ObjectName == ObjectName)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        public static bool HasPositionKey(CinematicScene Scene, string ObjectName)
        {
            foreach (CinematicScene SceneTimeline in Scene.GetAllTimelines())
            {
                foreach (SceneVectorKey PositionKey in SceneTimeline.ListPosition)
                {
                    if (PositionKey.ObjectName == ObjectName)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// The place of a model among those of the stage, the characters of the game after the scene's own; -1 when it isn't one.
        /// </summary>
        public static int GetStageModelIndex(CinematicScene Scene, string ModelName)
        {
            for (int M = 0; M < Scene.ListModel.Count; M++)
            {
                if (Scene.ListModel[M].Name == ModelName)
                {
                    return M;
                }
            }

            for (int W = 0; W < Scene.ListWorldModel.Count; W++)
            {
                if (Scene.ListWorldModel[W].Name == ModelName)
                {
                    return Scene.ListModel.Count + W;
                }
            }

            return -1;
        }

        public static string GetStageModelName(CinematicScene Scene, int ModelIndex)
        {
            if (ModelIndex < 0)
            {
                return string.Empty;
            }

            if (ModelIndex < Scene.ListModel.Count)
            {
                return Scene.ListModel[ModelIndex].Name;
            }

            return Scene.ListWorldModel[ModelIndex - Scene.ListModel.Count].Name;
        }

        public static SceneVectorKey GetKey(List<SceneVectorKey> ListKey, string ObjectName, int ShownFrame)
        {
            SceneVectorKey ShownKey = null;
            foreach (SceneVectorKey VectorKey in ListKey)
            {
                if (VectorKey.ObjectName == ObjectName && VectorKey.Frame == ShownFrame)
                {
                    ShownKey = VectorKey;
                }
            }

            return ShownKey;
        }

        /// <summary>
        /// The rotation an object has a key for on the shown frame, its attachment's own when it has one there; null without any.
        /// </summary>
        public static SceneRotation GetShownRotationKey(SceneEditedPlace Place, string ObjectName)
        {
            SceneAttachment ShownAttachment = GetShownAttachment(Place, ObjectName);
            if (ShownAttachment != null)
            {
                return ShownAttachment.GetRotationKey();
            }

            int ShownFrame = Place.GetEditedFrame();
            SceneRotation ShownKey = null;
            foreach (SceneRotation RotationKey in Place.GetEditedScene().ListRotation)
            {
                if (RotationKey.ObjectName == ObjectName && RotationKey.Frame == ShownFrame)
                {
                    ShownKey = RotationKey;
                }
            }

            return ShownKey;
        }

        public static SceneAttachment GetShownAttachment(SceneEditedPlace Place, string ObjectName)
        {
            return SceneAttachmentEdit.GetAttachment(Place.GetEditedScene(), ObjectName, Place.GetEditedFrame());
        }

        /// <summary>
        /// Moves an object on the shown frame, and gives back the entry that holds its place there.
        /// </summary>
        public static SceneEvent PlaceObject(SceneEditedPlace Place, string ObjectName, string Coordinates)
        {
            SceneAttachment PlacedAttachment = GetShownAttachment(Place, ObjectName);
            if (PlacedAttachment != null)
            {
                // The object is given its place on this very frame.
                PlacedAttachment.Position = Coordinates;
                return PlacedAttachment;
            }

            SceneVectorKey PositionKey = GetKey(Place.GetEditedScene().ListPosition, ObjectName, Place.GetEditedFrame());
            if (PositionKey == null)
            {
                PositionKey = new ScenePositionKey();
                AddKey(Place, PositionKey, ObjectName);
            }

            PositionKey.Coordinates = Coordinates;
            return PositionKey;
        }

        /// <summary>
        /// Turns an object on the shown frame, and gives back the entry that holds its rotation there.
        /// </summary>
        public static SceneEvent TurnObject(SceneEditedPlace Place, string ObjectName, SceneObjectTurn ObjectTurn)
        {
            SceneRotation RotationKey = GetShownRotationKey(Place, ObjectName);
            if (RotationKey == null)
            {
                RotationKey = new SceneRotation();
                RotationKey.Frame = Place.GetEditedFrame();
                RotationKey.ObjectName = ObjectName;
                RotationKey.Pitch = ObjectTurn.Pitch;
                RotationKey.Roll = ObjectTurn.Roll;
                RotationKey.AddToScene(Place.GetEditedScene());
            }

            RotationKey.Yaw = ObjectTurn.Yaw;
            SceneAttachment TurnedAttachment = GetShownAttachment(Place, ObjectName);
            if (TurnedAttachment != null)
            {
                return TurnedAttachment;
            }

            return RotationKey;
        }

        /// <summary>
        /// Moves a camera on the shown frame, and gives back the last key it wrote; null when the camera didn't move.
        /// </summary>
        public static SceneVectorKey PlaceCamera(SceneEditedPlace Place, SceneCameraDrag CameraDrag)
        {
            SceneVectorKey WrittenKey = null;
            if (CameraDrag.TargetMoved)
            {
                WrittenKey = GetKey(Place.GetEditedScene().ListCameraTarget, CameraDrag.CameraName, Place.GetEditedFrame());
                if (WrittenKey == null)
                {
                    WrittenKey = new SceneCameraTargetKey();
                    AddKey(Place, WrittenKey, CameraDrag.CameraName);
                }

                WrittenKey.Coordinates = CameraDrag.GetTargetCoordinates();
            }

            if (CameraDrag.PositionMoved)
            {
                WrittenKey = GetKey(Place.GetEditedScene().ListCameraPosition, CameraDrag.CameraName, Place.GetEditedFrame());
                if (WrittenKey == null)
                {
                    WrittenKey = new SceneCameraPositionKey();
                    AddKey(Place, WrittenKey, CameraDrag.CameraName);
                }

                WrittenKey.Coordinates = CameraDrag.GetPositionCoordinates();
            }

            return WrittenKey;
        }

        private static void AddKey(SceneEditedPlace Place, SceneVectorKey NewKey, string ObjectName)
        {
            NewKey.Frame = Place.GetEditedFrame();
            NewKey.ObjectName = ObjectName;
            NewKey.AddToScene(Place.GetEditedScene());
        }

        /// <summary>
        /// Gives a new camera the keys that show what a pose shows.
        /// </summary>
        public static void AddCamera(SceneEditedPlace Place, string CameraName, SceneCameraPose ShownPose)
        {
            SceneCameraPositionKey PositionKey = new SceneCameraPositionKey();
            PositionKey.Coordinates = CinematicScene.WriteVector(ShownPose.Position);
            AddKey(Place, PositionKey, CameraName);
            SceneCameraTargetKey TargetKey = new SceneCameraTargetKey();
            TargetKey.Coordinates = CinematicScene.WriteVector(ShownPose.Target);
            AddKey(Place, TargetKey, CameraName);
            SceneCameraLens LensKey = new SceneCameraLens();
            LensKey.Frame = Place.GetEditedFrame();
            LensKey.CameraName = CameraName;
            LensKey.FieldOfView = ShownPose.FieldOfView;
            LensKey.AddToScene(Place.GetEditedScene());
            if (ShownPose.Roll != 0)
            {
                SceneCameraRoll RollKey = new SceneCameraRoll();
                RollKey.Frame = Place.GetEditedFrame();
                RollKey.CameraName = CameraName;
                RollKey.Roll = ShownPose.Roll;
                RollKey.AddToScene(Place.GetEditedScene());
            }
        }

        /// <summary>
        /// Shows a camera from the shown frame on, and gives back the change that does it.
        /// </summary>
        public static SceneCameraCut SetCameraChange(SceneEditedPlace Place, string CameraName)
        {
            CinematicScene EditedScene = Place.GetEditedScene();
            int EditedFrame = Place.GetEditedFrame();
            SceneCameraCut CameraChange = EditedScene.GetCameraCut(EditedFrame);
            if (CameraChange == null || CameraChange.Frame != EditedFrame)
            {
                CameraChange = new SceneCameraCut();
                CameraChange.Frame = EditedFrame;
                EditedScene.ListCameraCut.Add(CameraChange);
            }

            CameraChange.CameraName = CameraName;
            return CameraChange;
        }

        /// <summary>
        /// Moves the place a model of the stage starts from.
        /// </summary>
        public static void PlaceStageModel(CinematicScene Scene, int ModelIndex, string Coordinates)
        {
            if (ModelIndex < Scene.ListModel.Count)
            {
                Scene.ListModel[ModelIndex].PositionText = Coordinates;
            }
            else
            {
                Scene.ListWorldModel[ModelIndex - Scene.ListModel.Count].PreviewPosition = Coordinates;
            }
        }

        /// <summary>
        /// Turns the way a model of the stage starts.
        /// </summary>
        public static void TurnStageModel(CinematicScene Scene, int ModelIndex, float Yaw)
        {
            if (ModelIndex < Scene.ListModel.Count)
            {
                Scene.ListModel[ModelIndex].Yaw = Yaw;
            }
            else
            {
                Scene.ListWorldModel[ModelIndex - Scene.ListModel.Count].PreviewYaw = Yaw;
            }
        }
    }
}
