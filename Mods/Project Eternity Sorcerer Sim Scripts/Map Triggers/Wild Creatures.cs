using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Scripts;
using ProjectEternity.GameScreens.LifeSimScreen;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    // Opens a habitat: an area of the world where one kind of creature lives from now on, whenever a sorcerer comes near. Set it off with World start. Several of them can share
    // an area. Continues through Captured, Beaten or Escaped each time one of the creatures leaves a fight that way, and through Lost when the sorcerer falls, for that
    // sorcerer.
    // Continues through Refused when the area or the creature is missing. A test run in the world editor opens nothing.
    public class WildCreaturesTrigger : WorldTrigger
    {
        private const int RefusedOutput = 4;

        private WildKind _Kind;
        private string _Area;

        public WildCreaturesTrigger(WorldLogic Logic)
            : base(Logic, "Wild creatures", new string[] { "Open" }, new string[] { "Captured", "Beaten", "Lost", "Escaped", "Refused" })
        {
            _Kind = new WildKind();
            _Area = string.Empty;
        }

        public override void Save(BinaryWriter BW)
        {
            _Kind.Write(BW);
            BW.Write(_Area);
        }

        public override void Load(BinaryReader BR)
        {
            _Kind = new WildKind(BR);
            _Area = BR.ReadString();
        }

        public override void Update(int Index)
        {
            WorldArea Habitat = Logic.GetArea(_Area);
            if (Habitat == null || _Kind.BestiaryPath.Length == 0)
            {
                Logic.ExecuteRefusedScripts(this, RefusedOutput, "The area or the creature is missing.");
                return;
            }

            if (Logic.IsTesting())
            {
                return;
            }

            foreach (Sorcerer PlayingSorcerer in PlayingSorcerers.GetSorcerers())
            {
                PlayingSorcerer.Wildlife.Settle(_Kind, Habitat, new LogicHabitatRun(Logic, this, PlayingSorcerer, Habitat));
            }
        }

        public override MapScript CopyScript()
        {
            WildCreaturesTrigger NewTrigger = new WildCreaturesTrigger(Logic);
            NewTrigger._Kind = _Kind.Copy();
            NewTrigger._Area = _Area;
            return NewTrigger;
        }

        #region Properties

        [CategoryAttribute("Creature"),
        DescriptionAttribute("The creature that lives there, relative to Content/Life Sim/Bestiary without its extension, such as Pathfinder 2e/Pegasus."),
        DefaultValueAttribute("")]
        public string Creature
        {
            get
            {
                return _Kind.BestiaryPath;
            }
            set
            {
                _Kind.BestiaryPath = value;
            }
        }

        [CategoryAttribute("Creature"),
        DescriptionAttribute("The model it wears instead of its own, relative to Content/Life Sim/Characters/Models with its extension. Empty for its own."),
        DefaultValueAttribute("")]
        public string Look
        {
            get
            {
                return _Kind.LookPath;
            }
            set
            {
                _Kind.LookPath = value;
            }
        }

        [CategoryAttribute("Creature"),
        DescriptionAttribute("How it takes a sorcerer who comes near. Shy: it runs away. Wary: it warns first, and attacks those who stay. Fierce: it attacks on sight."),
        DefaultValueAttribute(WildKind.Tempers.Wary)]
        public WildKind.Tempers Temper
        {
            get
            {
                return _Kind.Temper;
            }
            set
            {
                _Kind.Temper = value;
            }
        }

        [CategoryAttribute("Creature"),
        DescriptionAttribute("How many of them live there."),
        DefaultValueAttribute(1)]
        public int CreatureCount
        {
            get
            {
                return _Kind.CreatureCount;
            }
            set
            {
                _Kind.CreatureCount = value;
            }
        }

        [CategoryAttribute("Time"),
        DescriptionAttribute("The hour they come out, from 0 to 23. After the last hour for those who come out at night."),
        DefaultValueAttribute(0)]
        public int FirstHour
        {
            get
            {
                return _Kind.FirstHour;
            }
            set
            {
                _Kind.FirstHour = value;
            }
        }

        [CategoryAttribute("Time"),
        DescriptionAttribute("The hour they hide again, not included, from 0 to 24."),
        DefaultValueAttribute(24)]
        public int LastHour
        {
            get
            {
                return _Kind.LastHour;
            }
            set
            {
                _Kind.LastHour = value;
            }
        }

        [CategoryAttribute("Time"),
        DescriptionAttribute("The weather they come out in."),
        DefaultValueAttribute(WildKind.Skies.Any)]
        public WildKind.Skies Sky
        {
            get
            {
                return _Kind.Sky;
            }
            set
            {
                _Kind.Sky = value;
            }
        }

        [CategoryAttribute("Time"),
        DescriptionAttribute("The hours of the world before another one takes the place of one that was beaten or driven away."),
        DefaultValueAttribute(48)]
        public int ReturnHours
        {
            get
            {
                return _Kind.ReturnHours;
            }
            set
            {
                _Kind.ReturnHours = value;
            }
        }

        [CategoryAttribute("Place"),
        DescriptionAttribute("The place stays empty for a sorcerer who is not that well known among the Cepters yet."),
        DefaultValueAttribute(CepterRank.Ranks.Novice)]
        public CepterRank.Ranks NeededRank
        {
            get
            {
                return _Kind.NeededRank;
            }
            set
            {
                _Kind.NeededRank = value;
            }
        }

        [CategoryAttribute("Place"),
        DescriptionAttribute("The area they live in.")]
        public WorldAreaName Area
        {
            get
            {
                return new WorldAreaName(_Area);
            }
            set
            {
                _Area = value.Name;
            }
        }

        #endregion
    }
}
