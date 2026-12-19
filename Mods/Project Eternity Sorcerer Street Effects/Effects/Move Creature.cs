using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class MoveCreatureEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Move Creature";

        public MoveCreatureEffect()
            : base(Name, false)
        {
        }

        public MoveCreatureEffect(SorcererStreetBattleParams Params)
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

        public override bool PreviewForAI()
        {
            if (Params.AIEffectPreview.SpellContext == null)
            {
                return false;
            }

            AISpellResourcesEstimates ResourceEstimates = Params.AIEffectPreview.ResourceEstimates;
            SpellActivationContext SpellContext = Params.AIEffectPreview.SpellContext;
            if (SpellContext.HandSpell != null && SpellContext.HandSpell.DiscardCost != 0)
            {
                return false;
            }

            long BoardGoldValue = ActionPanelCreatureMovement.GetSpellMoveValue(Params.Map, SpellContext, ResourceEstimates.SpellCost);
            ResourceEstimates.AddBoardGoldEstimate(BoardGoldValue);

            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            SpellActivationContext TargetSpellContext = LocalContext.SpellContext;
            MoveCreature(Params.Map, TargetSpellContext.Terrain, TargetSpellContext.SecondaryTerrain, TargetSpellContext.FollowUp);
            return "Move creature";
        }

        public static void MoveCreature(SorcererStreetMap Map, TerrainSorcererStreet Source, TerrainSorcererStreet Destination, SpellCastFollowUp FollowUp)
        {
            CreatureCard MovingCreature = Source.DefendingCreature;
            Player CreatureOwner = Source.PlayerOwner;
            if (Destination.DefendingCreature != null)
            {
                SpellInvasion Invasion = new SpellInvasion(CreatureOwner, MovingCreature, Source, Destination);
                FollowUp.AddPanel(new ActionPanelSpellInvasionArrival(Map, Invasion));
            }
            else
            {
                Map.RemoveSummonedCreature(Source);
                Map.PlaceSpellCreature(Destination, CreatureOwner, MovingCreature);
                Map.ActivateCreatureMoved(Source, Destination);
                Map.LandEffects.StartEffect(Destination, LandEffectHelper.CreatureRelocationLandingAsset);
                Map.CreatureActions.StartAction(MovingCreature, new CreatureAction(CreatureAction.Animations.FallFromSky));
                SorcererStreetAudio.PlayCreatureLanding(Map);
                FollowUp.AddPanel(new ActionPanelSpellCreatureLanding(Map, Destination));
            }
        }

        protected override BaseEffect DoCopy()
        {
            return new MoveCreatureEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
