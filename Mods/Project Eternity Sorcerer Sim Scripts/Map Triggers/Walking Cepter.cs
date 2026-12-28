using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Scripts;
using ProjectEternity.GameScreens.LifeSimScreen;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    // Brings another sorcerer into the world, who walks back and forth along their way and plays duels for a stake. Set it off with World start. Continues through Won, Lost
    // or Left each time a duel ends that way for the sorcerer who played it. Continues through Refused when they have no way to walk. A test run in the world editor brings
    // nobody.
    public class WalkingCepterTrigger : WorldTrigger
    {
        private const int RefusedOutput = 3;

        private string _Cepter;
        private string _Way;

        public WalkingCepterTrigger(WorldLogic Logic)
            : base(Logic, "Walking Cepter", new string[] { "Bring" }, new string[] { "Won", "Lost", "Left", "Refused" })
        {
            _Cepter = string.Empty;
            _Way = string.Empty;
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(_Cepter);
            BW.Write(_Way);
        }

        public override void Load(BinaryReader BR)
        {
            _Cepter = BR.ReadString();
            _Way = BR.ReadString();
        }

        public override void Update(int Index)
        {
            List<Vector2> ListStop = GetStops();
            if (ListStop.Count == 0 || _Cepter.Length == 0)
            {
                Logic.ExecuteRefusedScripts(this, RefusedOutput, "The Cepter or the areas of their way are missing.");
                return;
            }

            if (Logic.IsTesting())
            {
                return;
            }

            foreach (Sorcerer PlayingSorcerer in PlayingSorcerers.GetSorcerers())
            {
                PlayingSorcerer.Cepters.Welcome(new Cepter(_Cepter), ListStop, new LogicCepterRun(Logic, this, PlayingSorcerer));
            }
        }

        // The middle of each area of the way, from the first number to the last one that exists.
        private List<Vector2> GetStops()
        {
            List<Vector2> ListStop = new List<Vector2>();
            WorldArea StopArea = GetStopArea(1);
            while (StopArea != null)
            {
                ListStop.Add(StopArea.GetCenter());
                StopArea = GetStopArea(ListStop.Count + 1);
            }

            return ListStop;
        }

        private WorldArea GetStopArea(int StopNumber)
        {
            return Logic.GetArea(_Way + " " + StopNumber);
        }

        public override MapScript CopyScript()
        {
            WalkingCepterTrigger NewTrigger = new WalkingCepterTrigger(Logic);
            NewTrigger._Cepter = _Cepter;
            NewTrigger._Way = _Way;
            return NewTrigger;
        }

        #region Properties

        [CategoryAttribute("Cepter"),
        DescriptionAttribute("The other sorcerer, a file of Content/Sorcerer Sim/Cepters without its extension, such as Rilara."),
        DefaultValueAttribute("")]
        public string Cepter
        {
            get
            {
                return _Cepter;
            }
            set
            {
                _Cepter = value;
            }
        }

        [CategoryAttribute("Cepter"),
        DescriptionAttribute("The name of the areas they walk between, without their number. With Rilara, they go from the area Rilara 1 to Rilara 2 and so on, then back. Nothing may stand between two areas that follow each other."),
        DefaultValueAttribute("")]
        public string Way
        {
            get
            {
                return _Way;
            }
            set
            {
                _Way = value;
            }
        }

        #endregion
    }
}
