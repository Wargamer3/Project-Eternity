using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What a story event moves by a number (CEoh): a character, a piece of the map or a picture. A kind of object that lacks something the event
    /// asks for, such as a picture's motion, ignores it as the game does.
    /// </summary>
    public abstract class StoryEventObject
    {
        /// <summary>
        /// The step of _EOH_SET_MOTION and _OBJS_SET_MOTION that keeps the motion's own.
        /// </summary>
        public const float OwnStep = -1f;

        public Vector3 Scale;

        /// <summary>
        /// A picture's colour and opacity, 128 full.
        /// </summary>
        public Vector4 Color;

        /// <summary>
        /// _CHARA_ACTIVE and _EOH_SET_SHOW: the object is in the scene, and drawn.
        /// </summary>
        public bool IsActive;
        public bool IsShown;

        /// <summary>
        /// Where the scene counts the object's places from: a character of a dungeon's scene stands by the floor's way in.
        /// </summary>
        public StoryEventOrigin Origin;

        private Vector3 Position;
        private Vector3 Rotation;

        protected StoryEventObject()
        {
            Scale = Vector3.One;
            Color = new Vector4(CharacterModel.FullIntensity);
            IsActive = true;
            IsShown = true;
            Origin = new StoryEventOrigin();
            Position = Vector3.Zero;
            Rotation = Vector3.Zero;
        }

        public virtual Vector3 GetPosition()
        {
            return Position;
        }

        public virtual void SetPosition(Vector3 NewPosition)
        {
            Position = NewPosition;
        }

        public virtual Vector3 GetRotation()
        {
            return Rotation;
        }

        public virtual void SetRotation(Vector3 NewRotation)
        {
            Rotation = NewRotation;
        }

        public virtual Vector3 GetScale()
        {
            return Scale;
        }

        public virtual void SetScale(Vector3 NewScale)
        {
            Scale = NewScale;
        }

        /// <summary>
        /// _EOH_SET_SHOW. Two handles may hold the same piece of the map: what one hides, the other shows again.
        /// </summary>
        public virtual void SetShown(bool IsNowShown)
        {
            IsShown = IsNowShown;
        }

        /// <summary>
        /// _EOH_SET_TRANSLATE: where a frame stands in its parent.
        /// </summary>
        public virtual void SetTranslation(Vector3 Translation)
        {
        }

        /// <summary>
        /// Puts what the object moves where the script left it. The handle of a piece of the map does it as it is given to something else.
        /// </summary>
        public virtual void Place()
        {
        }

        /// <summary>
        /// The object's place and angles as the scene's script counts them (CalcPosWorldCoord).
        /// </summary>
        public Vector3 GetScenePosition()
        {
            return Origin.GetScenePosition(GetPosition());
        }

        public void SetScenePosition(Vector3 ScenePosition)
        {
            SetPosition(Origin.GetWorldPosition(ScenePosition));
        }

        public Vector3 GetSceneRotation()
        {
            Vector3 SceneRotation = GetRotation();
            SceneRotation.Y = Origin.GetSceneAngle(SceneRotation.Y);
            return SceneRotation;
        }

        public void SetSceneRotation(Vector3 SceneRotation)
        {
            SceneRotation.Y = Origin.GetWorldAngle(SceneRotation.Y);
            SetRotation(SceneRotation);
        }

        public virtual void SetMotion(string MotionName, int Flags, float StepRate)
        {
        }

        public virtual void ResetMotion()
        {
        }

        public virtual void DriveMotion()
        {
        }

        /// <summary>
        /// _OBJS_CHENGE_STEP: how much of the new motion comes in a tick over the last one, all of it from 1.
        /// </summary>
        public virtual void SetMotionBlend(float BlendSpeed)
        {
        }

        /// <summary>
        /// _OBJS_SET_MOTION_NOW_TIME: the playing motion goes on from this many key frames after its first.
        /// </summary>
        public virtual void SetMotionTime(float Time)
        {
        }

        /// <summary>
        /// _OBJS_SET_STEP: how many key frames the playing motion goes on by each tick.
        /// </summary>
        public virtual void SetMotionStep(float StepRate)
        {
        }

        public virtual bool CheckMotionEnd()
        {
            return true;
        }

        public virtual string GetMotionName()
        {
            return string.Empty;
        }

        /// <summary>
        /// _GET_MOT_NOW_WAIT: how far the playing motion went, 1 at its end.
        /// </summary>
        public virtual float GetMotionProgress()
        {
            return 1f;
        }

        /// <summary>
        /// SetTexAnim: a texture animation by its name, on or off.
        /// </summary>
        public virtual void SetTextureAnimation(string GroupName, bool IsPlaying)
        {
        }

        public virtual void StopTextureAnimations()
        {
        }

        public virtual void SetNodeShown(string NodeName, bool IsNodeShown)
        {
        }

        public virtual bool IsNodeShown(string NodeName)
        {
            return true;
        }

        public virtual void SetShadow(bool HasShadow)
        {
        }

        /// <summary>
        /// SCENE_CHARA_NO_MODEL: only its shadow is drawn.
        /// </summary>
        public virtual void SetModelShown(bool IsModelShown)
        {
        }

        /// <summary>
        /// _EOH_SET_FOOT_SOUND_ID: the ground its steps sound on, -1 for none.
        /// </summary>
        public virtual void SetFootSound(int FootSound)
        {
        }

        /// <summary>
        /// _EOH_SET_SOUND_ID: the bank its motions' sounds come from.
        /// </summary>
        public virtual void SetSoundBank(string SoundBank)
        {
        }

        /// <summary>
        /// _SET_REFERENCE: the object hangs from a frame of another one, its position and rotation counted from it; null lets it go.
        /// </summary>
        public virtual void SetParent(StoryEventObject Parent, string ParentNodeName)
        {
        }

        public virtual Matrix GetNodeWorld(string NodeName)
        {
            return GetWorld();
        }

        public virtual bool HasMotion(string MotionName)
        {
            return false;
        }

        public virtual float GetBodyHeight()
        {
            return 0f;
        }

        /// <summary>
        /// GetEntryObjectPos(0): the middle of the body, or false for an object that names none.
        /// </summary>
        public virtual bool GetTargetPosition(out Vector3 TargetPosition)
        {
            TargetPosition = GetPosition();
            return false;
        }

        /// <summary>
        /// _EOH_SYNC_CHROBJ and _EOH_SET_ROT: a frame of the object turned on top of its motion.
        /// </summary>
        public virtual void TurnNode(string NodeName, Vector3 NodeRotation)
        {
        }

        /// <summary>
        /// Whether its motion plays no more (CHARA_MOTION_STATUS_NONE and _END).
        /// </summary>
        public virtual bool IsMotionOver()
        {
            return true;
        }

        /// <summary>
        /// The game turns a character by X, then Y, then Z.
        /// </summary>
        public Matrix GetWorld()
        {
            Vector3 Turn = GetRotation();
            return Matrix.CreateScale(Scale) * Matrix.CreateRotationX(Turn.X) * Matrix.CreateRotationY(Turn.Y) * Matrix.CreateRotationZ(Turn.Z)
                * Matrix.CreateTranslation(GetPosition());
        }

        /// <summary>
        /// _SET_CHARA_SHOW: shown or hidden, at once without a speed or little by little, by that part of it a tick.
        /// </summary>
        public virtual void Show(bool IsShown, float FadeSpeed)
        {
            this.IsShown = IsShown;
        }

        /// <summary>
        /// _SET_MODEL_LIGHT_SWITCH and _SET_MODEL_LIGHT_COLOR: the lights of the map, or a colour of its own, 128 full.
        /// </summary>
        public virtual void SetLight(bool IsLit, Vector3 LightColor)
        {
        }

        /// <summary>
        /// The object's own tick, once the event moved it.
        /// </summary>
        public virtual void Step(ActionSounds Sounds)
        {
        }

        public virtual void Dispose()
        {
        }
    }
}
