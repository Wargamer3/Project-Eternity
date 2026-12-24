using System;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// No other element has more creatures in play than one of the elements of the creature.
    /// </summary>
    public sealed class MostNumerousElementRequirement : SorcererStreetRequirement
    {
        public MostNumerousElementRequirement()
            : this(null)
        {
        }

        public MostNumerousElementRequirement(SorcererStreetBattleParams Params)
            : base("Sorcerer Street Most Numerous Element", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
        }

        protected override void DoSave(BinaryWriter BW)
        {
        }

        public override bool CanActivatePassive()
        {
            SorcererStreetBattleContext Context = Params.GlobalContext;
            byte HighestCreatureCount = 0;
            foreach (byte CreatureCount in Context.DicCreatureCountByElementType.Values)
            {
                HighestCreatureCount = Math.Max(HighestCreatureCount, CreatureCount);
            }

            foreach (CreatureCard.ElementalAffinity CreatureElement in Context.SelfCreature.Creature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.None).ArrayElementAffinity)
            {
                if (Context.DicCreatureCountByElementType.TryGetValue(CreatureElement, out byte ElementCreatureCount) && ElementCreatureCount == HighestCreatureCount)
                {
                    return true;
                }
            }

            return false;
        }

        public override BaseSkillRequirement Copy()
        {
            return new MostNumerousElementRequirement(Params);
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
