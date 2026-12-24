using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the opponent is another creature than the one the trigger threatens and stands this close to it, as the next foe a blade reaches once it cut the first one
    // down.
    public sealed class OpponentBesideThreatenedCreatureRequirement : LifeSimRequirement
    {
        private int _DistanceFeet = 5;

        public OpponentBesideThreatenedCreatureRequirement()
            : this(null)
        {
        }

        public OpponentBesideThreatenedCreatureRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Beside Threatened Creature", Params)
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
            PlayerCharacter Opponent = Params.BattleContext.Opponent;
            PlayerCharacter ThreatenedCreature = Params.SpellCastContext.Trigger.ThreatenedCreature;
            return Opponent != null && Opponent != ThreatenedCreature
                && CombatFrame.Distance(ThreatenedCreature, Opponent) <= OverworldEncounter.GetReachUnits(ThreatenedCreature, Opponent, _DistanceFeet);
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentBesideThreatenedCreatureRequirement NewRequirement = new OpponentBesideThreatenedCreatureRequirement(Params);
            NewRequirement._DistanceFeet = _DistanceFeet;
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
            OpponentBesideThreatenedCreatureRequirement CopyRequirement = (OpponentBesideThreatenedCreatureRequirement)Copy;
            _DistanceFeet = CopyRequirement._DistanceFeet;
        }

        #region Properties

        [Category("Requirement")]
        [Description("How close the opponent must stand to the creature the trigger threatens, in feet.")]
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
