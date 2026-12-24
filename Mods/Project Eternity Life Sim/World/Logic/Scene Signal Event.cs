using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Scripts;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Scene signal: fires when a scene that Play scene started reaches the named signal. The scene goes on at once. A player who skips the scene
    // skips its signals too, so what must happen in any case goes after Ended of Play scene.
    public class SceneSignalEvent : MapEvent
    {
        private readonly WorldLogic Logic;
        private string _Signal;

        public SceneSignalEvent(WorldLogic Logic)
            : base(140, 70, WorldLogic.EventSceneSignal, new string[0], new string[] { "Reached" })
        {
            this.Logic = Logic;
            _Signal = string.Empty;
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(_Signal);
        }

        public override void Load(BinaryReader BR)
        {
            _Signal = BR.ReadString();
        }

        public override bool IsValid()
        {
            return Logic.EventSignal == _Signal;
        }

        public override MapScript CopyScript()
        {
            SceneSignalEvent NewEvent = new SceneSignalEvent(Logic);
            NewEvent._Signal = _Signal;
            return NewEvent;
        }

        #region Properties

        [CategoryAttribute("Signal"),
        DescriptionAttribute("The signal the scene must reach, among those of the scenes under Content/Scenes/Life Sim.")]
        public LogicListedName Signal
        {
            get
            {
                return new LogicListedName(LogicListedName.Sources.Signal, _Signal);
            }
            set
            {
                _Signal = value.Name;
            }
        }

        #endregion
    }
}
