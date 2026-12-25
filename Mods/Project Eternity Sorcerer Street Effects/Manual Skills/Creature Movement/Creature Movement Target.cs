using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SorcererStreetCreatureMovementTarget : ManualSkillActivationSorcererStreet
    {
        public enum Sources { Any, Own, AbilityCreature }
        public enum Destinations { Any, Vacant, Enemy }

        public static string Name = "Sorcerer Street CreatureMovement Target";

        private byte _MinimumDistance = 1;
        private byte _MaximumDistance = 1;
        private Sources _Source;
        private Destinations _Destination;

        public SorcererStreetCreatureMovementTarget()
            : this(null)
        {
        }

        public SorcererStreetCreatureMovementTarget(SorcererStreetBattleParams Params)
            : base(Name, true, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _MinimumDistance = BR.ReadByte();
            _MaximumDistance = BR.ReadByte();
            _Source = (Sources)BR.ReadByte();
            _Destination = (Destinations)BR.ReadByte();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_MinimumDistance);
            BW.Write(_MaximumDistance);
            BW.Write((byte)_Source);
            BW.Write((byte)_Destination);
        }

        public override ManualSkillTarget Copy()
        {
            SorcererStreetCreatureMovementTarget NewTarget = new SorcererStreetCreatureMovementTarget(Params);
            NewTarget.CopyMembers(this);
            return NewTarget;
        }

        public override void CopyMembers(ManualSkillTarget Copy)
        {
            SorcererStreetCreatureMovementTarget SourceTarget = (SorcererStreetCreatureMovementTarget)Copy;
            _MinimumDistance = SourceTarget._MinimumDistance;
            _MaximumDistance = SourceTarget._MaximumDistance;
            _Source = SourceTarget._Source;
            _Destination = SourceTarget._Destination;
        }

        public override bool CanActivateOnTarget(ManualSkill Spell)
        {
            SpellActivationContext SpellContext = Params.GlobalSpellContext;
            return GetMovableTerritories(Spell, SpellContext, GetSourceTerritories(SpellContext)).Count > 0;
        }

        public override void ActivateSkillFromMenu(ManualSkill Spell)
        {
            SpellActivationContext SpellContext = Params.GlobalSpellContext;
            ChooseSourceTerritory(Spell, SpellContext, GetMovableTerritories(Spell, SpellContext, GetSourceTerritories(SpellContext)));
        }

        public override bool PreviewForAI(ManualSkill Spell)
        {
            SpellActivationContext SpellContext = Params.GlobalSpellContext;
            PreviewMovesForAI(Spell, SpellContext, GetMovableTerritories(Spell, SpellContext, GetSourceTerritories(SpellContext)));
            return true;
        }

        private List<TerrainSorcererStreet> GetSourceTerritories(SpellActivationContext SpellContext)
        {
            if (_Source != Sources.AbilityCreature)
            {
                return Params.Map.ListSummonedCreature;
            }

            List<TerrainSorcererStreet> ListAbilityTerritory = new List<TerrainSorcererStreet>();
            TerrainSorcererStreet AbilityTerritory = SpellContext.TerritoryAbility.Terrain;
            if (Params.Map.ListSummonedCreature.Contains(AbilityTerritory))
            {
                ListAbilityTerritory.Add(AbilityTerritory);
            }

            return ListAbilityTerritory;
        }

        private void ChooseSourceTerritory(ManualSkill Spell, SpellActivationContext SpellContext, List<TerrainSorcererStreet> ListMovableTerritory)
        {
            SorcererStreetMap Map = Params.Map;
            if (Map.IsOnlineClient || Map.OnlineServer != null)
            {
                return;
            }

            if (ListMovableTerritory.Count == 0)
            {
                Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelSpellChoiceMessage(Map, SpellContext.SpellUser, SpellContext.CastingCard, "No eligible targets for this spell."));
            }
            else
            {
                Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelCreatureMovementSourceChoice(Map, this, Spell, SpellContext, ListMovableTerritory));
            }
        }

        private void PreviewMovesForAI(ManualSkill Spell, SpellActivationContext SpellContext, List<TerrainSorcererStreet> ListMovableTerritory)
        {
            AIEffectPreview Preview = Params.AIEffectPreview;
            Preview.ListTargetSpellContext = new List<SpellActivationContext>();
            foreach (TerrainSorcererStreet SourceTerritory in ListMovableTerritory)
            {
                foreach (TerrainSorcererStreet DestinationTerritory in GetDestinationTerritories(Spell, SourceTerritory, SpellContext.SpellType))
                {
                    SpellActivationContext MoveSpellContext = new SpellActivationContext(SpellContext);
                    MoveSpellContext.Target = SpellContext.SpellUser;
                    MoveSpellContext.Terrain = SourceTerritory;
                    MoveSpellContext.SecondaryTerrain = DestinationTerritory;
                    Preview.ListTargetSpellContext.Add(MoveSpellContext);
                }
            }

            Preview.TargetScoring = new AIBestTargetScoring();
        }

        public List<TerrainSorcererStreet> GetMovableTerritories(ManualSkill Spell, SpellActivationContext SpellContext, List<TerrainSorcererStreet> ListSourceTerritory)
        {
            List<TerrainSorcererStreet> ListMovableTerritory = new List<TerrainSorcererStreet>();
            foreach (TerrainSorcererStreet SourceTerritory in ListSourceTerritory)
            {
                SpellActivationContext SourceTerritorySpellContext = new SpellActivationContext(SpellContext);
                SourceTerritorySpellContext.Target = SpellContext.SpellUser;
                SourceTerritorySpellContext.Terrain = SourceTerritory;
                if (CanMoveCreature(Spell, SourceTerritorySpellContext))
                {
                    ListMovableTerritory.Add(SourceTerritory);
                }
            }

            return ListMovableTerritory;
        }

        public bool CanMoveCreature(ManualSkill Spell, SpellActivationContext TargetSpellContext)
        {
            SorcererStreetMap Map = Params.Map;
            Player SpellUser = TargetSpellContext.SpellUser;
            TerrainSorcererStreet SourceTerritory = TargetSpellContext.Terrain;
            if (SourceTerritory.DefendingCreature == null || SourceTerritory.PlayerOwner == null)
            {
                return false;
            }

            if (_Source == Sources.Own && SourceTerritory.PlayerOwner != SpellUser)
            {
                return false;
            }

            SpellActivationContext CreatureOwnerSpellContext = new SpellActivationContext(TargetSpellContext);
            CreatureOwnerSpellContext.Target = SourceTerritory.PlayerOwner;
            CreatureOwnerSpellContext.Terrain = SourceTerritory;
            CreatureOwnerSpellContext.SecondaryTerrain = null;
            if (!MapSpellCast.AllowsTerrainSpell(Map, Spell, SourceTerritory, TargetSpellContext.SpellType, true) || !MapSpellCast.MeetsSpellRequirements(Map, Spell, CreatureOwnerSpellContext))
            {
                return false;
            }

            return GetDestinationTerritories(Spell, SourceTerritory, TargetSpellContext.SpellType).Count > 0;
        }

        public List<TerrainSorcererStreet> GetDestinationTerritories(ManualSkill Spell, TerrainSorcererStreet SourceTerritory, SpellCard.SpellTypes SpellType)
        {
            SorcererStreetMap Map = Params.Map;
            Player CreatureOwner = SourceTerritory.PlayerOwner;
            List<TerrainSorcererStreet> ListDestinationTerritory = new List<TerrainSorcererStreet>();

            foreach (TerrainSorcererStreet DestinationTerritory in Map.GetTerritoriesWithinCreatureMovementRange(SourceTerritory, _MinimumDistance, _MaximumDistance))
            {
                if (DestinationTerritory.TerrainTypeIndex >= Map.TerrainHolder.ListTerrainType.Count)
                {
                    continue;
                }

                if (!TerrainSorcererStreet.IsCreatureLand(Map.TerrainHolder.ListTerrainType[DestinationTerritory.TerrainTypeIndex]))
                {
                    continue;
                }

                if (DestinationTerritory.DefendingCreature != null && !DestinationTerritory.CanBeInvadedBy(Map, CreatureOwner))
                {
                    continue;
                }

                if ((_Destination == Destinations.Vacant && DestinationTerritory.DefendingCreature != null) || (_Destination == Destinations.Enemy && DestinationTerritory.DefendingCreature == null))
                {
                    continue;
                }

                if (MapSpellCast.AllowsTerrainSpell(Map, Spell, DestinationTerritory, SpellType, true))
                {
                    ListDestinationTerritory.Add(DestinationTerritory);
                }
            }

            return ListDestinationTerritory;
        }

        public void PayDiscardsAndCastSpell(ManualSkill Spell, SpellActivationContext TargetSpellContext)
        {
            SorcererStreetMap Map = Params.Map;
            int DiscardCost = ActionPanelSpellDiscards.GetDiscardCost(Map, TargetSpellContext);
            List<Card> ListDiscardedCard = new List<Card>(DiscardCost);
            if (DiscardCost == 0)
            {
                CastSpell(Spell, TargetSpellContext, ListDiscardedCard);
                return;
            }

            Card[] ArrayDiscardChoice = ActionPanelSpellDiscards.GetDiscardChoices(TargetSpellContext.SpellUser, TargetSpellContext.CastingCard, ListDiscardedCard, null);
            if (ArrayDiscardChoice.Length < DiscardCost)
            {
                ActionPanelSpellChoiceMessage.ShowCastFailure(Map, TargetSpellContext.SpellUser, TargetSpellContext.CastingCard, TargetSpellContext.Source, "Not enough cards to pay the discard cost.");
                return;
            }

            Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelCreatureMovementDiscards(Map, this, Spell, TargetSpellContext, DiscardCost, ArrayDiscardChoice, ListDiscardedCard));
        }

        public void CastSpell(ManualSkill Spell, SpellActivationContext TargetSpellContext, IReadOnlyList<Card> ListDiscardedCard)
        {
            SorcererStreetMap Map = Params.Map;
            CreatureMovementSpellCast SpellCast = new CreatureMovementSpellCast(Map, this, Spell, TargetSpellContext, ListDiscardedCard);
            if (!Map.IsServer && SpellCast.SourceAnimationSettings != null)
            {
                if (!CanMoveCreatureToDestination(Spell, TargetSpellContext))
                {
                    ActionPanelSpellChoiceMessage.ShowCastFailure(Map, TargetSpellContext.SpellUser, TargetSpellContext.CastingCard, TargetSpellContext.Source, "The selected spell target is no longer available.");
                    return;
                }

                SpellCast.MakeEffectChoices(Spell);

                SpellAnimationSettings AnimationSettings = SpellCast.GetAnimationSettings().ResolveAssets();
                Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelSpellOpeningPhase(Map, new SpellAnimationContent(Map, TargetSpellContext.Terrain, AnimationSettings, SpellCast)));
                return;
            }

            SpellCast.MakeEffectChoices(Spell);
            if (!SpellCast.PayCostsAndApplyEffects())
            {
                SpellCast.ShowCastFailure();
                return;
            }

            SpellCast.ContinueTurnAfterSpell();
        }

        public bool CanMoveCreatureToDestination(ManualSkill Spell, SpellActivationContext TargetSpellContext)
        {
            if (!CanMoveCreature(Spell, TargetSpellContext))
            {
                return false;
            }

            return GetDestinationTerritories(Spell, TargetSpellContext.Terrain, TargetSpellContext.SpellType).Contains(TargetSpellContext.SecondaryTerrain);
        }

        #region Properties

        [Category("Target")]
        [Description("Fewest grid steps a creature can move.")]
        [DefaultValue((byte)1)]
        public byte MinimumDistance
        {
            get
            {
                return _MinimumDistance;
            }
            set
            {
                _MinimumDistance = value;
            }
        }

        [Category("Target")]
        [Description("Most grid steps a creature can move.")]
        [DefaultValue((byte)1)]
        public byte MaximumDistance
        {
            get
            {
                return _MaximumDistance;
            }
            set
            {
                _MaximumDistance = value;
            }
        }

        [Category("Target")]
        [Description("Which creatures can be moved: any creature, only the spell user's creatures, or only the creature using this territory ability.")]
        [DefaultValue(Sources.Any)]
        public Sources Source
        {
            get
            {
                return _Source;
            }
            set
            {
                _Source = value;
            }
        }

        [Category("Target")]
        [Description("Which lands the creature can go to: any land, only the vacant ones, or only the ones of another player.")]
        [DefaultValue(Destinations.Any)]
        public Destinations Destination
        {
            get
            {
                return _Destination;
            }
            set
            {
                _Destination = value;
            }
        }

        #endregion
    }
}
