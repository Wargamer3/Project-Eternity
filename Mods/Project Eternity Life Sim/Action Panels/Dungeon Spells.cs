using System;
using System.Collections.Generic;
using System.Globalization;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class ActionPanelDungeonSpells : ActionPanelLifeSimPlayer
    {
        readonly DungeonCharacterMind Mind;
        readonly string PartyId;
        readonly List<SpellCard> Cards;
        List<PlayerCharacter> Targets;
        readonly List<string> TargetLabels;
        SpellCard Selected;
        int Cursor;
        string Feedback = "";
        double RefreshRemaining;

        public bool IsCurrent => Owner.Session != null && Owner.Session.InDungeon
            && Owner.Session.PartyId == PartyId && Mind.Member != null
            && Mind.Member.Seat >= 0 && Mind.Member.Seat == Owner.Session.Seat && Mind.Run.Party.Find(PartyId) == Mind.Member
            && Mind.Member.Body == Mind.Owner && Mind.Owner.DungeonMind == Mind
            && Mind.Run.FloorOf.TryGetValue(PartyId, out int Floor) && Floor == Mind.Floor.Index
            && Mind.Owner.CurrentHP > 0 && !Mind.Owner.Combat.Dead && !Mind.Owner.Combat.KnockedOut && !Mind.Owner.Combat.Dying;

        public ActionPanelDungeonSpells(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, DungeonCharacterMind Mind)
            : base("DungeonSpells", Owner, MapManager, Panels, false)
        {
            Cards = new List<SpellCard>();
            Targets = new List<PlayerCharacter>();
            TargetLabels = new List<string>();
            this.Mind = Mind;
            if (Mind.Member != null)
            {
                PartyId = Mind.Member.Id;
            }
            else
            {
                PartyId = null;
            }
        }

        public override void OnSelect()
        {
            Cards.Clear();
            Cards.AddRange(Mind.Owner.Combat.CombatSpellLoadout);
            Selected = null;
            Cursor = 0;
        }

        public void Back()
        {
            if (Selected == null)
            {
                RemoveFromPanelList(this);
            }
            else
            {
                Selected = null;
                Cursor = 0;
                Feedback = "";
            }
        }

        public bool ChooseSpell(SpellCard Card)
        {
            if (!IsCurrent || !Mind.Owner.Combat.CombatSpellLoadout.Contains(Card))
            {
                Feedback = "This dungeon spell selection is no longer available.";
                Mind.Owner.Logs.AddLog(Feedback);
                return false;
            }
        
        
            Selected = Card;
            if ((Owner.Session.View == CameraStyle.Eyes || Owner.Session.View == CameraStyle.Orbit) && Owner.Camera != null)
            {
                bool Started = DungeonCombatPresentation.QuickCast(Mind, Card, Owner.Camera, out Feedback);
                if (Started)
                {
                    RemoveFromPanelList(this);
                }
                else
                {
                    Selected = null;
                }
        
                return Started;
            }
        
            Targets = Mind.SpellTargets(Card);
            RememberTargetLabels();
            Cursor = 0;
            RefreshRemaining = 0.25d;
            Feedback = Availability();
            return true;
        }

        public bool CastAt(PlayerCharacter Target)
        {
            if (!IsCurrent || Selected == null)
            {
                Feedback = "This dungeon spell selection is no longer available.";
                Mind.Owner.Logs.AddLog(Feedback);
                return false;
            }

            bool Started = Mind.BeginSpell(Target, Selected);
            Feedback = Mind.SpellStatus;
            if (Started)
            {
                RemoveFromPanelList(this);
            }

            return Started;
        }

        string Availability()
        {
            if (Targets.Count > 0)
            {
                return "";
            }

            Mind.CanBeginSpell(null, Selected, out string Reason);
            if (Reason.StartsWith("Invalid dungeon spell target", StringComparison.Ordinal))
            {
                return "No valid visible targets in range.";
            }
            else
            {
                return Reason;
            }
        }

        public void RefreshTargets()
        {
            if (Selected == null)
            {
                return;
            }

            bool HadTarget = Cursor >= 0 && Cursor < Targets.Count;
            PlayerCharacter Previous;
            if (HadTarget)
            {
                Previous = Targets[Cursor];
            }
            else
            {
                Previous = null;
            }
            Targets = Mind.SpellTargets(Selected);
            RememberTargetLabels();
            if (HadTarget)
            {
                Cursor = Targets.IndexOf(Previous);
            }
            else
            {
                Cursor = -1;
            }
            Feedback = Availability();
            RefreshRemaining = 0.25d;
        }

        void RememberTargetLabels()
        {
            TargetLabels.Clear();
            foreach (PlayerCharacter ActiveTarget in Targets)
            {
                TargetLabels.Add(TargetLabel(Mind.Owner, ActiveTarget));
            }
        }

        public bool ConfirmSelection()
        {
            int Count;
            if (Selected == null)
            {
                Count = Cards.Count;
            }
            else
            {
                Count = Targets.Count;
            }
            if (Cursor >= 0 && Cursor < Count)
            {
                if (Selected == null)
                {
                    return ChooseSpell(Cards[Cursor]);
                }
                else
                {
                    return CastAt(Targets[Cursor]);
                }
            }

            if (Count > 0)
            {
                Feedback = "Target changed. Choose a target again.";
            }
            else
            {
                Feedback = "No available choices.";
            }
            return false;
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (!IsCurrent)
            {
                RemoveFromPanelList(this);
                Owner.EndKeys();
                return;
            }

            DungeonView.Frame(Owner.Camera, Mind.Run, PartyId);
            if (Owner.KeyPressed(Keys.Escape) || Owner.KeyPressed(Keys.Back) || ActiveInputManager.InputCancelPressed())
            {
                Back();
                Owner.EndKeys();
                return;
            }

            RefreshRemaining -= gameTime.ElapsedGameTime.TotalSeconds;
            if (Selected != null && RefreshRemaining <= 0d)
            {
                RefreshTargets();
            }

            int Count;
            if (Selected == null)
            {
                Count = Cards.Count;
            }
            else
            {
                Count = Targets.Count;
            }
            if (Count > 0 && (ActiveInputManager.InputUpPressed() || Owner.KeyPressed(Keys.Up)))
            {
                int CursorAdjustment;

                if (Cursor <= 0)
                {
                    CursorAdjustment = Count;
                }
                else
                {
                    CursorAdjustment = Cursor;
                }

                Cursor = (CursorAdjustment) - 1;
            }
            else if (Count > 0 && (ActiveInputManager.InputDownPressed() || Owner.KeyPressed(Keys.Down)))
            {
                Cursor = (Cursor + 1) % Count;
            }
            else if (Owner.KeyPressed(Keys.Enter) || ActiveInputManager.InputConfirmPressed())
            {
                ConfirmSelection();
            }

            Owner.EndKeys();
        }

        public static string SpellLabel(PlayerCharacter Character, SpellCard Card)
        {
            string Slots;
            if (Card.Cantrip)
            {
                Slots = "cantrip";
            }
            else
            {
                Slots = "rank " + Card.BaseRank + ", slots " + Character.Combat.Slots[Card.BaseRank];
            }
            string CastingMovementText;

            if (Card.StationaryCasting)
            {
                CastingMovementText = "stationary";
            }
            else
            {
                CastingMovementText = "movement allowed";
            }

            return Card.Name + " (" + Slots + ", " + (Card.Actions * DungeonCombat.SpellSecondsPerAction).ToString("0.0", CultureInfo.InvariantCulture) + "s cast, " + (CastingMovementText) + ")";
        }

        public static string TargetLabel(PlayerCharacter Caster, PlayerCharacter Target)
        {
            if (Target == null)
            {
                return "Self / no target";
            }
        
            if (Target == Caster)
            {
                return Target.Name + " (Self)";
            }
        
            float Feet = Vector3.Distance(Caster.Position, Target.Position) / PracticeMath.ToUnits(1f);
            return Target.Name + " (" + Feet.ToString("0.#", CultureInfo.InvariantCulture) + " ft, HP " + Target.CurrentHP + "/" + Target.MaxHP + ")";
        }

        public override void Draw(CustomSpriteBatch g)
        {
            if (!IsCurrent)
            {
                return;
            }
        
            PlayerCharacter Target;
            if (Selected != null && Cursor >= 0 && Cursor < Targets.Count)
            {
                Target = Targets[Cursor];
            }
            else
            {
                Target = null;
            }
            if (Target != null && Owner.Camera != null && Mind.CanBeginSpell(Target, Selected, out string Reason))
            {
                g.End();
                PlacedBoxDraw.HighlightPerson(g.GraphicsDevice, Target, Owner.Camera.View, Owner.Camera.Projection, Vector3.Zero);
                g.Begin();
            }
        
        
            string SpellSelectionTitle;

            if (Selected == null)
            {
                SpellSelectionTitle = "Choose a dungeon spell";
            }
            else
            {
                SpellSelectionTitle = SpellLabel(Mind.Owner, Selected);
            }

            TextHelper.DrawText(g, SpellSelectionTitle, new Vector2(40, 100), Color.White);
            TextHelper.DrawText(g, "Up/Down choose    Enter / X confirm    Back/Escape / B cancel    World remains live", new Vector2(40, 124), Color.LightGray);
            TextHelper.DrawText(g, Feedback, new Vector2(40, 148), Color.Gold);
            if (Selected != null)
            {
                string RecoveryText = "Recovery " + DungeonCombat.SpellRecoverySeconds.ToString("0.00", CultureInfo.InvariantCulture) + "s; slot spent at start. ";

                string RangeText;

                if (Selected.RangeFeet > 0f)
                {
                    RangeText = "Range " + Selected.RangeFeet.ToString("0.#", CultureInfo.InvariantCulture) + " ft.";
                }
                else
                {
                    RangeText = "Range follows the spell effect.";
                }

                TextHelper.DrawText(g, RecoveryText + (RangeText), new Vector2(40, 172), Color.LightGray);
                TextHelper.DrawText(g, OverworldSpellPresentation.EffectSummary(Mind.Owner, Selected), new Vector2(40, 196), Color.LightGray);
            }
        
        
            int Count;
            if (Selected == null)
            {
                Count = Cards.Count;
            }
            else
            {
                Count = Targets.Count;
            }
            if (Count == 0)
            {
                string EmptySelectionText;

                if (Selected == null)
                {
                    EmptySelectionText = "No spells in this character's loadout.";
                }
                else
                {
                    EmptySelectionText = "No targets available.";
                }

                TextHelper.DrawText(g, EmptySelectionText, new Vector2(40, 228), Color.LightGray);
            }
        
        
            int Rows = Math.Max(1, (g.GraphicsDevice.Viewport.Height - 228) / 24);
            int First = Math.Max(0, Cursor - Rows + 1);
            for (int C = First; C < Math.Min(Count, First + Rows); C++)
            {
                string Label;
                if (Selected == null)
                {
                    Label = SpellLabel(Mind.Owner, Cards[C]);
                }
                else
                {
                    Label = TargetLabels[C];
                }
                string CursorPrefix;

                if (C == Cursor)
                {
                    CursorPrefix = "> ";
                }
                else
                {
                    CursorPrefix = "  ";
                }

                Color SelectedTextColor;

                if (C == Cursor)
                {
                    SelectedTextColor = Color.Yellow;
                }
                else
                {
                    SelectedTextColor = Color.LightGray;
                }

                TextHelper.DrawText(g, (CursorPrefix) + Label, new Vector2(40, 228 + (C - First) * 24), SelectedTextColor);
            }
        }

        public override void DoRead(ByteReader BR)
        {
        }
        public override void DoWrite(ByteWriter BW)
        {
        }
        protected override ActionPanel Copy()
        {
            return new ActionPanelDungeonSpells(Owner, MapManager, ListActionMenuChoice, Mind);
        }
    }
}
