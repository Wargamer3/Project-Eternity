using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class AISpellPreview
    {
        public readonly SpellActivationContext SpellContext;
        public List<SpellActivationContext> ListSpellTargets;
        public bool ScoreAllTargets;
        public bool SelectsRandomPlayer;
        public AIExpectedCreatureState ExpectedCreatureState;
        public AISpellResourcesEstimates ResourceEstimates;
        public IReadOnlyList<TerrainSorcererStreet> ListTransportLanding;
        internal Player.PlayerAbilities BaseDiceAbilities;
        public int SpellDamageReduction;
        internal Player.PlayerAbilities DiceAbilities { get; private set; }

        internal AISpellPreview(SpellActivationContext SpellContext)
        {
            this.SpellContext = SpellContext;
        }

        internal bool PreviewEffects(SorcererStreetBattleParams Params, List<BaseEffect> ListEffect)
        {
            AISpellPreview PreviousPreview = Params.AISpellPreview;
            SpellActivationContext PreviousSpell = Params.GlobalSpellContext;
            SorcererStreetBattleContext PreviousContext = new SorcererStreetBattleContext(Params.GlobalContext);
            Player PreviousPlayer = Params.GlobalPlayerContext.ActivePlayer;
            int PreviousPlayerIndex = Params.GlobalPlayerContext.ActivePlayerIndex;
            try
            {
                SorcererStreetMap Map = Params.Map;
                CreatureCard TargetCreature = null;
                if (SpellContext.Terrain != null)
                {
                    TargetCreature = SpellContext.Terrain.DefendingCreature;
                }
                int TargetIndex = Map.ListPlayer.IndexOf(SpellContext.Target);
                Params.AISpellPreview = this;
                Params.GlobalSpellContext = SpellContext;
                Params.GlobalContext.SetMapEffectTarget(Map, TargetCreature, TargetIndex, SpellContext.Terrain, TargetCreature, TargetIndex);
                Params.GlobalContext.Selection = SpellContext;
                Params.GlobalPlayerContext.SetPlayer(TargetIndex, SpellContext.Target);

                bool ForecastingCreature = ExpectedCreatureState != null;
                foreach (BaseEffect Effect in ListEffect)
                {
                    if (!Effect.PreviewForAI() && (!ForecastingCreature || ExpectedCreatureState != null))
                    {
                        return false;
                    }

                    if (ExpectedCreatureState != null && (ExpectedCreatureState.HP == 0 || ExpectedCreatureState.ReturnsToHand))
                    {
                        ExpectedCreatureState = null;
                    }
                }
                return true;
            }
            finally
            {
                Params.AISpellPreview = PreviousPreview;
                Params.GlobalSpellContext = PreviousSpell;
                Params.GlobalContext.RestoreActivation(PreviousContext);
                Params.GlobalPlayerContext.SetPlayer(PreviousPlayerIndex, PreviousPlayer);
            }
        }

        public Player.PlayerAbilities GetDiceAbilitiesForEditing()
        {
            if (DiceAbilities == null && BaseDiceAbilities != null)
            {
                DiceAbilities = new Player.PlayerAbilities(BaseDiceAbilities);
            }
            return DiceAbilities;
        }
    }
}
