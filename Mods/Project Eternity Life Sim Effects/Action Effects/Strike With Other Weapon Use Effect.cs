using System;
using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Right after it hit a creature with a combination weapon in melee, the character shoots that creature with the same weapon, without switching to that use.
    public sealed class StrikeWithOtherWeaponUseEffect : ActionEffect
    {
        public const string Name = "Strike With Other Weapon Use";

        private string _OtherUsePath = "";

        public StrikeWithOtherWeaponUseEffect()
            : base(Name)
        {
        }

        // The Strike that just hit is known only until the character acts again: the maneuver keeps it for the shot it makes.
        private OtherUseStrikeRules CreateManeuver(LandedStrike LastStrike)
        {
            return new OtherUseStrikeRules(LastStrike, LastStrike.StrikeWeapon.GetOtherUse(_OtherUsePath));
        }

        public override bool CanActivate(CharacterCapability Capability)
        {
            PlayerCharacter Striker = Params.Owner;
            OverworldEncounter Encounter = Striker.Combat.CombatEncounter;
            LandedStrike LastStrike = Striker.Combat.LastLandedStrike;
            if (Encounter == null || Striker.Combat.ActionsLeft < Capability.ActionCost || LastStrike == null || !LastStrike.StrikeWeapon.GivesCapability(Capability))
            {
                return false;
            }

            OtherUseStrikeRules Maneuver = CreateManeuver(LastStrike);
            return Maneuver.CanUse(Striker) && Encounter.IsManeuverTarget(Striker, LastStrike.StruckCreature, Maneuver);
        }

        public override void ActivateFromMenu(CharacterCapability Capability)
        {
            PlayerCharacter Striker = Params.Owner;
            LandedStrike LastStrike = Striker.Combat.LastLandedStrike;
            Striker.Combat.CombatEncounter.UseManeuver(Striker, Capability, CreateManeuver(LastStrike), LastStrike.StruckCreature, Capability.ActionCost);
        }

        public override void ActivateAutomatedAction()
        {
            EncounterManeuverAI.QueueAIManeuver(Params, CreateManeuver(Params.Owner.Combat.LastLandedStrike), Params.ActivationContext.ActivatedAction.ActionCost);
        }

        // The shot takes the place of one Strike with the weapon in hand: it is worth what it deals beyond that Strike.
        public override bool PreviewForAI()
        {
            PlayerCharacter Striker = Params.Owner;
            PlayerCharacter Target = Params.ActivationContext.Target;
            CharacterCapability Capability = Params.ActivationContext.ActivatedAction;
            LandedStrike LastStrike = Striker.Combat.LastLandedStrike;
            if (!CanActivate(Capability) || Target != LastStrike.StruckCreature)
            {
                return true;
            }

            Weapon HeldUse = LastStrike.StrikeWeapon;
            Weapon OtherUse = HeldUse.GetOtherUse(_OtherUsePath);
            int ActionsLeft = Striker.Combat.ActionsLeft;
            int StrikesBefore = StrikeValueAI.CountAITurnStrikes(Striker, Target, HeldUse, ActionsLeft);
            int StrikesAfter = StrikeValueAI.CountAITurnStrikes(Striker, Target, HeldUse, ActionsLeft - Capability.ActionCost);
            int HeldDamage = StrikeValueAI.GetAIHitDamage(Striker, Target, HeldUse, StrikeChoiceAI.GetAIStrikeType(Striker, HeldUse, Target));
            int ShotDamage = StrikeValueAI.GetAIHitDamage(Striker, Target, OtherUse, StrikeChoiceAI.GetAIStrikeType(Striker, OtherUse, Target));
            if (StrikesBefore > 0)
            {
                Params.AIActionPreview.ExpectedAddedStrikeDamage = Math.Max(0, ShotDamage + (StrikesBefore - 1 - StrikesAfter) * HeldDamage);
            }

            return true;
        }

        public override void OnEquip()
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_OtherUsePath);
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new StrikeWithOtherWeaponUseEffect { _OtherUsePath = BR.ReadString() };
        }

        private sealed class OtherUseStrikeRules : EncounterManeuver
        {
            private readonly LandedStrike LastStrike;
            private readonly Weapon OtherUse;

            public OtherUseStrikeRules(LandedStrike LastStrike, Weapon OtherUse)
                : base(true)
            {
                this.LastStrike = LastStrike;
                this.OtherUse = OtherUse;
            }

            public override bool CanUse(PlayerCharacter Character)
            {
                return Character.Combat.IsHoldingWeapon(LastStrike.StrikeWeapon) && Character.Combat.AllowsStrike(OtherUse) && OtherUse.Load.IsReady();
            }

            public override bool CanTarget(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target)
            {
                return Target == LastStrike.StruckCreature && Character.Combat.CombatEncounter.IsStrikeTarget(Character, Target, OtherUse);
            }

            public override void Apply(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target, int Natural)
            {
                Fight.Strikes.StartSubordinateStrike(Character, Target, OtherUse, Natural, string.Empty, null, false);
            }
        }

        #region Properties

        [Category("Weapon Action")]
        [Description("Path of the other use of the combination weapon that gives this action, relative to the Weapons folder and without its extension.")]
        [DefaultValue("")]
        public string OtherUsePath
        {
            get
            {
                return _OtherUsePath;
            }
            set
            {
                _OtherUsePath = value;
            }
        }

        #endregion
    }
}
