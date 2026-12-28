using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Scripts;
using ProjectEternity.GameScreens.LifeSimScreen;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    // Sets a creature of the bestiary against the sorcerer who set off the event, in real time. It fights from where one person of the world stands, in their
    // place, and that person goes to the nest. Continues through Won or Lost, for the same character, who has all their Hit Points again. Continues through Refused
    // when nobody can fight, such as when the person or the nest is missing.
    public class FightCreatureTrigger : WorldTrigger
    {
        private const int RefusedOutput = 2;

        private string _Creature;
        private string _Look;
        private WorldPersonReference _Person;
        private string _Nest;

        public FightCreatureTrigger(WorldLogic Logic)
            : base(Logic, "Fight creature", new string[] { "Run" }, new string[] { "Won", "Lost", "Refused" })
        {
            _Creature = string.Empty;
            _Look = string.Empty;
            _Person = new WorldPersonReference(string.Empty, string.Empty);
            _Nest = string.Empty;
        }

        public override void Save(BinaryWriter BW)
        {
            BW.Write(_Creature);
            BW.Write(_Look);
            _Person.Write(BW);
            BW.Write(_Nest);
        }

        public override void Load(BinaryReader BR)
        {
            _Creature = BR.ReadString();
            _Look = BR.ReadString();
            _Person = new WorldPersonReference(BR);
            _Nest = BR.ReadString();
        }

        public override void Update(int Index)
        {
            PlayerOverseer FightingPlayer = GetFreePlayer();
            PlayerCharacter Resident = Logic.FindLoadedPerson(_Person);
            WorldArea NestArea = Logic.GetArea(_Nest);
            if (FightingPlayer == null || Resident == null || NestArea == null || Logic.EventCharacter.Combat.CombatEncounter != null)
            {
                Logic.ExecuteRefusedScripts(this, RefusedOutput, "The player is busy, or the person or the nest is missing.");
                return;
            }

            BestiaryEntry CreatureEntry = new BestiaryEntry(_Creature);
            if (_Look.Length > 0)
            {
                CreatureEntry.ModelPath = _Look;
            }

            LogicFightRun Run = new LogicFightRun(Logic, this);
            FightingPlayer.ActionHolder.AddToPanelListAndSelect(new ActionPanelFightCreature(FightingPlayer, Logic.Manager, FightingPlayer.ActionHolder, Logic.EventCharacter, CreatureEntry,
                Resident, NestArea.GetCenter(), Run));
        }

        // The player who controls the character who set off the event and has no menu open, or null.
        private PlayerOverseer GetFreePlayer()
        {
            foreach (PlayerOverseer LocalPlayer in Logic.Manager.ListLocalPlayer)
            {
                if (LocalPlayer.Session.Controlled != null && LocalPlayer.Session.Controlled == Logic.EventCharacter && LocalPlayer.IsPlayingInWorld())
                {
                    return LocalPlayer;
                }
            }

            return null;
        }

        public override MapScript CopyScript()
        {
            FightCreatureTrigger NewTrigger = new FightCreatureTrigger(Logic);
            NewTrigger._Creature = _Creature;
            NewTrigger._Look = _Look;
            NewTrigger._Person = _Person;
            NewTrigger._Nest = _Nest;
            return NewTrigger;
        }

        #region Properties

        [CategoryAttribute("Creature"),
        DescriptionAttribute("The creature to fight, relative to Content/Life Sim/Bestiary without its extension, such as Pathfinder 2e/Griffon."),
        DefaultValueAttribute("")]
        public string Creature
        {
            get
            {
                return _Creature;
            }
            set
            {
                _Creature = value;
            }
        }

        [CategoryAttribute("Creature"),
        DescriptionAttribute("The model it wears instead of its own, relative to Content/Life Sim/Characters/Models with its extension. Empty for its own."),
        DefaultValueAttribute("")]
        public string Look
        {
            get
            {
                return _Look;
            }
            set
            {
                _Look = value;
            }
        }

        [CategoryAttribute("Place"),
        DescriptionAttribute("The person of the world whose place the creature takes for the fight.")]
        public WorldPersonReference Person
        {
            get
            {
                return _Person;
            }
            set
            {
                _Person = value;
            }
        }

        [CategoryAttribute("Place"),
        DescriptionAttribute("The area where that person goes when the fight starts, and stays after it.")]
        public WorldAreaName Nest
        {
            get
            {
                return new WorldAreaName(_Nest);
            }
            set
            {
                _Nest = value.Name;
            }
        }

        #endregion
    }
}
