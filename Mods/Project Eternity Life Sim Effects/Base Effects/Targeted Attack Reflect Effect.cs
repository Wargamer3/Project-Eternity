using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The reaction sends the attack back at its attacker once it missed, as a repelling field: the attacker compares the same attack roll to its own Armor Class
    // and takes the Strike on a hit. Added at a moment of the attack, before it missed.
    public sealed class TargetedAttackReflectEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Targeted Attack Reflect";

        public TargetedAttackReflectEffect()
            : base(Name, false)
        {
        }

        public TargetedAttackReflectEffect(LifeSimCharacterParams Params)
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
            Params.TargetedAttackContext.UsedReaction.ReflectsMissedAttack = true;

            return "Missed attack reflected";
        }

        // The AI uses the reaction whenever its trigger is met.
        public override bool PreviewForAI()
        {
            return true;
        }

        protected override BaseEffect DoCopy()
        {
            TargetedAttackReflectEffect NewEffect = new TargetedAttackReflectEffect(Params);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
