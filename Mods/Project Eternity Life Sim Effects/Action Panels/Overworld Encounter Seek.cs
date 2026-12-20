using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Chooses the point Seek scans, shown on the ground: a cone from the seeker toward it, or a burst on it that the seeker sees.
    /// Each area is a line of the Seek choice.
    /// </summary>
    public sealed class ActionPanelOverworldEncounterSeek : OverworldEncounterPanel
    {
        // A cone covers a quarter of the circle around its origin (SpellDamageArea).
        private const float ConeHalfAngle = MathHelper.PiOver4;
        private const int ConeArcSegments = 8;

        private readonly CharacterCapability Capability;
        private readonly EncounterSeek.Areas Area;
        private readonly int AreaFeet;
        private readonly int ActionCost;
        private readonly List<Vector3> ListOutlinePoint;
        private bool HasPoint;

        public ActionPanelOverworldEncounterSeek(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder Panels, OverworldEncounter Encounter, PlayerCharacter Character,
            CharacterCapability Capability, EncounterSeek.Areas Area, int AreaFeet, int ActionCost)
            : base("OverworldEncounterSeek", Owner, MapManager, Panels, Encounter, Character)
        {
            this.Capability = Capability;
            this.Area = Area;
            this.AreaFeet = AreaFeet;
            this.ActionCost = ActionCost;
            ListOutlinePoint = new List<Vector3>();
        }

        public override void OnSelect()
        {
            HasPoint = false;
            Encounter.Fight.LastResult = "Choose where the " + ToString() + " of " + Capability.Name + " goes.";
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (!IsCurrent() || Owner.CancelPressed())
            {
                RemoveFromPanelList(this);
                Owner.EndKeys();
                return;
            }

            Owner.Session.WatchFight(Character);
            if (PointCursor())
            {
                HasPoint = true;
            }

            if (HasPoint)
            {
                ShowScannedArea(GetCursorGroundForCharacter());
            }

            if (HasPoint && (Owner.KeyPressed(Keys.Enter) || ActiveInputManager.InputConfirmPressed()))
            {
                Vector3 Point = GetCursorGroundForCharacter();
                if (EncounterSeek.CanScan(Character, Area, Point))
                {
                    RemoveFromPanelList(this);
                    EncounterSeek.Use(Encounter, Character, Capability, ActionCost, EncounterSeek.CreateScannedArea(Character, Area, AreaFeet, Point), RandomHelper.Next(20) + 1);
                    if (ListActionMenuChoice.HasMainPanel)
                    {
                        ListActionMenuChoice.Last().OnSelect();
                    }
                }
                else
                {
                    Encounter.Fight.LastResult = "Choose a point you can see.";
                }
            }

            Owner.EndKeys();
        }

        // Lays the outline of the area on the ground: a ring for a burst, the two edges and the arc of a cone.
        private void ShowScannedArea(Vector3 Point)
        {
            Color AreaColor = new Color(250, 220, 90, 200);
            Vector3 Shift = ChunkOrigin.Shift(CombatFrame.FrameOf(Character));
            float Length = PracticeMath.ToUnits(AreaFeet);
            if (Area == EncounterSeek.Areas.Burst)
            {
                MapManager.AddGroundRing(ChunkOrigin.ModelWorld(Point, Shift), Length, 2f, AreaColor);
                return;
            }

            Vector3 Direction = Point - Character.Position;
            Direction.Z = 0f;
            if (Direction.LengthSquared() < .0001f)
            {
                return;
            }

            Direction.Normalize();
            ListOutlinePoint.Clear();
            ListOutlinePoint.Add(ChunkOrigin.ModelWorld(Character.Position, Shift));
            for (int S = 0; S <= ConeArcSegments; S++)
            {
                float Angle = -ConeHalfAngle + 2f * ConeHalfAngle * S / ConeArcSegments;
                float Cosine = MathF.Cos(Angle);
                float Sine = MathF.Sin(Angle);
                Vector3 Edge = new Vector3(Direction.X * Cosine - Direction.Y * Sine, Direction.X * Sine + Direction.Y * Cosine, 0f) * Length;
                ListOutlinePoint.Add(ChunkOrigin.ModelWorld(Character.Position + Edge, Shift));
            }

            ListOutlinePoint.Add(ListOutlinePoint[0]);
            MapManager.AddGroundPath(ListOutlinePoint, 2f, AreaColor);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            TextHelper.DrawText(g, Encounter.Fight.LastResult, new Vector2(40, 48), Color.LightGray);
            TextHelper.DrawText(g, "Point at the area. Enter confirms; Escape returns.", new Vector2(40, 76), Color.LightGray);
        }

        public override string ToString()
        {
            if (Area == EncounterSeek.Areas.Cone)
            {
                return AreaFeet + "-foot cone";
            }

            return AreaFeet + "-foot burst";
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelOverworldEncounterSeek(Owner, MapManager, ListActionMenuChoice, Encounter, Character, Capability, Area, AreaFeet, ActionCost);
        }
    }
}
