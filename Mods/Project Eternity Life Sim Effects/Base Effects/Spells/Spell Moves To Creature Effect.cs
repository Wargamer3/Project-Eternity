using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell leaves the creatures it affects for the one its user chose as it Sustained it, as a dancing weapon that changes partners. Runs at the Spell Sustain moment,
    // for an option that acts on one creature.
    public sealed class SpellMovesToCreatureEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Moves To Creature";

        public SpellMovesToCreatureEffect()
            : base(Name, false)
        {
        }

        public SpellMovesToCreatureEffect(LifeSimCharacterParams Params)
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
            if (Params.BattleContext.Opponent == null)
            {
                return "Nobody chosen";
            }

            Params.SpellCastContext.ListFollowUp.Add(new SpellPartnerChangeFollowUp(Params.BattleContext.Opponent));
            return "Goes to another creature";
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellMovesToCreatureEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
