using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>A spell that moves a creature to another territory: the spell user picks the creature's territory, then the destination.</summary>
    public class SorcererStreetCreatureMovementTarget : ManualSkillActivationSorcererStreet
    {
        public static string Name = "Sorcerer Street CreatureMovement Target";

        private byte _MinimumDistance = 1;
        private byte _MaximumDistance = 1;
        private bool _OwnCreaturesOnly;

        public SorcererStreetCreatureMovementTarget()
            : this(null)
        {
        }

        public SorcererStreetCreatureMovementTarget(SorcererStreetBattleParams Params)
            : this(Name, Params)
        {
        }

        protected SorcererStreetCreatureMovementTarget(string TargetName, SorcererStreetBattleParams Params)
            : base(TargetName, true, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _MinimumDistance = BR.ReadByte();
            _MaximumDistance = BR.ReadByte();
            _OwnCreaturesOnly = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_MinimumDistance);
            BW.Write(_MaximumDistance);
            BW.Write(_OwnCreaturesOnly);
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
            _OwnCreaturesOnly = SourceTarget._OwnCreaturesOnly;
        }

        public override bool CanActivateOnTarget(ManualSkill Spell)
        {
            return GetMovableTerritories(Spell, Params.GlobalSpellContext, Params.Map.ListSummonedCreature).Count > 0;
        }

        public override void ActivateSkillFromMenu(ManualSkill Spell)
        {
            SpellActivationContext SpellContext = Params.GlobalSpellContext;
            ChooseSourceTerritory(Spell, SpellContext, GetMovableTerritories(Spell, SpellContext, Params.Map.ListSummonedCreature));
        }

        public override bool PreviewForAI(ManualSkill Spell)
        {
            SpellActivationContext SpellContext = Params.GlobalSpellContext;
            PreviewMovesForAI(Spell, SpellContext, GetMovableTerritories(Spell, SpellContext, Params.Map.ListSummonedCreature));
            return true;
        }

        // Opens the choice of the territory the creature leaves.
        protected void ChooseSourceTerritory(ManualSkill Spell, SpellActivationContext SpellContext, List<TerrainSorcererStreet> ListMovableTerritory)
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

        // Gives the AI every move the spell allows from the movable territories.
        protected void PreviewMovesForAI(ManualSkill Spell, SpellActivationContext SpellContext, List<TerrainSorcererStreet> ListMovableTerritory)
        {
            AISpellPreview Preview = Params.AISpellPreview;
            Preview.ListTargetSpellContext = new List<SpellActivationContext>();
            foreach (TerrainSorcererStreet SourceTerritory in ListMovableTerritory)
            {
                foreach (TerrainSorcererStreet DestinationTerritory in GetDestinationTerritories(Spell, SourceTerritory, SpellContext.SpellUser, SpellContext.SpellType))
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

        // The territories among ListSourceTerritory whose creature the spell can move.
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

        // Whether the spell can move the creature of the territory TargetSpellContext aims at to at least one destination.
        public bool CanMoveCreature(ManualSkill Spell, SpellActivationContext TargetSpellContext)
        {
            SorcererStreetMap Map = Params.Map;
            Player SpellUser = TargetSpellContext.SpellUser;
            TerrainSorcererStreet SourceTerritory = TargetSpellContext.Terrain;
            if (SourceTerritory.DefendingCreature == null || SourceTerritory.PlayerOwner == null)
            {
                return false;
            }

            if (_OwnCreaturesOnly && SourceTerritory.PlayerOwner != SpellUser)
            {
                return false;
            }

            // The spell's requirements are asked about the creature's owner.
            SpellActivationContext CreatureOwnerSpellContext = new SpellActivationContext(TargetSpellContext);
            CreatureOwnerSpellContext.Target = SourceTerritory.PlayerOwner;
            CreatureOwnerSpellContext.Terrain = SourceTerritory;
            CreatureOwnerSpellContext.SecondaryTerrain = null;
            if (!MapSpellCast.AllowsTerrainSpell(Spell, SourceTerritory, TargetSpellContext.SpellType, true) || !MapSpellCast.MeetsSpellRequirements(Map, Spell, CreatureOwnerSpellContext))
            {
                return false;
            }

            return GetDestinationTerritories(Spell, SourceTerritory, SpellUser, TargetSpellContext.SpellType).Count > 0;
        }

        // The creature lands within the distance range. It can take a vacant land, or invade an enemy territory when neither side forbids invasions.
        public List<TerrainSorcererStreet> GetDestinationTerritories(ManualSkill Spell, TerrainSorcererStreet SourceTerritory, Player SpellUser, SpellCard.SpellTypes SpellType)
        {
            SorcererStreetMap Map = Params.Map;
            Player CreatureOwner = SourceTerritory.PlayerOwner;
            bool CanInvade = !SpellUser.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).InvasionLimit;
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

                CreatureCard Defender = DestinationTerritory.DefendingCreature;
                if (Defender != null)
                {
                    if (!CanInvade || DestinationTerritory.PlayerOwner.TeamIndex == CreatureOwner.TeamIndex)
                    {
                        continue;
                    }

                    if (Defender.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).InvasionProtection)
                    {
                        continue;
                    }
                }

                if (MapSpellCast.AllowsTerrainSpell(Spell, DestinationTerritory, SpellType, true))
                {
                    ListDestinationTerritory.Add(DestinationTerritory);
                }
            }

            return ListDestinationTerritory;
        }

        // The player confirmed the move: the discards are chosen first when the spell costs any.
        public void PayDiscardsAndCastSpell(ManualSkill Spell, SpellActivationContext TargetSpellContext)
        {
            SorcererStreetMap Map = Params.Map;
            int DiscardCost = ActionPanelSpellDiscards.GetDiscardCost(Map, TargetSpellContext.HandSpell);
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

        // Whether the spell can still move the chosen creature to the chosen destination.
        public bool CanMoveCreatureToDestination(ManualSkill Spell, SpellActivationContext TargetSpellContext)
        {
            if (!CanMoveCreature(Spell, TargetSpellContext))
            {
                return false;
            }

            return GetDestinationTerritories(Spell, TargetSpellContext.Terrain, TargetSpellContext.SpellUser, TargetSpellContext.SpellType).Contains(TargetSpellContext.SecondaryTerrain);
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
        [Description("Whether the spell can only move creatures of the spell user.")]
        [DefaultValue(false)]
        public bool OwnCreaturesOnly
        {
            get
            {
                return _OwnCreaturesOnly;
            }
            set
            {
                _OwnCreaturesOnly = value;
            }
        }

        #endregion
    }
}
