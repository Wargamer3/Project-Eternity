using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The body on its belly that rolls over to a side of it. Its clips are in Tools/Blender/create_crawling.py.
    public sealed class BellyRollMotion
    {
        private static readonly ClipWay UnarmedWay = new ClipWay(1.37f, .05f, new List<float>
            { 0f, 0f, .02f, .08f, .144f, .213f, .282f, .348f, .411f, .463f, .504f, .537f, .577f, .631f, .697f, .766f, .831f, .891f, .94f, .979f, .997f, 1f });
        private static readonly ClipWay ArmedWay = new ClipWay(1.40f, .05f, new List<float>
            { 0f, 0f, .02f, .062f, .108f, .167f, .23f, .29f, .357f, .422f, .479f, .53f, .588f, .656f, .732f, .806f, .87f, .923f, .96f, .985f, .997f, 1f });

        private readonly PlayerCharacter Character;
        private readonly CarryingClip UnarmedRoll;
        private readonly CarryingClip ArmedRoll;
        private CarryingClip Roll;

        public BellyRollMotion(PlayerCharacter Character)
        {
            this.Character = Character;
            UnarmedRoll = new CarryingClip(Character, UnarmedWay);
            ArmedRoll = new CarryingClip(Character, ArmedWay);
            Roll = UnarmedRoll;
        }

        // Starts reading the clips in the background.
        public void PrepareClips(string HandsName)
        {
            Character.Animation.BodyModel.PrepareAnimation(GetClip(HandsName, true));
            Character.Animation.BodyModel.PrepareAnimation(GetClip(HandsName, false));
        }

        // The body has the clip of the side, and it has been read.
        public bool CanBegin(string HandsName, bool GoesLeft)
        {
            string Clip = GetClip(HandsName, GoesLeft);
            return Clip != null && Character.Animation.BodyModel.HasReadAnimation(Clip);
        }

        public void Begin(string HandsName, bool GoesLeft)
        {
            Roll = ArmedRoll;
            if (HandsName == "Unarmed")
            {
                Roll = UnarmedRoll;
            }

            string Clip = GetClip(HandsName, GoesLeft);
            Character.Animation.PlayCombatMotion(Clip);
            Roll.Follow(Clip, 0f);
        }

        public bool IsRolling()
        {
            return Roll.IsPlaying();
        }

        // How fast the body rolls by itself, in units per second.
        public float GetSpeed()
        {
            return Roll.GetSpeed();
        }

        // Keeps the roll in step with the ground, after the body advanced its clip.
        public void PoseClip(float Seconds)
        {
            Roll.Pose(Seconds);
        }

        private string GetClip(string HandsName, bool GoesLeft)
        {
            string ClipName = "Belly Roll Right ";
            if (GoesLeft)
            {
                ClipName = "Belly Roll Left ";
            }

            return CharacterAnimation.FindClip(Character.Animation.BodyModel, ClipName + HandsName);
        }
    }
}
