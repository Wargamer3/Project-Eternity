using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Scripts;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Checks whether the character who set off the event already watched the scene, to its end or by skipping it.
    public class ScenePlayedCondition : WorldCondition
    {
        private string _Scene;

        public ScenePlayedCondition(WorldLogic Logic)
            : base(Logic, "Scene played", new string[] { "Check" }, new string[] { "Yes", "No" })
        {
            _Scene = string.Empty;
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(_Scene);
        }

        public override void Load(BinaryReader BR)
        {
            _Scene = BR.ReadString();
        }

        public override void Update(int Index)
        {
            if (Logic.EventCharacter != null && Logic.EventCharacter.Story.ListPlayedScene.Contains(_Scene))
            {
                Logic.ExecuteFollowingScripts(this, 0);
            }
            else
            {
                Logic.ExecuteFollowingScripts(this, 1);
            }
        }

        public override MapScript CopyScript()
        {
            ScenePlayedCondition NewCondition = new ScenePlayedCondition(Logic);
            NewCondition._Scene = _Scene;
            return NewCondition;
        }

        #region Properties

        [CategoryAttribute("Scene"),
        DescriptionAttribute("The scene to look for, among those under Content/Scenes/Life Sim.")]
        public LogicListedName Scene
        {
            get
            {
                return new LogicListedName(LogicListedName.Sources.Scene, _Scene);
            }
            set
            {
                _Scene = value.Name;
            }
        }

        #endregion
    }
}
