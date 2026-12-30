using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The user takes off their disguise.
    /// </summary>
    public sealed class RemoveDisguiseEffect : ActionEffect
    {
        public const string RemoveDisguiseEffectName = "Remove Disguise";

        public RemoveDisguiseEffect()
            : base(RemoveDisguiseEffectName)
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            return new RemoveDisguiseEffect();
        }

        public override void OnEquip()
        {
        }

        public override bool CanActivate(CharacterCapability ActionToExecute)
        {
            return Params.Owner.Disguise.IsWorn;
        }

        public override void ActivateFromMenu(CharacterCapability ActionToExecute)
        {
            Params.Owner.Disguise.TakeOff();
            Params.Owner.Logs.AddLog(Params.Owner.Name + " looks like themselves again.");
        }

        public override void ActivateAutomatedAction()
        {
        }
    }
}
