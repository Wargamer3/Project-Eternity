using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public abstract class SpellResistanceBypass
    {
        private readonly string SpellTraitPath;

        protected SpellResistanceBypass(string SpellTraitPath)
        {
            this.SpellTraitPath = SpellTraitPath;
        }

        internal bool AppliesToSpell(IReadOnlyList<string> ListSpellTraitPath)
        {
            if (ListSpellTraitPath != null)
            {
                foreach (string ActiveTraitPath in ListSpellTraitPath)
                {
                    if (string.Equals(ActiveTraitPath, SpellTraitPath, StringComparison.OrdinalIgnoreCase))
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        public abstract int GetAmount(string DamageType);
    }
}
