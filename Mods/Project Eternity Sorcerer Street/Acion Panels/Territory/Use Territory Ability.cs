using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Skill;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class ActionPanelUseTerritoryAbility : ActionPanelSorcererStreet
    {
        private const string PanelName = "Territory Ability";

        private int ActivePlayerIndex;
        private Player ActivePlayer;
        private TerrainSorcererStreet ActiveTerrain;
        private CreatureCard AbilityCreature;
        private bool AbilityStarted;
        private readonly SpellActivationContext AISelectedSpellContext;
        private double AITimer;

        public ActionPanelUseTerritoryAbility(SorcererStreetMap Map)
            : base(PanelName, Map, false)
        {
        }

        public ActionPanelUseTerritoryAbility(SorcererStreetMap Map, int ActivePlayerIndex, TerrainSorcererStreet ActiveTerrain, SpellActivationContext AISelectedSpellContext = null)
            : base(PanelName, Map, false)
        {
            this.ActivePlayerIndex = ActivePlayerIndex;
            ActivePlayer = Map.ListPlayer[ActivePlayerIndex];
            this.ActiveTerrain = ActiveTerrain;
            this.AISelectedSpellContext = AISelectedSpellContext;
        }

        public override void OnSelect()
        {
            if (AbilityStarted)
            {
                CancelTerritoryAbility(Map);
                AbilityStarted = false;
                if (ActiveTerrain.DefendingCreature == AbilityCreature && ActiveTerrain.PlayerOwner == ActivePlayer)
                {
                    return;
                }
            }
            AbilityCreature = ActiveTerrain.DefendingCreature;
            if (!CanConfirmAbility())
            {
                RemoveFromPanelList(this);
            }
        }

        private bool CanConfirmAbility()
        {
            return !AbilityStarted && ActiveTerrain.DefendingCreature == AbilityCreature && CanUseTerritoryAbility(Map, ActivePlayer, ActiveTerrain);
        }

        public static bool HasTerritoryAbility(SorcererStreetMap Map, Player CreatureOwner, TerrainSorcererStreet SourceTerritory)
        {
            return CreatureOwner != null && Map.ListPlayer.Contains(CreatureOwner) && SourceTerritory != null && SourceTerritory.DefendingCreature != null
                && SourceTerritory.DefendingCreature.TerritoryAbility != null;
        }

        public static int GetTerritoryAbilityCost(TerrainSorcererStreet SourceTerritory)
        {
            return SourceTerritory.DefendingCreature.TerritoryAbility.ActivationCost;
        }

        public static bool CanUseTerritoryAbility(SorcererStreetMap Map, Player CreatureOwner, TerrainSorcererStreet SourceTerritory)
        {
            if (CreatureOwner == null || !Map.ListPlayer.Contains(CreatureOwner) || SourceTerritory == null || SourceTerritory.PlayerOwner != CreatureOwner
                || SourceTerritory.DefendingCreature == null || !CreatureOwner.ListSummonedCreature.Contains(SourceTerritory) || !Map.ListSummonedCreature.Contains(SourceTerritory)
                || !Map.GlobalSorcererStreetBattleContext.SkillActivation.CanCreatureUseEffect(SourceTerritory.DefendingCreature)
                || Map.GetGlobalCreatureAbilities().DisableTerritoryAbilities)
            {
                return false;
            }

            if (!HasTerritoryAbility(Map, CreatureOwner, SourceTerritory))
            {
                return false;
            }

            int AbilityCost = GetTerritoryAbilityCost(SourceTerritory);
            return AbilityCost >= 0 && CreatureOwner.Gold >= AbilityCost;
        }

        public static bool CanUseTerritoryAbilityForAI(AITerritoryCommands Decision)
        {
            foreach (TerrainSorcererStreet OwnedTerritory in Decision.ListOwnedTerritory)
            {
                if (CanUseTerritoryAbility(Decision.Map, Decision.ActivePlayer, OwnedTerritory) && GetTerritoryAbilityCost(OwnedTerritory) <= Decision.SpendableGold)
                {
                    return true;
                }
            }

            return false;
        }

        public static TerrainSorcererStreet GetTerritoryAbilityForAI(AITerritoryCommands Decision, out SpellActivationContext AISelectedSpellContext)
        {
            AISelectedSpellContext = null;
            AISpellForecast Forecast = new AISpellForecast(Decision.Map, Decision.ActivePlayer, Decision.GoldReserve);
            List<AIScoredTerritory> ListScoredTerritory = new List<AIScoredTerritory>();
            Dictionary<TerrainSorcererStreet, SpellActivationContext> DicSpellContextBySource = new Dictionary<TerrainSorcererStreet, SpellActivationContext>();
            foreach (TerrainSorcererStreet OwnedTerritory in Decision.ListOwnedTerritory)
            {
                SpellActivationContext AbilitySpellContext = Forecast.GetTerritoryAbilitySpellContextForAI(OwnedTerritory, out long AbilityValue);
                if (AbilityValue > 0)
                {
                    AIScoredTerritory.InsertByScore(ListScoredTerritory, new AIScoredTerritory(OwnedTerritory, AbilityValue));
                    DicSpellContextBySource.Add(OwnedTerritory, AbilitySpellContext);
                }
            }

            for (int S = 0; S < ListScoredTerritory.Count; S++)
            {
                if (!AITerritoryCommands.IsScoredTerritorySkippedAI(S, ListScoredTerritory.Count))
                {
                    TerrainSorcererStreet AbilitySource = ListScoredTerritory[S].Territory;
                    AISelectedSpellContext = DicSpellContextBySource[AbilitySource];
                    return AbilitySource;
                }
            }

            return null;
        }

        public static TerritoryAbilitySource BeginTerritoryAbility(SorcererStreetMap Map, Player CreatureOwner, TerrainSorcererStreet SourceTerritory, ManualSkill Spell)
        {
            Map.PendingTerritoryAbility = new TerritoryAbilitySource(CreatureOwner, SourceTerritory, Spell);
            Map.GlobalPlayerContext.SetPlayer(Map.ListPlayer.IndexOf(CreatureOwner), CreatureOwner);
            return Map.PendingTerritoryAbility;
        }

        public static void CancelTerritoryAbility(SorcererStreetMap Map)
        {
            Map.PendingTerritoryAbility = null;
        }

        public bool Confirm()
        {
            if (!CanConfirmAbility())
            {
                return false;
            }

            ManualSkill Spell = new ManualSkill(AbilityCreature.TerritoryAbility);
            TerritoryAbilitySource TerritoryAbility = BeginTerritoryAbility(Map, ActivePlayer, ActiveTerrain, Spell);
            Map.PendingAISpellContext = AISelectedSpellContext;
            AbilityStarted = true;

            SorcererStreetBattleParams Params = Map.SorcererStreetParams;
            Params.GlobalSpellContext = new SpellActivationContext(TerritoryAbility);
            Spell.ActiveSkillFromMenu();
            return true;
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (!ActivePlayer.IsPlayerControlled)
            {
                AITimer += gameTime.ElapsedGameTime.TotalSeconds;
                if (AITimer >= 0.6)
                {
                    if (Confirm())
                    {
                        SorcererStreetAudio.PlayMenuConfirm(Map);
                    }
                    else
                    {
                        RemoveFromPanelList(this);
                    }
                }
                return;
            }

            if (InputHelper.InputUpPressed() || InputHelper.InputDownPressed())
            {
                ActionMenuCursor = 1 - ActionMenuCursor;
                SorcererStreetAudio.PlayMenuCursor(Map);
            }
            else if (InputHelper.InputConfirmPressed())
            {
                if (ActionMenuCursor == 0)
                {
                    if (Confirm())
                    {
                        SorcererStreetAudio.PlayMenuConfirm(Map);
                    }
                }
                else
                {
                    SorcererStreetAudio.PlayMenuCancel(Map);
                    RemoveFromPanelList(this);
                }
            }
            else if (InputHelper.InputCancelPressed())
            {
                RemoveFromPanelList(this);
            }
        }

        protected override void OnCancelPanel()
        {
            CancelTerritoryAbility(Map);
            AbilityStarted = false;
        }

        public override void DoRead(ByteReader BR)
        {
            ActivePlayerIndex = BR.ReadInt32();
            ActivePlayer = Map.ListPlayer[ActivePlayerIndex];
            ActiveTerrain = Map.ReadTerritory(BR);
        }

        public override void DoWrite(ByteWriter BW)
        {
            BW.AppendInt32(ActivePlayerIndex);
            Map.WriteTerritory(BW, ActiveTerrain);
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelUseTerritoryAbility(Map);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            float Ratio = Constants.Height / 720f;
            Vector2 Position = new Vector2(Constants.Width / 2 - 240 * Ratio, Constants.Height / 3);
            MenuHelper.DrawNamedBox(g, "Menu", Position, 480 * Constants.Height / 720, 150 * Constants.Height / 720);
            Vector2 TextPosition = Position + new Vector2(30, 20) * Ratio;
            g.DrawString(Map.fntMenuText, AbilityCreature.Name + ": use territory ability?", TextPosition, SorcererStreetMap.TextColor);
            TextPosition.Y += Map.fntMenuText.LineSpacing;
            Color UseAbilityColor = Color.Gray;
            if (CanConfirmAbility())
            {
                UseAbilityColor = SorcererStreetMap.TextColor;
            }
            g.DrawString(Map.fntMenuText, "Use ability", TextPosition, UseAbilityColor);
            TextPosition.Y += Map.fntMenuText.LineSpacing;
            g.DrawString(Map.fntMenuText, "Return", TextPosition, SorcererStreetMap.TextColor);
            MenuHelper.DrawFingerIcon(g, Position + new Vector2(0, 20 + Map.fntMenuText.LineSpacing * (ActionMenuCursor + 1)) * Ratio);
            ActionPanelPlayerDefault.DrawPlayerInformation(g, Map, ActivePlayer);
            ActionPanelPlayerDefault.DrawLandInformationBottom(g, Map, ActiveTerrain);
        }
    }
}
