using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when an ally of the character stands close to the opponent, as one that keeps it busy.
    public sealed class OpponentBesideAllyRequirement : LifeSimRequirement
    {
        private int _DistanceFeet = 5;

        public OpponentBesideAllyRequirement()
            : this(null)
        {
        }

        public OpponentBesideAllyRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Beside Ally", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DistanceFeet = BR.ReadInt32();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_DistanceFeet);
        }

        public override bool CanActivatePassive()
        {
            LifeSimBattleContext BattleContext = Params.BattleContext;
            if (BattleContext.Opponent == null || BattleContext.Self.Combat.CombatEncounter == null)
            {
                return false;
            }

            Skirmish Fight = BattleContext.Self.Combat.CombatEncounter.Fight;
            foreach (PlayerCharacter Combatant in Fight.Bodies)
            {
                if (Combatant != BattleContext.Self && Combatant.CurrentHP > 0 && Fight.Relations.IsAllied(Combatant, BattleContext.Self)
                    && CombatFrame.Distance(Combatant, BattleContext.Opponent) <= OverworldEncounter.GetReachUnits(Combatant, BattleContext.Opponent, _DistanceFeet))
                {
                    return true;
                }
            }

            return false;
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentBesideAllyRequirement NewRequirement = new OpponentBesideAllyRequirement(Params);
            NewRequirement._DistanceFeet = _DistanceFeet;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            OpponentBesideAllyRequirement CopyRequirement = (OpponentBesideAllyRequirement)Copy;
            _DistanceFeet = CopyRequirement._DistanceFeet;
        }

        #region Properties

        [Category("Opponent")]
        [Description("How close the ally stands, in feet.")]
        [DefaultValue(5)]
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

        #endregion
    }
}
