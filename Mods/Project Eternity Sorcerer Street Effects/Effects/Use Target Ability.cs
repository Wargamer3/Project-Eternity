using System.IO;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// The spell user uses the territory ability of the target creature.
    /// </summary>
    public sealed class UseTargetAbilityEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Use Target Ability";

        private sealed class BorrowedAbilityCast : ActionPanelSpellCardChoice
        {
            private readonly SorcererStreetBattleParams Params;
            private readonly Player SpellUser;
            private readonly TerrainSorcererStreet AbilityTerritory;
            private readonly CreatureCard AbilityCreature;

            public BorrowedAbilityCast(SorcererStreetBattleParams Params, Player SpellUser, TerrainSorcererStreet AbilityTerritory)
                : base(Params.Map, SpellUser, null, "Use this ability", 1)
            {
                this.Params = Params;
                this.SpellUser = SpellUser;
                this.AbilityTerritory = AbilityTerritory;
                AbilityCreature = AbilityTerritory.DefendingCreature;
            }

            protected override Card GetChoiceCard(int ChoiceIndex)
            {
                return AbilityCreature;
            }

            protected override void Choose(int ChoiceIndex)
            {
                ManualSkill Ability = new ManualSkill(AbilityCreature.TerritoryAbility);
                SpellActivationContext AbilityContext = CreateAbilityContext(SpellUser, AbilityTerritory, Ability);
                if (SpellUser.IsAIControlled())
                {
                    AISpellForecast Forecast = new AISpellForecast(Map, SpellUser, 0);
                    long AbilityValue = Forecast.GetSkillValueForAI(Ability, AbilityContext, out SpellActivationContext AISelectedSpellContext);
                    if (AbilityValue <= 0)
                    {
                        return;
                    }

                    Map.PendingAISpellContext = AISelectedSpellContext;
                }

                Params.GlobalSpellContext = AbilityContext;
                Ability.ActiveSkillFromMenu();
            }
        }

        public UseTargetAbilityEffect()
            : this(null)
        {
        }

        public UseTargetAbilityEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
        }

        protected override void Save(BinaryWriter BW)
        {
        }

        public static SpellActivationContext CreateAbilityContext(Player SpellUser, TerrainSorcererStreet AbilityTerritory, ManualSkill Ability)
        {
            TerritoryAbilitySource AbilitySource = new TerritoryAbilitySource(AbilityTerritory.PlayerOwner, AbilityTerritory, Ability);
            SpellActivationContext AbilityContext = new SpellActivationContext(AbilitySource);
            AbilityContext.SpellUser = SpellUser;
            AbilityContext.Target = SpellUser;
            AbilityContext.Source = new BorrowedAbilitySource(AbilitySource);
            return AbilityContext;
        }

        public override bool CanActivate()
        {
            TerrainSorcererStreet TargetTerritory = Params.GlobalSpellContext.Terrain;
            return TargetTerritory != null && TargetTerritory.DefendingCreature != null && TargetTerritory.DefendingCreature.TerritoryAbility != null;
        }

        public override bool PreviewForAI()
        {
            AIEffectPreview Preview = Params.AIEffectPreview;
            if (Preview.SpellContext == null || Preview.SpellContext.Terrain == null)
            {
                return false;
            }

            TerrainSorcererStreet AbilityTerritory = Preview.SpellContext.Terrain;
            Player SpellUser = Preview.SpellContext.SpellUser;
            ManualSkill Ability = new ManualSkill(AbilityTerritory.DefendingCreature.TerritoryAbility);
            AISpellForecast Forecast = new AISpellForecast(Params.Map, SpellUser, 0);
            long AbilityValue = Forecast.GetSkillValueForAI(Ability, CreateAbilityContext(SpellUser, AbilityTerritory, Ability), out _);
            if (AbilityValue <= 0)
            {
                Preview.TargetExcludedByAI = true;
                return true;
            }

            Preview.ResourceEstimates.AddBoardGoldEstimate(AbilityValue);
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            SpellActivationContext SpellContext = LocalContext.SpellContext;
            SpellContext.FollowUp.AddEffectChoice(new BorrowedAbilityCast(Params, SpellContext.SpellUser, SpellContext.Terrain));
            return "Use " + SpellContext.Terrain.DefendingCreature.Name + "'s ability";
        }

        protected override BaseEffect DoCopy()
        {
            return new UseTargetAbilityEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
