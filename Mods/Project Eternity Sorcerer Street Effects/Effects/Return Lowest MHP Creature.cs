using System.IO;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ReturnLowestMhpCreatureEffect : SorcererStreetCreatureEffect
    {
        public static string Name = "Sorcerer Street Return Lowest MHP Creature";

        public ReturnLowestMhpCreatureEffect()
            : base(Name, false)
        {
        }

        public ReturnLowestMhpCreatureEffect(SorcererStreetBattleParams Params)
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

        protected override bool PreviewCreatureForAI()
        {
            AIExpectedCreatureState ExpectedCreatureState = Params.AISpellPreview.ExpectedCreatureState;
            ExpectedCreatureState.ReturnsToHand = true;
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            SpellActivationContext TargetSpellContext = LocalContext.SpellContext;
            TerrainSorcererStreet SelectedTerritory = TargetSpellContext.Terrain;
            CreatureCard Creature = SelectedTerritory.DefendingCreature;
            Player Owner = SelectedTerritory.PlayerOwner;
            CreatureCard ReturnedCreature = (CreatureCard)Creature.Copy(Params.DicRequirement, Params.DicEffect, Params.DicAutomaticSkillTarget, Params.DicManualSkillTarget);
            Params.Map.RemoveSummonedCreature(SelectedTerritory);
            ReturnedCreature.Enchant = null;
            ReturnedCreature.ClearAbilities();
            Owner.ListCardInHand.Add(ReturnedCreature);
            Params.Map.UpdateTotalMagic();
            return "Return lowest MHP creature";
        }

        protected override BaseEffect DoCopy()
        {
            return new ReturnLowestMhpCreatureEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
