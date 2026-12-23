using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// One of the people of a map (NPC_INFO of npc_place4.cfg) at the place the story gives them: where they stand or walk, and where the party talks to
    /// them from.
    /// </summary>
    public class MapPerson
    {
        private enum PoseSteps { None, In, Hold, Out }

        /// <summary>
        /// The people's numbers among the characters of a scene start here, over those of the scenes' own characters.
        /// </summary>
        public const int FirstCharacter = 1000;

        private const string StandMotion = "立ち";
        private const string SitMotion = "座り";
        private const string WalkMotion = "歩き";
        private const string RunMotion = "走り";
        private const string PoseInMotion = "カメラ入り";
        private const string PoseMotion = "カメラ";
        private const string PoseOutMotion = "カメラ戻り";
        private const string PackFolder = "chara/";
        private const char NodeSeparator = ';';

        /// <summary>
        /// CVillagerMngr::Step: how near a place of their way counts as reached, and how much of a turn they take a tick.
        /// </summary>
        private const float ReachDistance = 10f;
        private const float TurnShare = 8f;
        private const float StepHeight = 15f;
        private const float PoseTurnShare = 4f;
        private const int PoseHoldTicks = 3;

        public readonly int Number;
        private readonly string PackPath;
        private readonly MapPersonPlace Place;

        /// <summary>
        /// NPC_INFO's shown and hidden frames: the people of one pack wear their helmet or not, and carry their own tool.
        /// </summary>
        private readonly string ShownNodes;
        private readonly string HiddenNodes;
        private int WayIndex;
        private int WaitTicksLeft;
        private PoseSteps PoseStep;
        private int UnseenTicks;

        public MapPerson(int Number, string PackName, string ShownNodes, string HiddenNodes, MapPersonPlace Place)
        {
            this.Number = Number;
            PackPath = PackFolder + PackName + BrightSky2Content.CharacterPackExtension;
            this.ShownNodes = ShownNodes;
            this.HiddenNodes = HiddenNodes;
            this.Place = Place;
            WayIndex = 0;
            WaitTicksLeft = 0;
            PoseStep = PoseSteps.None;
            UnseenTicks = 0;
        }

        /// <summary>
        /// The person's number among the characters of the scene.
        /// </summary>
        public int GetCharacter()
        {
            return FirstCharacter + Number;
        }

        private string GetStayMotion()
        {
            if (Place.IsSitting)
            {
                return SitMotion;
            }

            return StandMotion;
        }

        /// <summary>
        /// The person comes into the scene.
        /// </summary>
        public void Load(StoryEventScene Scene)
        {
            Scene.LoadPack(GetCharacter(), PackPath);
            StoryEventObject Person = Scene.GetCharacter(GetCharacter());
            if (Person == null)
            {
                return;
            }

            Person.SetPosition(Place.Position);
            Person.SetRotation(new Vector3(0f, Place.Facing, 0f));
            Person.SetShadow(Place.HasShadow);
            Person.SetMotion(GetStayMotion(), ActionMotion.Restart, StoryEventObject.OwnStep);
            ShowNodes(Person, ShownNodes, true);
            ShowNodes(Person, HiddenNodes, false);
        }

        private static void ShowNodes(StoryEventObject Person, string NodeNames, bool IsShown)
        {
            foreach (string NodeName in NodeNames.Split(NodeSeparator, StringSplitOptions.RemoveEmptyEntries))
            {
                Person.SetNodeShown(NodeName, IsShown);
            }
        }

        /// <summary>
        /// Where the party stands to talk to them.
        /// </summary>
        public Vector3 GetTalkPlace(StoryEventObject Person)
        {
            float Facing = Person.GetRotation().Y;
            return Person.GetPosition() + new Vector3((float)Math.Sin(Facing), 0f, (float)Math.Cos(Facing)) * Place.TalkReach;
        }

        /// <summary>
        /// CVillagerMngr::ExMode: Max's camera is on the person, who turns to it and poses.
        /// </summary>
        public void Pose(StoryEventObject Person, Vector3 CameraPosition)
        {
            if (!Person.HasMotion(PoseMotion))
            {
                return;
            }

            if (PoseStep == PoseSteps.None)
            {
                PoseStep = PoseSteps.In;
                Person.SetMotion(PoseInMotion, ActionMotion.Hold, StoryEventObject.OwnStep);
            }

            Vector3 ToCamera = CameraPosition - Person.GetPosition();
            Turn(Person, (float)Math.Atan2(ToCamera.X, ToCamera.Z), PoseTurnShare);
            UnseenTicks = 0;
        }

        /// <summary>
        /// The person takes the pose, holds it while the camera stays, then leaves it.
        /// </summary>
        private void StepPose(StoryEventObject Person)
        {
            ++UnseenTicks;
            if (PoseStep == PoseSteps.Hold)
            {
                SetMotion(Person, PoseMotion);
                if (UnseenTicks > PoseHoldTicks)
                {
                    PoseStep = PoseSteps.Out;
                    Person.SetMotion(PoseOutMotion, ActionMotion.Hold, StoryEventObject.OwnStep);
                }

                return;
            }

            if (!Person.CheckMotionEnd())
            {
                return;
            }

            if (PoseStep == PoseSteps.In)
            {
                PoseStep = PoseSteps.Hold;
                Person.SetMotion(PoseMotion, ActionMotion.Restart, StoryEventObject.OwnStep);
            }
            else
            {
                PoseStep = PoseSteps.None;
            }
        }

        /// <summary>
        /// One tick of the way they walk, or of their turn back to where they look once a talk is over.
        /// </summary>
        public void Step(StoryEventObject Person, DungeonCollision Collision)
        {
            if (PoseStep != PoseSteps.None)
            {
                StepPose(Person);
                return;
            }

            if (Place.ListStop.Count == 0)
            {
                Turn(Person, Place.Facing, TurnShare);
                SetMotion(Person, GetStayMotion());
                return;
            }

            if (WaitTicksLeft > 0)
            {
                --WaitTicksLeft;
                SetMotion(Person, StandMotion);
                return;
            }

            Vector3 Position = Person.GetPosition();
            Vector3 Way = Place.ListStop[WayIndex].Position - Position;
            Way.Y = 0f;
            if (Way.Length() < ReachDistance)
            {
                WaitTicksLeft = Place.ListStop[WayIndex].WaitTicks;
                WayIndex = (WayIndex + 1) % Place.ListStop.Count;
                return;
            }

            Position += Vector3.Normalize(Way) * Place.WalkSpeed;
            float GroundHeight;
            if (Collision.GetGroundHeight(Position, StepHeight, DungeonCollision.TownMode, out GroundHeight))
            {
                Position.Y = GroundHeight;
            }

            Person.SetPosition(Position);
            Turn(Person, (float)Math.Atan2(Way.X, Way.Z), TurnShare);
            if (Place.IsRunning)
            {
                SetMotion(Person, RunMotion);
            }
            else
            {
                SetMotion(Person, WalkMotion);
            }
        }

        private static void Turn(StoryEventObject Person, float Facing, float Share)
        {
            float OldFacing = Person.GetRotation().Y;
            Person.SetRotation(new Vector3(0f, MathHelper.WrapAngle(OldFacing + MathHelper.WrapAngle(Facing - OldFacing) / Share), 0f));
        }

        private static void SetMotion(StoryEventObject Person, string MotionName)
        {
            if (Person.GetMotionName() != MotionName)
            {
                Person.SetMotion(MotionName, 0, StoryEventObject.OwnStep);
            }
        }
    }
}
