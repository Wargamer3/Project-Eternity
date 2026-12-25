using System.IO;
using System.ComponentModel;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The character rises into the air with a creature it holds and Strikes it at the top, several times, then brings it crashing down.
    /// </summary>
    public sealed class RisingStrikesEffect : ActionEffect
    {
        private int _RiseFeet = 20;
        private int _RiseCount = 3;

        public RisingStrikesEffect()
            : base("Rising Strikes")
        {
        }

        private EncounterManeuver CreateManeuver(CharacterCapability Capability)
        {
            return new RisingStrikesManeuver(Capability.Name, _RiseFeet, _RiseCount);
        }

        public override bool CanActivate(CharacterCapability Capability)
        {
            PlayerCharacter ManeuverUser = Params.Owner;

            return ManeuverUser.Combat.CombatEncounter != null && ManeuverUser.Combat.ActionsLeft >= Capability.ActionCost && CreateManeuver(Capability).CanUse(ManeuverUser);
        }

        public override void ActivateFromMenu(CharacterCapability Capability)
        {
            Params.User.ActionHolder.AddToPanelListAndSelect(new ActionPanelOverworldEncounterManeuver(Params.User, Params.RootMapContainer, Params.User.ActionHolder,
                Params.Owner.Combat.CombatEncounter, Params.Owner, Capability, CreateManeuver(Capability), Capability.ActionCost));
        }

        public override void ActivateAutomatedAction()
        {
            CharacterCapability Capability = Params.ActivationContext.ActivatedAction;

            EncounterManeuverAI.QueueAIManeuver(Params, CreateManeuver(Capability), Params.Owner.Combat.CombatEncounter.GetActionCost(Params.Owner, Capability));
        }

        public override bool PreviewForAI()
        {
            return EncounterManeuverAI.PreviewAIManeuver(Params, CreateManeuver(Params.ActivationContext.ActivatedAction));
        }

        public override void OnEquip()
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_RiseFeet);
            BW.Write(_RiseCount);
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new RisingStrikesEffect { _RiseFeet = BR.ReadInt32(), _RiseCount = BR.ReadInt32() };
        }

        #region Properties

        [Category("Rise")]
        [Description("How many feet they rise before each Strike.")]
        [DefaultValue(20)]
        public int RiseFeet
        {
            get
            {
                return _RiseFeet;
            }

            set
            {
                _RiseFeet = value;
            }
        }

        [Category("Rise")]
        [Description("How many times they can rise, each time the last Strike hit. The last hit brings the creature crashing down.")]
        [DefaultValue(3)]
        public int RiseCount
        {
            get
            {
                return _RiseCount;
            }

            set
            {
                _RiseCount = value;
            }
        }

        #endregion
    }

    public sealed class RisingStrikesManeuver : EncounterManeuver
    {
        private readonly string ActivityName;
        private readonly int RiseFeet;
        private readonly int RiseCount;
        private readonly Vector3 Ascent;

        public RisingStrikesManeuver(string ActivityName, int RiseFeet, int RiseCount)
            : base(true, true)
        {
            this.ActivityName = ActivityName;
            this.RiseFeet = RiseFeet;
            this.RiseCount = RiseCount;
            Ascent = Vector3.UnitZ * PracticeMath.ToUnits(RiseFeet);
        }

        public override bool CanUse(PlayerCharacter Character)
        {
            return !Character.Combat.IsRestrained() && Character.Combat.CombatEncounter != null
                && UnarmedStrikeActionEffect.GetManeuverAttack(Character) != null;
        }

        public override bool CanTarget(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target)
        {
            Weapon Attack = GetReachableAttack(Character, Target);
            return Attack != null && Target.Combat.IsHeldBy(Character) && Character.Combat.CombatEncounter.CanBeginPairedMovement(Character, Target, Ascent);
        }

        public override void Apply(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target, int Natural)
        {
            EncounterPairedMovement Movement = Character.Combat.CombatEncounter.BeginPairedMovement(Character, Target, Ascent);
            if (Movement == null)
            {
                Fight.LastResult = "The ascent of " + ActivityName + " is blocked.";
                return;
            }

            Fight.StartSequence(new EncounterRisingStrikes(Fight, Character, Target, Movement, ActivityName, RiseFeet, RiseCount, Natural), Character);
        }

        public static Weapon GetReachableAttack(PlayerCharacter Character, PlayerCharacter Target)
        {
            Weapon Attack = UnarmedStrikeActionEffect.GetManeuverAttack(Character);
            if (Attack != null && CombatFrame.Distance(Character, Target) <= OverworldEncounter.GetMeleeReachUnits(Character, Target, Attack))
            {
                return Attack;
            }
            return null;
        }
    }
}
