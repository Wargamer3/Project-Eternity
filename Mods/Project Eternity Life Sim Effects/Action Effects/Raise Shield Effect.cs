using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class RaiseShieldActionEffect : ActionEffect
    {
        public RaiseShieldActionEffect()
            : base("Raise a Shield")
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new RaiseShieldActionEffect();
        }

        public override void OnEquip()
        {
        }

        public override void ActivateFromMenu(CharacterCapability ActionToExecute)
        {
            RaiseShield();
        }

        public override void ActivateAutomatedAction()
        {
            RaiseShield();
        }

        private void RaiseShield()
        {
            OverworldEncounter Encounter = Params.Owner.Combat.CombatEncounter;
            if (Encounter == null)
            {
                Params.Owner.Logs.AddLog("Cannot Raise a Shield outside the active encounter.");
                return;
            }

            // A refused Raise a Shield writes why in the fight's logs, the owner's among them.
            Encounter.TryRaiseShield(Params.Owner);
        }
    }
}
