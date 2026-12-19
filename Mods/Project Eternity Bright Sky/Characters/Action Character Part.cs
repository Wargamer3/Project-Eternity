using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A part of the player's chain on the floor (a CActionChara SetRef hung from a frame of the chain): its model, its motion when it has
    /// motions, the sounds of its motions, its own turn about Y (SetRotation of the part: the ridepod's arm turning toward its target) and
    /// its world at the last pose, the parent frame's world turned by Turn. A part model that keeps its own copy of the frame it hangs from at
    /// its top (the arm's chn189 stands where the legs' body1 rests; every ridepod arm's first chain joint) has that copy's offset taken out
    /// (RootOffset), so the frame is counted once and the part follows only how the frame moves.
    /// </summary>
    public class ActionCharacterPart
    {
        public readonly PlayerCharacterPart Definition;
        public readonly CharacterModel Model;

        /// <summary>
        /// The part's motion, or null for a part without motions.
        /// </summary>
        public readonly ActionMotion Motion;
        public readonly ActionSoundCues SoundCues;

        public float Turn;
        public Matrix World;
        public Vector3 RootOffset;

        public ActionCharacterPart(PlayerCharacterPart Definition, CharacterModel Model)
        {
            this.Definition = Definition;
            this.Model = Model;

            Motion = null;
            if (Definition.ListMotion.Count > 0)
            {
                Motion = new ActionMotion(Definition.ListMotion, Definition.ListMotionName);
            }

            SoundCues = new ActionSoundCues(Definition.ListSoundCue);
            Turn = 0f;
            World = Matrix.Identity;
            RootOffset = Vector3.Zero;

            if (Definition.MovedFrame != string.Empty && Definition.PlaceFrame != string.Empty)
            {
                Model.SetNodePlace(Definition.MovedFrame, Definition.PlaceFrame);
            }
        }

        public string Name
        {
            get
            {
                return Definition.Name;
            }
        }
    }
}
