using System.Collections.Generic;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public abstract class SorcererStreetTarget : ManualSkillActivationSorcererStreet
    {
        public readonly bool IsSingleTarget;

        protected SorcererStreetTarget(string Name, bool MustBeUsedAlone, bool IsSingleTarget, SorcererStreetBattleParams Params)
            : base(Name, MustBeUsedAlone, Params)
        {
            this.IsSingleTarget = IsSingleTarget;
        }

        public abstract List<SpellActivationContext> GetSpellTargets(ManualSkill Spell, out bool RandomPlayer);

        protected bool AllowsPlayerSpell(ManualSkill Spell)
        {
            SpellActivationContext SpellContext = Params.GlobalSpellContext;
            if (SpellContext.Target.TeamIndex < 0)
            {
                return false;
            }
            if (!IsSingleTarget || EnchantHelper.RemovesEnchantments(Spell))
            {
                return true;
            }
            return SpellContext.SpellType != SpellCard.SpellTypes.SingleFlash || !Params.Map.GetGlobalCreatureAbilities().ProtectPlayersFromSingleFlash;
        }

        protected bool CanActivateSpellEffects(ManualSkill Spell)
        {
            SpellActivationContext SpellContext = Params.GlobalSpellContext;
            SorcererStreetBattleContext BattleContext = Params.GlobalContext;
            SorcererStreetBattleContext PreviousContext = new SorcererStreetBattleContext(BattleContext);
            Player PreviousPlayer = Params.GlobalPlayerContext.ActivePlayer;
            int PreviousPlayerIndex = Params.GlobalPlayerContext.ActivePlayerIndex;
            CreatureCard TargetCreature = null;

            if (SpellContext.Terrain != null)
            {
                TargetCreature = SpellContext.Terrain.DefendingCreature;
            }
            int TargetPlayerIndex = Params.Map.ListPlayer.IndexOf(SpellContext.Target);
            try
            {
                BattleContext.SetMapEffectTarget(Params.Map, TargetCreature, TargetPlayerIndex, SpellContext.Terrain, TargetCreature, TargetPlayerIndex);
                BattleContext.Selection = SpellContext;
                Params.GlobalPlayerContext.SetPlayer(TargetPlayerIndex, SpellContext.Target);
                foreach (BaseEffect ActiveEffect in Spell.ListEffect)
                {
                    if (!ActiveEffect.CanActivate())
                    {
                        return false;
                    }
                }
                return true;
            }
            finally
            {
                BattleContext.RestoreActivation(PreviousContext);
                Params.GlobalPlayerContext.SetPlayer(PreviousPlayerIndex, PreviousPlayer);
            }
        }

        public sealed override bool PreviewForAI(ManualSkill Spell)
        {
            AISpellPreview Preview = Params.AISpellPreview;
            Preview.ListSpellTargets = GetSpellTargets(Spell, out bool RandomPlayer);
            Preview.ScoreAllTargets = !IsSingleTarget;
            Preview.SelectsRandomPlayer = RandomPlayer;
            return Preview.ListSpellTargets != null;
        }
    }
}
