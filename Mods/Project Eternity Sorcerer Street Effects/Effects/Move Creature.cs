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
            AISpellResourcesEstimates ResourceEstimates = Params.AISpellPreview.ResourceEstimates;
            SpellActivationContext SpellContext = Params.AISpellPreview.SpellContext;
            if (SpellContext.HandSpell.DiscardCost != 0)
            {
                return false;
            }

            long BoardGoldValue = ActionPanelCreatureMovement.GetSpellMoveValue(Params.Map, SpellContext, ResourceEstimates.SpellCost);
            ResourceEstimates.AddBoardGoldEstimate(BoardGoldValue);

            return true;
        }

        protected override string DoExecuteEffect()
        {
            SpellActivationContext SpellTargets = LocalContext.RequireSelection();
            MoveCreature(Params.Map, SpellTargets.Terrain, SpellTargets.SecondaryTerrain);
            return "Move creature";
        }

        public static void MoveCreature(SorcererStreetMap Map, TerrainSorcererStreet Source, TerrainSorcererStreet Destination)
        {
            CreatureCard MovingCreature = Source.DefendingCreature;
            Player CreatureOwner = Source.PlayerOwner;
            if (Destination.DefendingCreature != null)
            {
                SpellInvasion Invasion = new SpellInvasion(CreatureOwner, MovingCreature, Source, Destination);
                Map.SorcererStreetParams.QueueSpellFollowUp(new ActionPanelSpellInvasion(Map, Invasion));
            }
            else
            {
                Map.RemoveSummonedCreature(Source);
                Map.PlaceSpellCreature(Destination, CreatureOwner, MovingCreature);
                EnchantHelper.OnCreatureMoved(Map, Source, Destination);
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
