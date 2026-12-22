using System.Collections.Generic;
using System.Numerics;
using System.Text.Json.Nodes;
using ProjectEternity.Core.Scenery;
using XnaMatrix = Microsoft.Xna.Framework.Matrix;
using XnaVector3 = Microsoft.Xna.Framework.Vector3;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// What a scenery holds for the races, read from its glTF file's JSON and kept with it: its race tracks and their object classes
    /// from the scene's PE_race_tracks, its water volumes, the nodes whose PE_race_volume is of type water, and its reset volumes, those of type reset with autoReset.
    /// A reset volume without autoReset only raises the native ship's bOutOfBounds, which nothing reads, so the races leave it out.
    /// A scenery without race tracks has no layout and no classes. Save writes the edited tracks back into the file.
    /// The radar area is the ground the radar map pictures, from the tracks' radarArea, in simulation axes; a scenery without one frames each track by itself.
    /// </summary>
    public class RaceTrackScenery
    {
        private const string TracksExtensionName = "PE_race_tracks";
        private const string VolumeExtensionName = "PE_race_volume";
        private const string CollisionExtensionName = "PE_collision";
        private const string WaterVolumeType = "water";
        private const string ResetVolumeType = "reset";
        private const string RadarAreaField = "radarArea";
        private const string TracksField = "tracks";

        public readonly SceneryGlbDocument Document;
        public readonly RaceTrackObjectClass StartCheckpointClass;
        public readonly RaceTrackObjectClass CheckpointClass;
        public readonly RaceTrackObjectClass WeaponGateClass;
        public readonly RaceTrackObjectClass RepairBayClass;
        public readonly RaceTrackObjectClass TrackGuideClass;
        public readonly RaceTrackObjectClass CurvedTrackGuideClass;
        public readonly List<RaceTrackLayout> ListLayout;
        public readonly List<WaterVolume> ListWaterVolume;
        public readonly List<ResetVolume> ListResetVolume;
        public readonly bool HasRadarArea;
        public readonly Vector3 RadarAreaMin;
        public readonly Vector3 RadarAreaMax;

        public RaceTrackScenery(string FilePath)
        {
            Document = new SceneryGlbDocument(FilePath);
            ListLayout = new List<RaceTrackLayout>();
            ListWaterVolume = new List<WaterVolume>();
            ListResetVolume = new List<ResetVolume>();
            HasRadarArea = false;
            RadarAreaMin = Vector3.Zero;
            RadarAreaMax = Vector3.Zero;

            JsonObject TracksContent = Document.GetSceneExtension(TracksExtensionName);
            if (TracksContent != null)
            {
                JsonObject ObjectClasses = TracksContent["objectClasses"].AsObject();
                StartCheckpointClass = new RaceTrackObjectClass(ObjectClasses["startCheckpoint"].AsObject());
                CheckpointClass = new RaceTrackObjectClass(ObjectClasses["checkpoint"].AsObject());
                WeaponGateClass = new RaceTrackObjectClass(ObjectClasses["weaponGate"].AsObject());
                RepairBayClass = new RaceTrackObjectClass(ObjectClasses["repairBay"].AsObject());
                TrackGuideClass = new RaceTrackObjectClass(ObjectClasses["trackGuide"].AsObject());
                CurvedTrackGuideClass = new RaceTrackObjectClass(ObjectClasses["curvedTrackGuide"].AsObject());

                ReadLayouts(TracksContent);

                if (TracksContent.ContainsKey(RadarAreaField))
                {
                    JsonObject RadarAreaContent = TracksContent[RadarAreaField].AsObject();
                    HasRadarArea = true;
                    RadarAreaMin = RaceTrackLayout.ReadSimulationVector(RadarAreaContent["min"].AsArray());
                    RadarAreaMax = RaceTrackLayout.ReadSimulationVector(RadarAreaContent["max"].AsArray());
                }
            }

            ReadWaterVolumes();
            ReadResetVolumes();
        }

        private void ReadLayouts(JsonObject TracksContent)
        {
            foreach (JsonNode TrackContent in TracksContent[TracksField].AsArray())
            {
                ListLayout.Add(new RaceTrackLayout(TrackContent.AsObject()));
            }
        }

        public void Save()
        {
            Document.Save();
        }

        /// <summary>
        /// The JSON of the scenery's tracks as edited, empty for a scenery without race tracks.
        /// </summary>
        public string GetTracksText()
        {
            JsonObject TracksContent = Document.GetSceneExtension(TracksExtensionName);
            if (TracksContent == null)
            {
                return string.Empty;
            }

            return TracksContent[TracksField].ToJsonString();
        }

        /// <summary>
        /// Puts back tracks GetTracksText gave, with new layouts in place of the scenery's.
        /// </summary>
        public void RestoreTracks(string TracksText)
        {
            JsonObject TracksContent = Document.GetSceneExtension(TracksExtensionName);
            if (TracksContent == null)
            {
                return;
            }

            TracksContent[TracksField] = JsonNode.Parse(TracksText);
            ListLayout.Clear();
            ReadLayouts(TracksContent);
        }

        /// <summary>
        /// The object's trigger box, the class's trigger scaled by the class's draw scale and the object's scale, placed by the object.
        /// </summary>
        public static TriggerBox CreateTriggerBox(RaceTrackObject TrackObject, RaceTrackObjectClass ObjectClass)
        {
            float ObjectScale = ObjectClass.DrawScale * TrackObject.Scale;
            Vector3 LocalCenter = (ObjectClass.TriggerMin + ObjectClass.TriggerMax) * 0.5f * ObjectScale;
            Vector3 HalfSize = (ObjectClass.TriggerMax - ObjectClass.TriggerMin) * 0.5f * ObjectScale;
            Vector3 AxisX;
            Vector3 AxisY;
            Vector3 AxisZ;
            TrackObject.GetAxes(out AxisX, out AxisY, out AxisZ);
            Vector3 Center = TrackObject.Location + AxisX * LocalCenter.X + AxisY * LocalCenter.Y + AxisZ * LocalCenter.Z;

            return new TriggerBox(Center, AxisX, AxisY, AxisZ, HalfSize);
        }

        /// <summary>
        /// A water volume's box bounds the points of its shape set's convex shapes on the axes of its node.
        /// </summary>
        private void ReadWaterVolumes()
        {
            JsonObject CollisionContent = Document.GetSceneExtension(CollisionExtensionName);
            List<JsonObject> ListNode = new List<JsonObject>();
            List<XnaMatrix> ListNodeToScene = new List<XnaMatrix>();
            Document.GetSceneNodes(ListNode, ListNodeToScene);

            for (int N = 0; N < ListNode.Count; ++N)
            {
                JsonObject VolumeContent = SceneryGlbDocument.GetExtension(ListNode[N], VolumeExtensionName);
                if (VolumeContent == null || VolumeContent["type"].GetValue<string>() != WaterVolumeType)
                {
                    continue;
                }

                JsonObject ShapeSet = CollisionContent["shapeSets"][VolumeContent["shapeSet"].GetValue<int>()].AsObject();
                List<TriggerHull> ListHull = CreateVolumeHulls(ShapeSet, ListNodeToScene[N]);
                float RigidBodyDamping = VolumeContent["rigidBodyDamping"].GetValue<float>();
                float MaxDampingForce = VolumeContent["maxDampingForce"].GetValue<float>();
                string EntryEffect = VolumeContent["entryEffect"].GetValue<string>();
                string SplashEffect = VolumeContent["splashEffect"].GetValue<string>();
                string OutSplashEffect = VolumeContent["outSplashEffect"].GetValue<string>();
                ListWaterVolume.Add(new WaterVolume(ListHull, RigidBodyDamping, MaxDampingForce, EntryEffect, SplashEffect, OutSplashEffect));
            }
        }

        private void ReadResetVolumes()
        {
            JsonObject CollisionContent = Document.GetSceneExtension(CollisionExtensionName);
            List<JsonObject> ListNode = new List<JsonObject>();
            List<XnaMatrix> ListNodeToScene = new List<XnaMatrix>();
            Document.GetSceneNodes(ListNode, ListNodeToScene);

            for (int N = 0; N < ListNode.Count; ++N)
            {
                JsonObject VolumeContent = SceneryGlbDocument.GetExtension(ListNode[N], VolumeExtensionName);
                if (VolumeContent == null || VolumeContent["type"].GetValue<string>() != ResetVolumeType || !VolumeContent["autoReset"].GetValue<bool>())
                {
                    continue;
                }

                JsonObject ShapeSet = CollisionContent["shapeSets"][VolumeContent["shapeSet"].GetValue<int>()].AsObject();
                ListResetVolume.Add(new ResetVolume(CreateVolumeHulls(ShapeSet, ListNodeToScene[N])));
            }
        }

        /// <summary>
        /// One convex piece per shape of the set, its corners placed in the world.
        /// </summary>
        private List<TriggerHull> CreateVolumeHulls(JsonObject ShapeSet, XnaMatrix NodeToScene)
        {
            List<TriggerHull> ListHull = new List<TriggerHull>();

            foreach (JsonNode ShapeContent in ShapeSet["shapes"].AsArray())
            {
                XnaMatrix ShapeToScene = SceneryGlbDocument.GetLocalMatrix(ShapeContent.AsObject()) * NodeToScene;
                List<XnaVector3> ListWorldPoint = new List<XnaVector3>();
                foreach (XnaVector3 ShapePoint in Document.ReadVector3Accessor(ShapeContent["points"].GetValue<int>()))
                {
                    Vector3 WorldPoint = ShipSimulationSpace.ToWorldUnits(ToSimulationAxes(XnaVector3.Transform(ShapePoint, ShapeToScene)));
                    ListWorldPoint.Add(new XnaVector3(WorldPoint.X, WorldPoint.Y, WorldPoint.Z));
                }

                ListHull.Add(new TriggerHull(ListWorldPoint));
            }

            return ListHull;
        }

        /// <summary>
        /// The scenery's glTF axes hold Unreal's coordinates as (X, Z, Y), and the simulation axes hold them as they are.
        /// </summary>
        private static Vector3 ToSimulationAxes(XnaVector3 SceneVector)
        {
            return new Vector3(SceneVector.X, SceneVector.Z, SceneVector.Y);
        }
    }
}
