using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The reaction loads the attacker's weapon again once its Strike is made, as an ally's quick reload. Added at a moment of the attack.
    public sealed class TargetedAttackReloadEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Targeted Attack Reload";

        public TargetedAttackReloadEffect()
            : base(Name, false)
        {
        }

        public TargetedAttackReloadEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
        }

        protected override void Save(BinaryWriter BW)
        {
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.TargetedAttackContext.UsedReaction.ReloadsWeapon = true;

            return "Weapon reloaded";
        }

        // The AI uses the reaction whenever its trigger is met.
        public override bool PreviewForAI()
        {
            return true;
        }

        protected override BaseEffect DoCopy()
        {
            TargetedAttackReloadEffect NewEffect = new TargetedAttackReloadEffect(Params);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
