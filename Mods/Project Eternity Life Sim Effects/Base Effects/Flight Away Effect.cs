using System.IO;
using System.Collections.Generic;
using System.ComponentModel;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character flies directly away from the opponent, as a breeze that sweeps it out of reach of a creature stepping next to it, stopping at the first
    // creature or solid in its way. Its allies nearest the opponent within range fly with it, up to the count. The AI flies away only when it fights at range.
    public sealed class FlightAwayEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Flight Away";

        private int _DistanceFeet = 15;
        private int _AllyCount = 0;
        private int _AllyRangeFeet = 0;

        public FlightAwayEffect()
            : base(Name, false)
        {
        }

        public FlightAwayEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _DistanceFeet = BR.ReadInt32();
            _AllyCount = BR.ReadInt32();
            _AllyRangeFeet = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_DistanceFeet);
            BW.Write(_AllyCount);
            BW.Write(_AllyRangeFeet);
        }

        public override bool CanActivate()
        {
            return Params.BattleContext.Self.Combat.CombatEncounter != null;
        }

        // The AI flies away from an enemy when it fights at range, as it steps away from melee then (Combat Strike Behavior).
        public override bool PreviewForAI()
        {
            LifeSimBattleContext BattleContext = Params.BattleContext;
            Weapon StrikeWeapon = BattleContext.Self.Combat.CurrentWeapon();
            return StrikeWeapon != null && StrikeWeapon.WeaponType == Weapon.WeaponTypes.Range && BattleContext.Fight.Relations.IsHostile(BattleContext.Self, BattleContext.Opponent);
        }

        protected override string DoExecuteEffect()
        {
            PlayerCharacter Flyer = Params.BattleContext.Self;
            PlayerCharacter Threat = Params.BattleContext.Opponent;
            OverworldEncounter Encounter = Flyer.Combat.CombatEncounter;
            List<PlayerCharacter> ListFlyer = new List<PlayerCharacter>();
            ListFlyer.Add(Flyer);
            List<PlayerCharacter> ListAlly = new List<PlayerCharacter>();
            foreach (PlayerCharacter Ally in Encounter.Fight.Bodies)
            {
                if (Ally != Flyer && Ally.CurrentHP > 0 && !Encounter.Fight.Relations.IsHostile(Flyer, Ally) && OverworldEncounter.IsWithinRange(Flyer, Ally, _AllyRangeFeet))
                {
                    int Index = 0;
                    while (Index < ListAlly.Count && CombatFrame.Distance(Threat, ListAlly[Index]) <= CombatFrame.Distance(Threat, Ally))
                    {
                        Index++;
                    }

                    ListAlly.Insert(Index, Ally);
                }
            }

            for (int A = 0; A < ListAlly.Count && A < _AllyCount; A++)
            {
                ListFlyer.Add(ListAlly[A]);
            }

            foreach (PlayerCharacter AwayFlyer in ListFlyer)
            {
                Vector3 Away = AwayFlyer.Position - CombatFrame.PositionSeenBy(AwayFlyer, Threat);
                Encounter.ForceCombatantMovement(Flyer, AwayFlyer, Away, _DistanceFeet / 5, false, null);
                Encounter.Fight.ReportOutcome(new CombatLogLine().AddCombatant(AwayFlyer).AddText(" flies away from ").AddCombatant(Threat).AddText("."));
            }

            return "Flew away";
        }

        protected override BaseEffect DoCopy()
        {
            FlightAwayEffect NewEffect = new FlightAwayEffect(Params);

            NewEffect._DistanceFeet = _DistanceFeet;
            NewEffect._AllyCount = _AllyCount;
            NewEffect._AllyRangeFeet = _AllyRangeFeet;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            FlightAwayEffect CopyEffect = (FlightAwayEffect)Copy;

            _DistanceFeet = CopyEffect._DistanceFeet;
            _AllyCount = CopyEffect._AllyCount;
            _AllyRangeFeet = CopyEffect._AllyRangeFeet;
        }

        #region Properties

        [Category("Flight")]
        [Description("How far the character flies directly away from the opponent, in feet.")]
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

        [Category("Flight")]
        [Description("How many allies fly away with it, those nearest the opponent first.")]
        [DefaultValue(0)]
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

        [Category("Flight")]
        [Description("How far from the character, in feet, an ally can stand to fly with it.")]
        [DefaultValue(0)]
        public int AllyRangeFeet
        {
            get
            {
                return _AllyRangeFeet;
            }
            set
            {
                _AllyRangeFeet = value;
            }
        }

        #endregion
    }
}
