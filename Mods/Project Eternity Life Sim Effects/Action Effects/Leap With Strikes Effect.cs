using System;
using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A Leap as long or as high as the Speed of the jumper, with several melee Strikes at any point of it. They count toward the multiple attack penalty once all are made.
    /// The jumper takes no falling damage when the fall is no longer than the leap was high.
    /// </summary>
    public sealed class LeapWithStrikesEffect : ActionEffect
    {
        private int _StrikeCount = 2;

        public LeapWithStrikesEffect()
            : base("Leap With Strikes")
        {
        }

        public override bool CanActivate(CharacterCapability Capability)
        {
            PlayerCharacter Jumper = Params.Owner;

            return Jumper.Combat.CombatEncounter != null && OverworldEncounter.CanStartJump(Jumper, Capability) && !Jumper.Combat.Prone;
        }

        public override void ActivateFromMenu(CharacterCapability Capability)
        {
            PlayerCharacter Jumper = Params.Owner;
            Params.User.ActionHolder.AddToPanelListAndSelect(new ActionPanelOverworldEncounterJumpStrike(Params.User, Params.RootMapContainer, Params.User.ActionHolder, Jumper.Combat.CombatEncounter,
                Jumper, Capability, new FixedLeap(PracticeMath.LandSpeedFeet(Jumper)), new JumpStrikeRules(false, _StrikeCount), new JumpHeightProtection()));
        }

        // The AI doesn't choose where to jump.
        public override void ActivateAutomatedAction()
        {
        }

        public override void OnEquip()
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_StrikeCount);
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            LeapWithStrikesEffect LoadedEffect = new LeapWithStrikesEffect();
            LoadedEffect._StrikeCount = BR.ReadInt32();

            return LoadedEffect;
        }

        #region Properties

        [Category("Strike")]
        [Description("How many Strikes the jumper can make during the leap.")]
        [DefaultValue(2)]
        public int StrikeCount
        {
            get
            {
                return _StrikeCount;
            }
            set
            {
                _StrikeCount = value;
            }
        }

        #endregion
    }
}
