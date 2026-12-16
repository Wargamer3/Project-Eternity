using System.Collections.Generic;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>The spell is cast on every creature of one area the AI chooses: it is worth its best area.</summary>
    public sealed class AIBestAreaScoring : AISpellTargetScoring
    {
        private readonly Dictionary<Area, decimal> DicGoldValueByArea;

        public override bool AffectsAllTargets
        {
            get
            {
                return true;
            }
        }

        public AIBestAreaScoring()
        {
            DicGoldValueByArea = new Dictionary<Area, decimal>();
        }

        public override void AddTargetGoldValue(SpellActivationContext TargetSpellContext, decimal TargetGoldValue)
        {
            decimal AreaGoldValue;
            DicGoldValueByArea.TryGetValue(TargetSpellContext.TargetArea, out AreaGoldValue);
            DicGoldValueByArea[TargetSpellContext.TargetArea] = AreaGoldValue + TargetGoldValue;
        }

        public override decimal GetSpellGoldValue(SpellActivationContext SpellContext, out SpellActivationContext AISelectedSpellContext)
        {
            AISelectedSpellContext = SpellContext;
            if (DicGoldValueByArea.Count == 0)
            {
                return 0;
            }

            decimal BestAreaGoldValue = decimal.MinValue;
            foreach (KeyValuePair<Area, decimal> AreaGoldValue in DicGoldValueByArea)
            {
                if (AreaGoldValue.Value > BestAreaGoldValue)
                {
                    BestAreaGoldValue = AreaGoldValue.Value;
                    AISelectedSpellContext = new SpellActivationContext(SpellContext);
                    AISelectedSpellContext.TargetArea = AreaGoldValue.Key;
                }
            }

            return BestAreaGoldValue;
        }
    }
}
