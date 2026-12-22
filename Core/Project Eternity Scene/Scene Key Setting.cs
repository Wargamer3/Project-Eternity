using System.ComponentModel;

namespace ProjectEternity.Core.Scene
{
    /// <summary>
    /// Something a scene file stores beside a key, on the frame of the key and after it. Once the whole scene is read, it goes to its key.
    /// </summary>
    public abstract class SceneKeySetting : SceneEvent
    {
        private int _Frame;
        public string KeyType;
        // The key's place among those of its type and frame.
        public int KeyIndex;

        protected SceneKeySetting(string SceneEventType, int Frame, string KeyType, int KeyIndex)
            : base(SceneEventType)
        {
            _Frame = Frame;
            this.KeyType = KeyType;
            this.KeyIndex = KeyIndex;
        }

        public override void AddToScene(CinematicScene Scene)
        {
            Scene.AddKeySetting(this);
        }

        public abstract void GiveToKey(SceneMovingKey MovingKey);

        #region Properties

        [Browsable(false)]
        public override int Frame
        {
            get
            {
                return _Frame;
            }
            set
            {
                _Frame = value;
            }
        }

        #endregion
    }
}
