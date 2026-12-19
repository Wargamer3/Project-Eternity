using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Two Strikes with the unarmed attack of the character for the cost of the capability, such as Flurry of Blows.
    /// </summary>
    public sealed class UnarmedStrikePairActionEffect : ActionEffect
    {
        private bool _Flourish;
        private bool _AllowsEquippedWeapon;
        private string _AnimationClip = "";
        private string _AnimationTimelinePath = "";

        public UnarmedStrikePairActionEffect()
            : base("Unarmed Strike Pair")
        {
        }

        /// <summary>
        /// The pair with the unarmed attack of the striker, before the stance and the weapon in hand replace its attack.
        /// </summary>
        private UnarmedStrikePair GetBasePair(PlayerCharacter Striker)
        {
            return new UnarmedStrikePair(Striker.Combat.UnarmedAttack, _Flourish, _AllowsEquippedWeapon, _AnimationClip, _AnimationTimelinePath);
        }

        public override bool CanActivate(CharacterCapability Capability)
        {
            PlayerCharacter Striker = Params.Owner;

            return Striker.Combat.CombatEncounter != null && Striker.Combat.ActionsLeft >= Capability.ActionCost;
        }

        /// <summary>
        /// With a melee weapon that can replace the unarmed Strikes, the player chooses between the weapon pair and the unarmed pair.
        /// </summary>
        public override void ActivateFromMenu(CharacterCapability Capability)
        {
            PlayerCharacter Striker = Params.Owner;
            OverworldEncounter Encounter = Striker.Combat.CombatEncounter;
            if (Encounter == null)
            {
                Striker.Logs.AddLog(Capability.Name + " requires an active turn-based encounter.");
                return;
            }

            UnarmedStrikePair BasePair = GetBasePair(Striker);
            ActionPanel StrikePairPanel = new ActionPanelOverworldEncounterStrikePair(Params.User, Params.RootMapContainer, Params.User.ActionHolder, Encounter, Striker,
                Capability, BasePair, false);

            if (OverworldEncounter.GetEquippedMeleeStrikePairWeapon(Striker, BasePair) == null)
            {
                Params.User.ActionHolder.AddToPanelListAndSelect(StrikePairPanel);
                return;
            }

            List<ActionPanel> ListPairChoice = new List<ActionPanel>();
            ListPairChoice.Add(StrikePairPanel);
            ListPairChoice.Add(new ActionPanelOverworldEncounterStrikePair(Params.User, Params.RootMapContainer, Params.User.ActionHolder, Encounter, Striker, Capability, BasePair, true));

            Params.User.ActionHolder.AddToPanelListAndSelect(new ActionPanelOverworldEncounterChoice(Params.User, Params.RootMapContainer, Params.User.ActionHolder,
                Encounter, Striker, Capability.Name + "    Choose the Strikes", ListPairChoice));
        }

        /// <summary>
        /// Expects two Strikes when the pair can be used now and its attack reaches the target of the activation context.
        /// A pair that costs no action is only worth using when it is a flourish.
        /// </summary>
        public override bool PreviewForAI()
        {
            PlayerCharacter Striker = Params.Owner;
            CharacterCapability Capability = Params.ActivationContext.ActivatedAction;
            UnarmedStrikePair StrikePair = OverworldEncounter.GetStrikePair(Striker, GetBasePair(Striker), false);
            if (!OverworldEncounter.CanUseStrikePair(Striker, Capability.ActionCost, StrikePair) || (Capability.ActionCost == 0 && !StrikePair.Flourish))
            {
                return true;
            }

            if (Striker.Combat.CombatEncounter.IsStrikeTarget(Striker, Params.ActivationContext.Target, StrikePair.Attack))
            {
                Params.AIActionPreview.ExpectedStrikeCount = 2;
            }

            return true;
        }

        public override void ActivateAutomatedAction()
        {
            Params.Owner.Orders.ListCurrentAIObjectiveStep.Add(new CombatStrikePairStep(Params.Owner, Params.Owner.Combat.CombatEncounter, Params.ActivationContext.Target,
                Params.ActivationContext.ActivatedAction, GetBasePair(Params.Owner)));
        }

        public override void OnEquip()
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_Flourish);
            BW.Write(_AllowsEquippedWeapon);
            BW.Write(_AnimationClip);
            BW.Write(_AnimationTimelinePath);
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new UnarmedStrikePairActionEffect
            {
                _Flourish = BR.ReadBoolean(),
                _AllowsEquippedWeapon = BR.ReadBoolean(),
                _AnimationClip = BR.ReadString(),
                _AnimationTimelinePath = BR.ReadString(),
            };
        }

        #region Properties

        [Category("Unarmed Strike")]
        [Description("Uses the turn's flourish and shares its limit with other flourish actions.")]
        [DefaultValue(false)]
        public bool Flourish
        {
            get
            {
                return _Flourish;
            }

            set
            {
                _Flourish = value;
            }
        }

        [Category("Unarmed Strike")]
        [Description("Lets a weapon replace the unarmed attack of both Strikes: a melee weapon in hand that a feat of the character allows, or the ranged weapon of the active stance.")]
        [DefaultValue(false)]
        public bool AllowsEquippedWeapon
        {
            get
            {
                return _AllowsEquippedWeapon;
            }

            set
            {
                _AllowsEquippedWeapon = value;
            }
        }

        [Category("Playback")]
        [Description("Name of the attack animation imported from the Life Sim character animation folder.")]
        [DefaultValue("")]
        public string AnimationClip
        {
            get
            {
                return _AnimationClip;
            }

            set
            {
                _AnimationClip = value;
            }
        }

        [Category("Playback")]
        [Description("Animation Editor timeline under Content/Animations, without the file extension. Name a Marker Strike Contact and give it two keys. SFX at those frames plays on hits and other SFX plays during the attack.")]
        [DefaultValue("")]
        public string AnimationTimelinePath
        {
            get
            {
                return _AnimationTimelinePath;
            }

            set
            {
                _AnimationTimelinePath = value;
            }
        }

        #endregion
    }
}
