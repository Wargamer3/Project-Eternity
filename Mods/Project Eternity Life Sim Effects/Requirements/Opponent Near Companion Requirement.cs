using System.ComponentModel;
using System.IO;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the opponent stands near a conscious companion of the character's own, of the class given, and isn't that companion, as a creature a familiar can reach.
    public sealed class OpponentNearCompanionRequirement : LifeSimRequirement
    {
        private string _CompanionClassPath = "";
        private int _DistanceFeet = 15;
        private bool _CompanionIsUnseen = false;

        public OpponentNearCompanionRequirement()
            : this(null)
        {
        }

        public OpponentNearCompanionRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Near Companion", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _CompanionClassPath = BR.ReadString();
            _DistanceFeet = BR.ReadInt32();
            _CompanionIsUnseen = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_CompanionClassPath);
            BW.Write(_DistanceFeet);
            BW.Write(_CompanionIsUnseen);
        }

        public override bool CanActivatePassive()
        {
            PlayerCharacter Self = Params.BattleContext.Self;
            PlayerCharacter Opponent = Params.BattleContext.Opponent;
            foreach (PlayerCharacter Companion in Params.BattleContext.Fight.Bodies)
            {
                bool IsOwnCompanion = Companion.Combat.Owner == Self && Companion.CurrentHP > 0 && (_CompanionClassPath.Length == 0 || Companion.Class.RelativePath == _CompanionClassPath);
                if (IsOwnCompanion && Companion != Opponent && IsNear(Companion, Opponent) && (!_CompanionIsUnseen || IsUnseen(Companion, Opponent)))
                {
                    return true;
                }
            }

            return false;
        }

        private bool IsNear(PlayerCharacter Companion, PlayerCharacter Opponent)
        {
            float Distance = CombatFrame.Distance(Companion, Opponent);
            if (_DistanceFeet == 0)
            {
                return Distance < Opponent.CreatureSize.GetSpaceRadiusUnits();
            }

            return Distance <= OverworldEncounter.GetReachUnits(Companion, Opponent, _DistanceFeet);
        }

        private bool IsUnseen(PlayerCharacter Companion, PlayerCharacter Opponent)
        {
            Skirmish Fight = Params.BattleContext.Fight;
            return EncounterAwareness.GetDetectionState(Fight, Opponent, Companion) != EncounterAwareness.DetectionStates.Observed
                || EncounterSight.GetFlatCheckDifficulty(Fight, Opponent, Companion, false) > 0;
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentNearCompanionRequirement NewRequirement = new OpponentNearCompanionRequirement(Params);
            NewRequirement._CompanionClassPath = _CompanionClassPath;
            NewRequirement._DistanceFeet = _DistanceFeet;
            NewRequirement._CompanionIsUnseen = _CompanionIsUnseen;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            OpponentNearCompanionRequirement CopyRequirement = (OpponentNearCompanionRequirement)Copy;
            _CompanionClassPath = CopyRequirement._CompanionClassPath;
            _DistanceFeet = CopyRequirement._DistanceFeet;
            _CompanionIsUnseen = CopyRequirement._CompanionIsUnseen;
        }

        #region Properties

        [Category("Companion")]
        [Description("The class of the companion, as Pathfinder 2e/Companions/Familiar. Empty for any.")]
        [DefaultValue("")]
        public string CompanionClassPath
        {
            get
            {
                return _CompanionClassPath;
            }

            set
            {
                _CompanionClassPath = value;
            }
        }

        [Category("Companion")]
        [Description("How far from the companion the opponent can stand, in feet. 0 for one in its space.")]
        [DefaultValue(15)]
        public int DistanceFeet
        {
            get
            {
                return _DistanceFeet;
            }

            set
            {
                _DistanceFeet = value;
            }
        }

        [Category("Companion")]
        [Description("The companion is also concealed, hidden or undetected to the opponent.")]
        [DefaultValue(false)]
        public bool CompanionIsUnseen
        {
            get
            {
                return _CompanionIsUnseen;
            }

            set
            {
                _CompanionIsUnseen = value;
            }
        }

        #endregion
    }
}
