using System.Collections.Generic;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class BattleTesterFormulaParser : SorcererStreetFormulaParser
    {
        public BattleTesterFormulaParser(SorcererStreetBattleParams Params)
            : base(Params)
        {
        }

        protected override int GameTurn()
        {
            return Params.GlobalContext.CurrentTurn;
        }

        protected override int CreaturesDestroyed()
        {
            return Params.GlobalContext.TotalCreaturesDestroyed;
        }

        protected override int CreatureElementCount(CreatureCard.ElementalAffinity Element)
        {
            Dictionary<CreatureCard.ElementalAffinity, byte> DicCreatureCountByElementType = Params.GlobalContext.DicCreatureCountByElementType;
            byte Count;
            if (DicCreatureCountByElementType != null && DicCreatureCountByElementType.TryGetValue(Element, out Count))
            {
                return Count;
            }
            return 0;
        }

        protected override int CreatureNameCount(string CreatureName)
        {
            return Params.GlobalContext.CountCreaturesByName(CreatureName);
        }

        protected override int CreatureSubtypeCount(string Subtype)
        {
            return CountStationedSubtype(Params.GlobalContext.ListSummonedCreature, Subtype);
        }

        protected override int BattleFireCreatureCount()
        {
            List<TerrainSorcererStreet> ListSummonedCreature = Params.GlobalContext.ListSummonedCreature;
            if (ListSummonedCreature == null || ListSummonedCreature.Count == 0)
            {
                return CreatureElementCount(CreatureCard.ElementalAffinity.Fire);
            }
            return CountStationedFireCreatures(ListSummonedCreature);
        }
    }
}
