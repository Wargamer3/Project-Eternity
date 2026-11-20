using System;
using System.Collections.Generic;
using System.Globalization;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public abstract class OverworldEncounterPanel : ActionPanelLifeSimPlayer
    {
        public readonly OverworldEncounter Encounter;
        public readonly PlayerCharacter Character;

        protected OverworldEncounterPanel(string Name, PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter, PlayerCharacter Character)
            : base(Name, Owner, MapManager, Panels, false)
        {
            this.Encounter = Encounter;
            this.Character = Character;
        }

        protected bool IsCurrent()
        {
            return Encounter != null && Encounter.Fight.Active == Character && Character.CurrentHP > 0 && Encounter.HasHostilePair();
        }

        protected override void OnCancelPanel()
        {
            MapManager.sndCancel.Play();
        }
    }

    public class ActionPanelOverworldEncounter : OverworldEncounterPanel
    {
        public ActionPanelOverworldEncounter(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter, PlayerCharacter Character)
            : base("OverworldEncounter", Owner, MapManager, Panels, Encounter, Character)
        {
        }

        public override void OnSelect()
        {
            ListNextChoice.Clear();
            AddChoiceToCurrentPanel(new ActionPanelOverworldEncounterOption(Owner, MapManager, ListActionMenuChoice, Encounter, Character, EncounterOption.Strike));
            AddChoiceToCurrentPanel(new ActionPanelOverworldEncounterOption(Owner, MapManager, ListActionMenuChoice, Encounter, Character, EncounterOption.Stride));
            if (Character.Combat.CombatSpellLoadout.Count > 0)
            {
                AddChoiceToCurrentPanel(new ActionPanelOverworldEncounterOption(Owner, MapManager, ListActionMenuChoice, Encounter, Character, EncounterOption.CastSpell));
            }

            AddChoiceToCurrentPanel(new ActionPanelOverworldEncounterOption(Owner, MapManager, ListActionMenuChoice, Encounter, Character, EncounterOption.RaiseShield));
            AddChoiceToCurrentPanel(new ActionPanelOverworldEncounterOption(Owner, MapManager, ListActionMenuChoice, Encounter, Character, EncounterOption.EndTurn));
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (!IsCurrent())
            {
                RemoveFromPanelList(this);
                Owner.EndKeys();
                return;
            }

            Owner.Session.WatchFight(Character);
            if (NavigateThroughNextChoices(MapManager.sndSelection))
            {
            }
            else if (ConfirmNextChoices(MapManager.sndConfirm))
            {
            }

            Owner.EndKeys();
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelOverworldEncounter(Owner, MapManager, ListActionMenuChoice, Encounter, Character);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            TextHelper.DrawText(g, Character.Name + "    Actions " + Character.Combat.ActionsLeft + "    " + Encounter.Fight.LastResult, new Vector2(40, 48), Color.LightGray);
            TextHelper.DrawText(g, "Up/Down choose    Enter confirm", new Vector2(40, 76), Color.LightGray);
            DrawNextChoice(g);
        }
    }

    public enum EncounterOption { Strike, Stride, CastSpell, RaiseShield, EndTurn, }

    public class ActionPanelOverworldEncounterOption : OverworldEncounterPanel
    {
        private readonly EncounterOption Option;

        public ActionPanelOverworldEncounterOption(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter, PlayerCharacter Character,
            EncounterOption Option)
            : base("OverworldEncounterOption", Owner, MapManager, Panels, Encounter, Character)
        {
            this.Option = Option;
        }

        public override void OnSelect()
        {
            if (!IsCurrent())
            {
                RemoveFromPanelList(this);
                return;
            }

            if (Option == EncounterOption.Stride)
            {
                AddToPanelListAndSelect(new ActionPanelOverworldEncounterStride(Owner, MapManager, ListActionMenuChoice, Encounter, Character));
                RemoveFromPanelList(this);
                return;
            }

            if (Option == EncounterOption.CastSpell)
            {
                AddToPanelListAndSelect(new ActionPanelOverworldEncounterSpellList(Owner, MapManager, ListActionMenuChoice, Encounter, Character));
                RemoveFromPanelList(this);
                return;
            }

            if (Option == EncounterOption.Strike)
            {
                Encounter.TryStrike(Character);
            }
            else if (Option == EncounterOption.RaiseShield)
            {
                Encounter.TryRaiseShield(Character);
            }
            else
            {
                Encounter.EndTurn(Character);
            }

            RemoveFromPanelList(this);
        }

        public override void DoUpdate(GameTime gameTime)
        {
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelOverworldEncounterOption(Owner, MapManager, ListActionMenuChoice, Encounter, Character, Option);
        }

        public override string ToString()
        {
            switch (Option)
            {
                case EncounterOption.Stride:
                    return "Stride";

                case EncounterOption.CastSpell:
                    return "Cast Spell";

                case EncounterOption.RaiseShield:
                    return "Raise Shield";

                case EncounterOption.EndTurn:
                    return "End Turn";

                default:
                    return "Strike";
            }
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }
    }

    public class ActionPanelOverworldEncounterSpellList : OverworldEncounterPanel
    {
        public ActionPanelOverworldEncounterSpellList(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter, PlayerCharacter Character)
            : base("OverworldEncounterSpellList", Owner, MapManager, Panels, Encounter, Character)
        {
        }

        public override void OnSelect()
        {
            ListNextChoice.Clear();
            foreach (SpellCard ActiveCard in Character.Combat.CombatSpellLoadout)
            {
                AddChoiceToCurrentPanel(new ActionPanelOverworldEncounterSpellTargets(Owner, MapManager, ListActionMenuChoice, Encounter, Character, ActiveCard));
            }
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (!IsCurrent())
            {
                RemoveFromPanelList(this);
                Owner.EndKeys();
                return;
            }

            Owner.Session.WatchFight(Character);
            if (NavigateThroughNextChoices(MapManager.sndSelection))
            {
            }
            else if (ConfirmNextChoices(MapManager.sndConfirm))
            {
            }

            Owner.EndKeys();
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelOverworldEncounterSpellList(Owner, MapManager, ListActionMenuChoice, Encounter, Character);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            TextHelper.DrawText(g, Character.Name + "    Choose a spell", new Vector2(40, 48), Color.LightGray);
            DrawNextChoice(g);
        }
    }

    public class ActionPanelOverworldEncounterSpellTargets : OverworldEncounterPanel
    {
        private readonly SpellCard Card;

        public ActionPanelOverworldEncounterSpellTargets(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter, PlayerCharacter Character,
            SpellCard Card)
            : base("OverworldEncounterSpellTargets", Owner, MapManager, Panels, Encounter, Character)
        {
            this.Card = Card;
        }

        public override void OnSelect()
        {
            ListNextChoice.Clear();
            List<PlayerCharacter> ListTargetOptions = OverworldSpellPresentation.TargetOptions(Character, Card, Encounter.Fight.Bodies, Encounter.Fight.Relations);
            if (ListTargetOptions.Count == 0)
            {
                AddChoiceToCurrentPanel(new ActionPanelOverworldEncounterSpellTarget(Owner, MapManager, ListActionMenuChoice, Encounter, Character, Card, null, false));
                return;
            }

            foreach (PlayerCharacter ActiveTarget in ListTargetOptions)
            {
                AddChoiceToCurrentPanel(new ActionPanelOverworldEncounterSpellTarget(Owner, MapManager, ListActionMenuChoice, Encounter, Character, Card, ActiveTarget));
            }
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (!IsCurrent())
            {
                RemoveFromPanelList(this);
                Owner.EndKeys();
                return;
            }

            Owner.Session.WatchFight(Character);
            if (NavigateThroughNextChoices(MapManager.sndSelection))
            {
            }
            else if (ConfirmNextChoices(MapManager.sndConfirm))
            {
            }

            Owner.EndKeys();
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelOverworldEncounterSpellTargets(Owner, MapManager, ListActionMenuChoice, Encounter, Character, Card);
        }

        public override string ToString()
        {
            return OverworldSpellPresentation.ChoiceLabel(Character, Card);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            TextHelper.DrawText(g, Card.Name + "    " + OverworldSpellPresentation.CostAndResources(Character, Card), new Vector2(40, 48), Color.LightGray);
            TextHelper.DrawText(g, OverworldSpellPresentation.EffectSummary(Character, Card), new Vector2(40, 76), Color.LightGray);
            DrawNextChoice(g);
        }
    }

    public class ActionPanelOverworldEncounterSpellTarget : OverworldEncounterPanel
    {
        private readonly SpellCard Card;
        private readonly PlayerCharacter Target;
        private readonly bool CanCast;

        public ActionPanelOverworldEncounterSpellTarget(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter, PlayerCharacter Character,
            SpellCard Card, PlayerCharacter Target)
            : this(Owner, MapManager, Panels, Encounter, Character, Card, Target, true)
        {
        }

        public ActionPanelOverworldEncounterSpellTarget(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter, PlayerCharacter Character,
            SpellCard Card, PlayerCharacter Target, bool CanCast)
            : base("OverworldEncounterSpellTarget", Owner, MapManager, Panels, Encounter, Character)
        {
            this.Card = Card;
            this.Target = Target;
            this.CanCast = CanCast;
            IsEnabled = CanCast;
        }

        public override void OnSelect()
        {
            if (!CanCast)
            {
                Encounter.Fight.LastResult = "No valid targets in range.";
            }
            else if (IsCurrent())
            {
                Encounter.TryCastSpell(Character, Card, Target);
            }

            RemoveFromPanelList(this);
        }

        public override void DoUpdate(GameTime gameTime)
        {
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelOverworldEncounterSpellTarget(Owner, MapManager, ListActionMenuChoice, Encounter, Character, Card, Target, CanCast);
        }

        public override string ToString()
        {
            if (CanCast)
            {
                return OverworldSpellPresentation.TargetLabel(Character, Card, Target, Encounter.Fight.Relations);
            }
            else
            {
                return "No valid targets in range";
            }
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }
    }

    public static class OverworldSpellPresentation
    {
        public static string ChoiceLabel(PlayerCharacter Character, SpellCard Card)
        {
            if (Character == null)
            {
                throw new ArgumentNullException(nameof(Character));
            }

            if (Card == null)
            {
                throw new ArgumentNullException(nameof(Card));
            }

            string SpellRank;
            if (Card.Cantrip)
            {
                SpellRank = "Cantrip";
            }
            else
            {
                SpellRank = "Rank " + Card.BaseRank;
            }
            return Card.Name + " (" + SpellRank + ", " + CostAndResources(Character, Card) + ")";
        }

        public static string CostAndResources(PlayerCharacter Character, SpellCard Card)
        {
            if (Character == null)
            {
                throw new ArgumentNullException(nameof(Character));
            }

            if (Card == null)
            {
                throw new ArgumentNullException(nameof(Card));
            }

            float RangeFeet = EffectiveRangeFeet(Card, ProbeSpell(Character, Card));
            string Range;
            if (RangeFeet <= 0f)
            {
                Range = "no range limit";
            }
            else
            {
                Range = RangeFeet.ToString("0.#", CultureInfo.InvariantCulture) + " ft";
            }
            string Slot;
            if (Card.Cantrip)
            {
                Slot = "no slot";
            }
            else
            {
                Slot = "rank " + Card.BaseRank + " slots " + RemainingSlots(Character, Card);
            }
            string CostAdjustment;

            if (Card.Actions == 1)
            {
                CostAdjustment = " action";
            }
            else
            {
                CostAdjustment = " actions";
            }

            string Cost = Card.Actions + (CostAdjustment);
            string Availability;
            if (Character.Combat.ActionsLeft < Card.Actions)
            {
                Availability = ", not enough actions";
            }
            else
            {
                Availability = string.Empty;
            }
            if (!Card.Cantrip && RemainingSlots(Character, Card) <= 0)
            {
                Availability += ", no slots left";
            }

            return Cost + ", " + Range + ", " + Slot + Availability;
        }

        public static string EffectSummary(PlayerCharacter Character, SpellCard Card)
        {
            if (Character == null)
            {
                throw new ArgumentNullException(nameof(Character));
            }

            if (Card == null)
            {
                throw new ArgumentNullException(nameof(Card));
            }

            if (Card.Spell == null)
            {
                return "Spell details unavailable.";
            }

            if (!string.IsNullOrWhiteSpace(Card.Spell.Description))
            {
                return Card.Spell.Description.Trim();
            }

            StrikeRoll Probe = ProbeSpell(Character, Card);

            List<string> ListDetails = new List<string>();
            if (Probe.IsSpellAttack)
            {
                ListDetails.Add("spell attack");
            }

            if (!string.IsNullOrEmpty(Probe.Save))
            {
                string SaveTypePrefix;

                if (Probe.Basic || FightRoll.HasBasic(Probe))
                {
                    SaveTypePrefix = "basic ";
                }
                else
                {
                    SaveTypePrefix = string.Empty;
                }

                ListDetails.Add((SaveTypePrefix) + Probe.Save + " save");
                if (Probe.AreaFeet > 0f)
                {
                    ListDetails.Add(Probe.AreaFeet.ToString("0.#", CultureInfo.InvariantCulture) + " ft area radius");
                }
            }

            foreach (DamagePacket ActivePacket in Probe.Packets)
            {
                if (ActivePacket.When == "Hit" || ActivePacket.When == "Persistent")
                {
                    string Damage = ActivePacket.Count + "d" + ActivePacket.Faces;
                    if (ActivePacket.Flat != 0)
                    {
                        string DamageAdjustment;

                        if (ActivePacket.Flat > 0)
                        {
                            DamageAdjustment = "+" + ActivePacket.Flat;
                        }
                        else
                        {
                            DamageAdjustment = ActivePacket.Flat.ToString();
                        }

                        Damage += DamageAdjustment;
                    }

                    if (ActivePacket.When == "Persistent")
                    {
                        Damage += " persistent";
                    }

                    ListDetails.Add(Damage + " " + ActivePacket.Type);
                }
            }

            if (Probe.HealAmount > 0)
            {
                string DamageTimingSuffix;

                if (Probe.TemporaryHeal)
                {
                    DamageTimingSuffix = "grant ";
                }
                else
                {
                    DamageTimingSuffix = "heal ";
                }

                ListDetails.Add((DamageTimingSuffix) + Probe.HealAmount + " HP");
            }

            foreach (RollCondition ActiveCondition in Probe.Conditions)
            {
                ListDetails.Add(ActiveCondition.Name + " " + ActiveCondition.Value + " on " + ActiveCondition.When);
            }

            if (Probe.GrantArmor > 0)
            {
                ListDetails.Add("grant +" + Probe.GrantArmor + " armor");
            }

            if (Probe.GrantResistance > 0)
            {
                ListDetails.Add("grant " + Probe.ResistanceType + " resistance " + Probe.GrantResistance);
            }

            if (Probe.GrantImages > 0)
            {
                ListDetails.Add("grant " + Probe.GrantImages + " images");
            }

            if (Probe.GrantHardness > 0)
            {
                ListDetails.Add("grant hardness " + Probe.GrantHardness);
            }

            if (Probe.IsZone)
            {
                ListDetails.Add("create " + Probe.ZoneFeet.ToString("0.#", CultureInfo.InvariantCulture) + " ft zone");
            }

            if (!string.IsNullOrEmpty(Probe.SummonEntry))
            {
                ListDetails.Add("summon " + Probe.SummonEntry);
            }

            if (ListDetails.Count == 0)
            {
                return "No effect details available.";
            }
            else
            {
                return string.Join("; ", ListDetails);
            }
        }

        public static List<PlayerCharacter> TargetOptions(PlayerCharacter Character, SpellCard Card, IEnumerable<PlayerCharacter> Bodies, CombatRelations Relations)
        {
            if (Character == null)
            {
                throw new ArgumentNullException(nameof(Character));
            }

            if (Card == null)
            {
                throw new ArgumentNullException(nameof(Card));
            }

            if (Bodies == null)
            {
                throw new ArgumentNullException(nameof(Bodies));
            }

            return OverworldSpellTargeting.TargetOptions(Character, Card, Bodies, Relations);
        }

        public static string TargetLabel(PlayerCharacter Character, SpellCard Card, PlayerCharacter Target, CombatRelations Relations)
        {
            if (Character == null)
            {
                throw new ArgumentNullException(nameof(Character));
            }

            if (Card == null)
            {
                throw new ArgumentNullException(nameof(Card));
            }

            if (Target == null)
            {
                StrikeRoll Probe = ProbeSpell(Character, Card);
                if (Probe.IsZone)
                {
                    return "Caster location";
                }
                else
                {
                    return "Self / no target";
                }
            }

            string Relationship;
            if (Target == Character)
            {
                Relationship = "Self";
            }
            else
 if (Relations != null && Relations.IsHostile(Character, Target))
                {
                    Relationship = "Hostile";
                }
                else
 if (Relations != null && Relations.IsAllied(Character, Target))
                    {
                        Relationship = "Ally";
                    }
                    else
                    {
                        Relationship = "Neutral";
                    }
            float DistanceFeet = Vector3.Distance(Character.Position, Target.Position) / PracticeMath.ToUnits(1f);
            return Target.Name + " (" + Relationship + ", HP " + Target.CurrentHP + "/" + Target.MaxHP + ", " + DistanceFeet.ToString("0.#", CultureInfo.InvariantCulture) + " ft)";
        }

        private static StrikeRoll ProbeSpell(PlayerCharacter Character, SpellCard Card)
        {
            StrikeRoll Probe = new StrikeRoll();
            Probe.Who = Character;
            if (Card.Cantrip)
            {
                Probe.SpellRank = PracticeMath.CantripRank(Character.Level);
            }
            else
            {
                Probe.SpellRank = Card.BaseRank;
            }
            Probe.Trigger = "Cast";
            List<Trait> ListSelectedTraits;

            if (Card.Spell == null)
            {
                ListSelectedTraits = null;
            }
            else
            {
                ListSelectedTraits = new List<Trait>
                {
                    Card.Spell
                };
            }

            FightRoll.RunTraits(ListSelectedTraits, Probe);
            return Probe;
        }

        private static float EffectiveRangeFeet(SpellCard Card, StrikeRoll Probe)
        {
            float Range = Card.RangeFeet;
            if (Probe.IsSpellAttack)
            {
                float SpellAttackRange;
                if (Probe.RangeFeet <= 0f)
                {
                    SpellAttackRange = 30f;
                }
                else
                {
                    SpellAttackRange = Probe.RangeFeet;
                }
                if (Range <= 0f || SpellAttackRange < Range)
                {
                    Range = SpellAttackRange;
                }
            }

            return Range;
        }

        private static int RemainingSlots(PlayerCharacter Character, SpellCard Card)
        {
            if (Card.BaseRank >= 0 && Card.BaseRank < Character.Combat.Slots.Length)
            {
                return Character.Combat.Slots[Card.BaseRank];
            }
            else
            {
                return 0;
            }
        }
    }

    public class ActionPanelOverworldEncounterStride : OverworldEncounterPanel
    {
        private bool HasDestination;

        public ActionPanelOverworldEncounterStride(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter, PlayerCharacter Character)
            : base("OverworldEncounterStride", Owner, MapManager, Panels, Encounter, Character)
        {
        }

        public override void OnSelect()
        {
            Encounter.Fight.LastResult = "Choose a destination for Stride.";
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (!IsCurrent())
            {
                RemoveFromPanelList(this);
                Owner.EndKeys();
                return;
            }

            Owner.Session.WatchFight(Character);
            if (PointCursor())
            {
                HasDestination = true;
            }

            if (Owner.KeyPressed(Keys.Escape) || ActiveInputManager.InputCancelPressed())
            {
                RemoveFromPanelList(this);
            }
            else if (HasDestination && (Owner.KeyPressed(Keys.Enter) || ActiveInputManager.InputConfirmPressed()) && Owner.Cursor.CurrentMapInfo == Encounter.Area)
            {
                Encounter.TryStride(Character, CursorGround.From(Owner.Cursor.LocalPosition));
                RemoveFromPanelList(this);
            }

            Owner.EndKeys();
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelOverworldEncounterStride(Owner, MapManager, ListActionMenuChoice, Encounter, Character);
        }

        public override string ToString()
        {
            return "Choose Stride destination";
        }

        public override void Draw(CustomSpriteBatch g)
        {
            TextHelper.DrawText(g, Encounter.Fight.LastResult, new Vector2(40, 48), Color.LightGray);
            TextHelper.DrawText(g, "Point at a destination. Enter confirms; Escape returns.", new Vector2(40, 76), Color.LightGray);
        }
    }
}
