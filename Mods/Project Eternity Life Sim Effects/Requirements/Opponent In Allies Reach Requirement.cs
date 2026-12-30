using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the opponent is in the melee reach of the character and of enough of its allies, as one they surround.
    public sealed class OpponentInAlliesReachRequirement : LifeSimRequirement
    {
        private int _AllyCount = 2;

        public OpponentInAlliesReachRequirement()
            : this(null)
        {
        }

        public OpponentInAlliesReachRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent In Allies Reach", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _AllyCount = BR.ReadInt32();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_AllyCount);
        }

        public override bool CanActivatePassive()
        {
            // A cast is prepared without a target to know what it needs, before its user chooses one.
            if (Params.BattleContext.Opponent == null)
            {
                return false;
            }

            LifeSimBattleContext BattleContext = Params.BattleContext;
            PlayerCharacter Character = BattleContext.Self;
            PlayerCharacter Opponent = BattleContext.Opponent;
            if (Character.Combat.CombatEncounter == null || !IsInReach(Character, Opponent))
            {
                return false;
            }

            int ReachingAllies = 0;
            Skirmish Fight = Character.Combat.CombatEncounter.Fight;
            foreach (PlayerCharacter Combatant in Fight.Bodies)
            {
                if (Combatant != Character && Combatant.CurrentHP > 0 && !Combatant.Combat.IsDecoy && Fight.Relations.IsAllied(Combatant, Character) && IsInReach(Combatant, Opponent))
                {
                    ReachingAllies++;
                }
            }

            return ReachingAllies >= _AllyCount;
        }

        private static bool IsInReach(PlayerCharacter Attacker, PlayerCharacter Target)
        {
            return CombatFrame.Distance(Attacker, Target) <= OverworldEncounter.GetReachUnits(Attacker, Target, MeleeReach.GetFeet(Attacker));
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentInAlliesReachRequirement NewRequirement = new OpponentInAlliesReachRequirement(Params);
            NewRequirement._AllyCount = _AllyCount;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            OpponentInAlliesReachRequirement CopyRequirement = (OpponentInAlliesReachRequirement)Copy;
            _AllyCount = CopyRequirement._AllyCount;
        }

        #region Properties

        [Category("Opponent")]
        [Description("How many allies must reach it besides the character.")]
        [DefaultValue(2)]
        public int AllyCount
        {
            get
            {
                return _AllyCount;
            }

            set
            {
                _AllyCount = value;
            }
        }

        #endregion
    }
}
