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
        private readonly TerrainSorcererStreet AITargetTerritory;
        private double AITimer;

        public ActionPanelUseTerritoryAbility(SorcererStreetMap Map)
            : base(PanelName, Map, false)
        {
        }

        public ActionPanelUseTerritoryAbility(SorcererStreetMap Map, int ActivePlayerIndex, TerrainSorcererStreet ActiveTerrain, TerrainSorcererStreet AITargetTerritory = null)
            : base(PanelName, Map, false)
        {
            this.ActivePlayerIndex = ActivePlayerIndex;
            ActivePlayer = Map.ListPlayer[ActivePlayerIndex];
            this.ActiveTerrain = ActiveTerrain;
            this.AITargetTerritory = AITargetTerritory;
        }

        public override void OnSelect()
        {
            if (AbilityStarted)
            {
                Map.CancelTerritoryAbility();
                AbilityStarted = false;
                if (ActiveTerrain.DefendingCreature == AbilityCreature && ActiveTerrain.PlayerOwner == ActivePlayer)
                {
                    return;
                }
            }
            AbilityCreature = ActiveTerrain.DefendingCreature;
            if (!CanUseTerritoryAbility())
            {
                RemoveFromPanelList(this);
            }
        }

        private bool CanUseTerritoryAbility()
        {
            return !AbilityStarted && ActiveTerrain.DefendingCreature == AbilityCreature && Map.CanUseTerritoryAbility(ActivePlayer, ActiveTerrain);
        }

        public bool Confirm()
        {
            if (!CanUseTerritoryAbility())
            {
                return false;
            }

            ManualSkill Spell = new ManualSkill(AbilityCreature.TerritoryAbility);
            TerritoryAbilityCast TerritoryAbility = Map.BeginTerritoryAbility(ActivePlayer, ActiveTerrain, Spell);
            TerritoryAbility.AITargetTerritory = AITargetTerritory;
            AbilityStarted = true;

            SorcererStreetBattleParams Params = Map.SorcererStreetParams;
            SpellActivationContext PreviousSpell = Params.GlobalSpellContext;
            Params.GlobalSpellContext = new SpellActivationContext(TerritoryAbility);
            try
            {
                Spell.ActiveSkillFromMenu();
            }
            finally
            {
                Params.GlobalSpellContext = PreviousSpell;
            }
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
            Map.CancelTerritoryAbility();
            AbilityStarted = false;
        }

        public override void DoRead(ByteReader BR)
        {
            ActivePlayerIndex = BR.ReadInt32();
            ActivePlayer = Map.ListPlayer[ActivePlayerIndex];
            ActiveTerrain = Map.GetTerrain(new Vector3(BR.ReadFloat(), BR.ReadFloat(), BR.ReadFloat()));
        }

        public override void DoWrite(ByteWriter BW)
        {
            BW.AppendInt32(ActivePlayerIndex);
            BW.AppendFloat(ActiveTerrain.WorldPosition.X);
            BW.AppendFloat(ActiveTerrain.WorldPosition.Y);
            BW.AppendFloat(ActiveTerrain.LayerIndex);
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
            if (CanUseTerritoryAbility())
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
