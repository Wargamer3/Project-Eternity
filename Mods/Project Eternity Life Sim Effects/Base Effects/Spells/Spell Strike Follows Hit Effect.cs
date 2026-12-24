using System.IO;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The last Strike of the spell is only made when the one before it hit, as a weapon that rebounds off a foe. Runs at the Spell Cast moment, after the Strike.
    public sealed class SpellStrikeFollowsHitEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Strike Follows Hit";

        public SpellStrikeFollowsHitEffect()
            : base(Name, false)
        {
        }

        public SpellStrikeFollowsHitEffect(LifeSimCharacterParams Params)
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
            List<SpellStrikeRules> ListStrike = Params.SpellCastContext.ListStrike;
            if (ListStrike.Count > 0)
            {
                SpellStrikeRules LastStrikeRules = ListStrike[ListStrike.Count - 1];
                LastStrikeRules.NeedsPreviousHit = true;
            }

            return "Follows a hit";
        }

        protected override BaseEffect DoCopy()
        {
            SpellStrikeFollowsHitEffect NewEffect = new SpellStrikeFollowsHitEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
