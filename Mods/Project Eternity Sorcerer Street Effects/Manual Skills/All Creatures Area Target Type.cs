using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>A spell cast on every creature of one area the spell user picks.</summary>
    public sealed class SorcererStreetAllCreaturesAreaTargetType : ManualSkillActivationSorcererStreet
    {
        public static string Name = "Sorcerer Street All Creatures Area";

        public SorcererStreetAllCreaturesAreaTargetType()
            : this(null)
        {
        }

        public SorcererStreetAllCreaturesAreaTargetType(SorcererStreetBattleParams Params)
            : base(Name, true, Params)
        {
        }

        public override ManualSkillTarget Copy()
        {
            return new SorcererStreetAllCreaturesAreaTargetType(Params);
        }

        public override void CopyMembers(ManualSkillTarget Copy)
        {
        }

        public override bool CanActivateOnTarget(ManualSkill Spell)
        {
            return GetAffectedTerritoriesByArea(Spell, Params.GlobalSpellContext).Count > 0;
        }

        public override void ActivateSkillFromMenu(ManualSkill Spell)
        {
            SorcererStreetMap Map = Params.Map;
            SpellActivationContext SpellContext = Params.GlobalSpellContext;
            Dictionary<Area, List<TerrainSorcererStreet>> DicAffectedTerritoryByArea = GetAffectedTerritoriesByArea(Spell, SpellContext);
            if (DicAffectedTerritoryByArea.Count == 0)
            {
                Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelSpellChoiceMessage(Map, SpellContext.SpellUser, SpellContext.CastingCard, "No eligible areas for this spell."));
                return;
            }

            List<Area> ListTargetArea = new List<Area>(DicAffectedTerritoryByArea.Keys);
            Map.ListActionMenuChoice.AddToPanelListAndSelect(new AreaChoice(Map, SpellContext, Spell, DicAffectedTerritoryByArea, ListTargetArea));
        }

        public override bool PreviewForAI(ManualSkill Spell)
        {
            SpellActivationContext SpellContext = Params.GlobalSpellContext;
            AISpellPreview Preview = Params.AISpellPreview;
            Preview.ListTargetSpellContext = new List<SpellActivationContext>();
            foreach (KeyValuePair<Area, List<TerrainSorcererStreet>> AffectedArea in GetAffectedTerritoriesByArea(Spell, SpellContext))
            {
                SpellActivationContext AreaSpellContext = new SpellActivationContext(SpellContext);
                AreaSpellContext.TargetArea = AffectedArea.Key;
                foreach (TerrainSorcererStreet AffectedTerritory in AffectedArea.Value)
                {
                    Preview.ListTargetSpellContext.Add(new SpellActivationContext(AreaSpellContext, AffectedTerritory));
                }
            }

            Preview.TargetScoring = new AIBestAreaScoring();
            return true;
        }

        // For each area the spell can be cast on, the territories whose creature it affects. An area chosen earlier leaves only itself.
        public Dictionary<Area, List<TerrainSorcererStreet>> GetAffectedTerritoriesByArea(ManualSkill Spell, SpellActivationContext SpellContext)
        {
            Dictionary<Area, List<TerrainSorcererStreet>> DicAffectedTerritoryByArea = new Dictionary<Area, List<TerrainSorcererStreet>>();
            foreach (Area TargetArea in Params.Map.ListArea)
            {
                if (SpellContext.TargetArea != null && SpellContext.TargetArea != TargetArea)
                {
                    continue;
                }

                SpellActivationContext AreaSpellContext = new SpellActivationContext(SpellContext);
                AreaSpellContext.TargetArea = TargetArea;
                List<TerrainSorcererStreet> ListAffectedTerritory = new List<TerrainSorcererStreet>();
                foreach (TerrainSorcererStreet AreaTerritory in TargetArea.ListTerrainInArea)
                {
                    if (CanCastOnTerritory(Spell, new SpellActivationContext(AreaSpellContext, AreaTerritory)))
                    {
                        ListAffectedTerritory.Add(AreaTerritory);
                    }
                }

                if (ListAffectedTerritory.Count > 0)
                {
                    DicAffectedTerritoryByArea.Add(TargetArea, ListAffectedTerritory);
                }
            }

            return DicAffectedTerritoryByArea;
        }

        public bool CanCastOnTerritory(ManualSkill Spell, SpellActivationContext TargetSpellContext)
        {
            SorcererStreetMap Map = Params.Map;
            TerrainSorcererStreet TargetTerritory = TargetSpellContext.Terrain;
            if (TargetTerritory.DefendingCreature == null || TargetTerritory.TerrainTypeIndex == 0)
            {
                return false;
            }

            return MapSpellCast.AllowsTerrainSpell(Spell, TargetTerritory, TargetSpellContext.SpellType, false) && MapSpellCast.CanActivateSpellEffects(Map, Spell, TargetSpellContext)
                && MapSpellCast.MeetsSpellRequirements(Map, Spell, TargetSpellContext);
        }

        private sealed class AreaChoice : ActionPanelSpellChoice
        {
            private readonly SpellActivationContext SpellContext;
            private readonly ManualSkill Spell;
            private readonly Dictionary<Area, List<TerrainSorcererStreet>> DicAffectedTerritoryByArea;
            private readonly List<Area> ListTargetArea;
            private Camera3D AreaCamera;
            private Camera3D PreviousCamera;
            private Vector3 CameraOffset;

            public AreaChoice(SorcererStreetMap Map, SpellActivationContext SpellContext, ManualSkill Spell, Dictionary<Area, List<TerrainSorcererStreet>> DicAffectedTerritoryByArea, List<Area> ListTargetArea)
                : base(Map, SpellContext.SpellUser, "Select an area", ListTargetArea.Count)
            {
                this.SpellContext = SpellContext;
                this.Spell = Spell;
                this.DicAffectedTerritoryByArea = DicAffectedTerritoryByArea;
                this.ListTargetArea = ListTargetArea;
            }

            public override void OnSelect()
            {
                if (AreaCamera == null && Map.Camera3D != null)
                {
                    PreviousCamera = Map.Camera3DOverride;
                    Camera3D BoardCamera = Map.Camera3D;
                    if (PreviousCamera != null)
                    {
                        BoardCamera = PreviousCamera;
                    }

                    CameraOffset = BoardCamera.CameraPosition3D - BoardCamera.LookAtTarget;
                    AreaCamera = new DefaultCamera(GameScreen.GraphicsDevice);
                    AreaCamera.Projection = BoardCamera.Projection;
                    AreaCamera.CameraRotation = BoardCamera.CameraRotation;
                    Map.Camera3DOverride = AreaCamera;
                }

                ShowArea();
            }

            public override void DoUpdate(GameTime GameTime)
            {
                int PreviousArea = ActionMenuCursor;
                base.DoUpdate(GameTime);
                if (ActionMenuCursor != PreviousArea)
                {
                    ShowArea();
                }
            }

            private void ShowArea()
            {
                Area HighlightedArea = ListTargetArea[ActionMenuCursor];
                Map.ListHighlightedTerrain.Clear();
                Map.ListHighlightedTerrain.AddRange(HighlightedArea.ListTerrainInArea);
                if (AreaCamera != null)
                {
                    Vector3 Minimum = HighlightedArea.ListTerrainInArea[0].WorldPosition;
                    Vector3 Maximum = Minimum;
                    foreach (TerrainSorcererStreet Territory in HighlightedArea.ListTerrainInArea)
                    {
                        Minimum = Vector3.Min(Minimum, Territory.WorldPosition);
                        Maximum = Vector3.Max(Maximum, Territory.WorldPosition);
                    }

                    Vector3 Center = (Minimum + Maximum) / 2;
                    AreaCamera.LookAtTarget = new Vector3(Center.X, Center.Z, Center.Y);
                    float CameraDistance = MathHelper.Max(CameraOffset.Length(), Vector3.Distance(Minimum, Maximum) * 1.5f);
                    AreaCamera.CameraPosition3D = AreaCamera.LookAtTarget + Vector3.Normalize(CameraOffset) * CameraDistance;
                    AreaCamera.View = Matrix.CreateLookAt(AreaCamera.CameraPosition3D, AreaCamera.LookAtTarget, Vector3.Up);
                }
            }

            protected override int GetPreferredChoiceIndex()
            {
                SpellActivationContext PlannedSpell = Map.PendingAISpellContext;
                if (PlannedSpell != null)
                {
                    return ListTargetArea.IndexOf(PlannedSpell.TargetArea);
                }

                return 0;
            }

            protected override string GetChoiceLabel(int ChoiceIndex)
            {
                return ListTargetArea[ChoiceIndex].Name;
            }

            protected override void Choose(int ChoiceIndex)
            {
                RestoreBoardView();
                Area ChosenArea = ListTargetArea[ChoiceIndex];
                SpellActivationContext AreaSpellContext = new SpellActivationContext(SpellContext);
                AreaSpellContext.TargetArea = ChosenArea;
                Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelAllCreatureInAreaSpellConfirm(Map, AreaSpellContext, Spell, DicAffectedTerritoryByArea[ChosenArea], Map.ListPlayer.IndexOf(SpellContext.SpellUser)));
            }

            protected override void OnCancelPanel()
            {
                RestoreBoardView();
                base.OnCancelPanel();
            }

            private void RestoreBoardView()
            {
                Map.ListHighlightedTerrain.Clear();
                if (AreaCamera != null && Map.Camera3DOverride == AreaCamera)
                {
                    Map.Camera3DOverride = PreviousCamera;
                }
            }
        }
    }
}
