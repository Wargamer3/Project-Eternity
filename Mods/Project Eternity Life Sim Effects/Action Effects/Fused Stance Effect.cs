using System;
using System.Collections.Generic;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A stance made of two known stances. The character is in both: the trait effects of each component stance apply while it is active.
    /// </summary>
    public sealed class FusedStanceEffect : ActionEffect
    {
        internal const string EffectName = "Fused Stance";
        internal readonly IReadOnlyList<CharacterCapability> ListComponent;
        private readonly CombatStance Stance;

        public FusedStanceEffect()
            : base(EffectName)
        {
            ListComponent = new List<CharacterCapability>();
        }

        internal FusedStanceEffect(CharacterCapability First, CharacterCapability Second, CombatStance FirstStance, CombatStance SecondStance)
            : base(EffectName)
        {
            ListComponent = new List<CharacterCapability> { First, Second };
            Stance = new FusedCombatStance(FirstStance, SecondStance, ListComponent);
        }

        public override bool CanActivate(CharacterCapability Capability)
        {
            PlayerCharacter StanceUser = Params.Owner;

            return StanceUser.Combat.CombatEncounter != null && OverworldEncounter.CanEnterStance(StanceUser, Capability);
        }

        public override void ActivateFromMenu(CharacterCapability Capability)
        {
            OverworldEncounter Encounter = Params.Owner.Combat.CombatEncounter;
            if (Encounter != null)
            {
                Encounter.UseStance(Params.Owner, Capability);
            }
        }

        public override void ActivateAutomatedAction()
        {
            Params.Owner.Orders.ListCurrentAIObjectiveStep.Add(new CombatStanceStep(Params.Owner, Params.Owner.Combat.CombatEncounter, Params.ActivationContext.ActivatedAction));
        }

        /// <summary>
        /// The character knows the fused stance once it has the capability Fuse Stance made from two of its stances.
        /// </summary>
        public override void OnEquip()
        {
            Params.Owner.Combat.AddKnownStance(Params.ActivationContext.ActivatedAction, Stance);
        }

        public override void DoWrite(BinaryWriter BW)
        {
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new FusedStanceEffect();
        }
    }

    internal sealed class FusedCombatStance : CombatStance
    {
        private readonly CombatStance First;
        private readonly CombatStance Second;

        internal FusedCombatStance(CombatStance First, CombatStance Second, IReadOnlyList<CharacterCapability> ListComponent)
            : base(null, First.RestrictsStrikes || Second.RestrictsStrikes, Math.Max(First.CircumstanceArmor, Second.CircumstanceArmor), GetStanceSpell(First, Second), ListComponent,
                First.EndsOnMove || Second.EndsOnMove)
        {
            this.First = First;
            this.Second = Second;
        }

        /// <summary>
        /// A fused stance is a spell when one of its two stances is: entering it casts that spell. The sheet of a stance that isn't a spell costs nothing more.
        /// </summary>
        private static CastableSpell GetStanceSpell(CombatStance First, CombatStance Second)
        {
            if (First.StanceSpell != null && (Second.StanceSpell == null || !First.StanceSpell.CastSpell.IsAction()))
            {
                return First.StanceSpell;
            }

            return Second.StanceSpell;
        }

        public override bool CanMaintain(PlayerCharacter Character)
        {
            return First.CanMaintain(Character) && Second.CanMaintain(Character);
        }

        public override Weapon GetStrikeWeapon(PlayerCharacter Character)
        {
            if (First.RestrictsStrikes)
            {
                return First.GetStrikeWeapon(Character);
            }
            if (Second.RestrictsStrikes)
            {
                return Second.GetStrikeWeapon(Character);
            }
            Weapon FirstWeapon = First.GetStrikeWeapon(Character);
            if (FirstWeapon != null)
            {
                return FirstWeapon;
            }
            return Second.GetStrikeWeapon(Character);
        }
    }
}
