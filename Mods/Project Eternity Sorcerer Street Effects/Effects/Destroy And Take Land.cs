using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// The target creature is destroyed, then the creature that uses the ability moves to its land.
    /// </summary>
    public sealed class DestroyAndTakeLandEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Destroy And Take Land";

        public DestroyAndTakeLandEffect()
            : this(null)
        {
        }

        public DestroyAndTakeLandEffect(SorcererStreetBattleParams Params)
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
            SpellActivationContext SpellContext = Params.GlobalSpellContext;
            return SpellContext.TerritoryAbility != null && SpellContext.Terrain != SpellContext.TerritoryAbility.Terrain;
        }

        public override bool PreviewForAI()
        {
            AIExpectedCreatureState ExpectedCreatureState = Params.AIEffectPreview.ExpectedCreatureState;
            if (ExpectedCreatureState == null)
            {
                return false;
            }

            ExpectedCreatureState.HP = 0;
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            SpellActivationContext SpellContext = LocalContext.SpellContext;
            TerrainSorcererStreet TargetTerritory = SpellContext.Terrain;
            Params.Map.KillCreature(TargetTerritory, SpellContext);
            if (TargetTerritory.DefendingCreature == null)
            {
                MoveCreatureEffect.MoveCreature(Params.Map, SpellContext.TerritoryAbility.Terrain, TargetTerritory, SpellContext.FollowUp);
            }

            return "Death";
        }

        protected override BaseEffect DoCopy()
        {
            return new DestroyAndTakeLandEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
