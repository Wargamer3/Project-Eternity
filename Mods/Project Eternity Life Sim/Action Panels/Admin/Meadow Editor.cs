using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The Environment tab's zone panel: the regions with their own grass, ground, snow and sea. A new zone goes around the point the camera looks at.
    // Every change is one undoable MeadowZoneEdit, which world.bin saves.
    internal sealed class MeadowEditor
    {
        public enum Settings { Size, Length, Edge, OwnGrass, Red, Green, Blue, BladeHeight, BareEarth, Layer, LayerShare, Snow, Sea }

        public enum Commands { Previous, Next, PickHere, AddCircle, AddSquare, MoveHere, Delete }

        public static readonly Settings[] ArraySetting =
        {
            Settings.Size, Settings.Length, Settings.Edge, Settings.OwnGrass, Settings.Red, Settings.Green, Settings.Blue, Settings.BladeHeight, Settings.BareEarth, Settings.Layer, Settings.LayerShare,
            Settings.Snow, Settings.Sea
        };
        public static readonly Commands[] ArrayCommand = { Commands.Previous, Commands.Next, Commands.PickHere, Commands.AddCircle, Commands.AddSquare, Commands.MoveHere, Commands.Delete };
        private const float SizeStep = 2f * PracticeMath.UnitsPerMeter;
        private const float EdgeStep = PracticeMath.UnitsPerMeter;
        private const float TintStep = .05f;
        private const float ShareStep = .05f;
        private const float LowestTint = .2f;
        // The most a tint can be in the ground's texture.
        private const float HighestTint = 1.95f;
        private const float HighestBlades = 2f;
        private const float FirstRadius = 20f * PracticeMath.UnitsPerMeter;
        private const float FirstEdge = 6f * PracticeMath.UnitsPerMeter;

        private readonly WorldEditHistory History;
        public bool Open;
        private MeadowZone SelectedZone;

        public MeadowEditor(WorldEditHistory History)
        {
            this.History = History;
        }

        // The panel's buttons. Focus is the ground the camera looks at, in world coordinates. Returns the status line.
        public string Activate(EditorButton Button, Vector2 Focus)
        {
            switch (Button.Control)
            {
                case EditorControls.MeadowPanel:
                    Open = Button.Value == 1;
                    return string.Empty;

                case EditorControls.MeadowCommand:
                    return RunCommand(ArrayCommand[Button.Value], Focus);

                case EditorControls.MeadowSetting:
                    int Direction = -1;
                    if (Button.Value % 2 == 1)
                    {
                        Direction = 1;
                    }

                    return ChangeSetting(ArraySetting[Button.Value / 2], Direction);
            }

            return string.Empty;
        }

        // The zone may have gone with an undo or another world.
        public MeadowZone GetSelectedZone()
        {
            if (SelectedZone != null && !WorldStream.Slot.Meadows.ListZone.Contains(SelectedZone))
            {
                SelectedZone = null;
            }

            return SelectedZone;
        }

        public string GetZoneLabel()
        {
            List<MeadowZone> ListZone = WorldStream.Slot.Meadows.ListZone;
            MeadowZone ShownZone = GetSelectedZone();
            if (ShownZone == null)
            {
                return ListZone.Count + " zones";
            }

            return ShownZone.Name + " (" + (ListZone.IndexOf(ShownZone) + 1) + "/" + ListZone.Count + ")";
        }

        public string GetSettingLabel(Settings Setting)
        {
            MeadowZone ShownZone = GetSelectedZone();
            if (ShownZone == null)
            {
                return Setting.ToString();
            }

            bool IsRound = ShownZone.Shape.ZoneShapeType == ZoneShape.ZoneShapeTypes.Oval;
            switch (Setting)
            {
                case Settings.Size:
                    if (IsRound)
                    {
                        return "Radius " + GetMetersLabel(ShownZone.Shape.Radius);
                    }

                    return "Width " + GetMetersLabel(ShownZone.Shape.Size.X);

                case Settings.Length:
                    if (IsRound)
                    {
                        return "Round";
                    }

                    return "Length " + GetMetersLabel(ShownZone.Shape.Size.Y);

                case Settings.Edge:
                    return "Soft edge " + GetMetersLabel(ShownZone.EdgeWidth);

                case Settings.OwnGrass:
                    if (ShownZone.HasOwnGrass)
                    {
                        return "Its own grass";
                    }

                    return "Grass around it";

                case Settings.Red:
                    return "Red " + GetPercentLabel(ShownZone.Look.Tint.X);

                case Settings.Green:
                    return "Green " + GetPercentLabel(ShownZone.Look.Tint.Y);

                case Settings.Blue:
                    return "Blue " + GetPercentLabel(ShownZone.Look.Tint.Z);

                case Settings.Layer:
                    if (ShownZone.Layer == MeadowZone.NoLayer)
                    {
                        return "No other ground";
                    }

                    return WorldStream.Slot.Grounds.ListLayer[ShownZone.Layer].Name;

                case Settings.LayerShare:
                    return "Ground amount " + GetPercentLabel(ShownZone.LayerShare);

                case Settings.Snow:
                    return "Snow " + GetPercentLabel(ShownZone.SnowThickness);

                case Settings.Sea:
                    if (ShownZone.Sea == null)
                    {
                        return "Sea of the world";
                    }

                    return "Its own sea...";

                case Settings.BladeHeight:
                    return "Grass height " + GetPercentLabel(ShownZone.Look.BladeHeight);

                default:
                    return "Bare earth " + GetPercentLabel(ShownZone.Look.BareShare);
            }
        }

        private static string GetMetersLabel(float Units)
        {
            return (Units / PracticeMath.UnitsPerMeter).ToString("0") + " m";
        }

        private static string GetPercentLabel(float Value)
        {
            return Convert.ToInt32(Value * 100f) + "%";
        }

        private string RunCommand(Commands Command, Vector2 Focus)
        {
            List<MeadowZone> ListZone = WorldStream.Slot.Meadows.ListZone;
            MeadowZone EditedZone = GetSelectedZone();
            switch (Command)
            {
                case Commands.Previous:
                    StepSelection(ListZone.Count - 1);
                    return GetZoneLabel();

                case Commands.Next:
                    StepSelection(1);
                    return GetZoneLabel();

                case Commands.PickHere:
                    SelectedZone = GetTopZone(Focus);
                    if (SelectedZone == null)
                    {
                        return "The common grass grows here.";
                    }

                    return GetZoneLabel();

                case Commands.AddCircle:
                    AddZone(new ZoneShape(ZoneShape.ZoneShapeTypes.Oval, Focus, Vector2.Zero, FirstRadius));
                    return GetZoneLabel();

                case Commands.AddSquare:
                    AddZone(new ZoneShape(ZoneShape.ZoneShapeTypes.Rectangle, Focus - new Vector2(FirstRadius), new Vector2(FirstRadius * 2f), 0f));
                    return GetZoneLabel();
            }

            if (EditedZone == null)
            {
                return "Choose a zone first.";
            }

            if (Command == Commands.Delete)
            {
                Commit(EditedZone, null);
                return "Deleted " + EditedZone.Name + ".";
            }

            ZoneShape Moved = CopyShape(EditedZone.Shape);
            Moved.Position = Focus - Moved.Size / 2f;
            Commit(EditedZone, GetChangedZone(EditedZone, Moved, EditedZone.EdgeWidth, EditedZone.Look));
            return "Moved " + EditedZone.Name + ".";
        }

        private void StepSelection(int Step)
        {
            List<MeadowZone> ListZone = WorldStream.Slot.Meadows.ListZone;
            if (ListZone.Count == 0)
            {
                return;
            }

            int Index = Math.Max(0, ListZone.IndexOf(GetSelectedZone()));
            SelectedZone = ListZone[(Index + Step) % ListZone.Count];
        }

        // The last zone that covers the place is the one seen there.
        private static MeadowZone GetTopZone(Vector2 Place)
        {
            List<MeadowZone> ListZone = WorldStream.Slot.Meadows.ListZone;
            for (int Z = ListZone.Count - 1; Z >= 0; Z--)
            {
                if (ListZone[Z].GetShare(Place) > 0f)
                {
                    return ListZone[Z];
                }
            }

            return null;
        }

        private void AddZone(ZoneShape Shape)
        {
            List<MeadowZone> ListZone = WorldStream.Slot.Meadows.ListZone;
            int Number = ListZone.Count + 1;
            string Name = "Zone " + Number;
            while (HasZoneNamed(Name))
            {
                Number++;
                Name = "Zone " + Number;
            }

            Commit(null, new MeadowZone(Name, Shape, FirstEdge, true, new MeadowLook(new Vector3(1.2f, 1.1f, .9f), .5f, 0f), MeadowZone.NoLayer, 1f, 1f, null));
        }

        private static bool HasZoneNamed(string Name)
        {
            foreach (MeadowZone PlacedZone in WorldStream.Slot.Meadows.ListZone)
            {
                if (PlacedZone.Name == Name)
                {
                    return true;
                }
            }

            return false;
        }

        private string ChangeSetting(Settings Setting, int Direction)
        {
            MeadowZone EditedZone = GetSelectedZone();
            if (EditedZone == null)
            {
                return "Choose a zone first.";
            }

            ZoneShape Shape = CopyShape(EditedZone.Shape);
            Vector2 Center = Shape.Position + Shape.Size / 2f;
            float EdgeWidth = EditedZone.EdgeWidth;
            bool HasOwnGrass = EditedZone.HasOwnGrass;
            MeadowLook Look = EditedZone.Look;
            int Layer = EditedZone.Layer;
            float LayerShare = EditedZone.LayerShare;
            float SnowThickness = EditedZone.SnowThickness;
            SeaColors Sea = EditedZone.Sea;
            switch (Setting)
            {
                case Settings.Size:
                    if (Shape.ZoneShapeType == ZoneShape.ZoneShapeTypes.Oval)
                    {
                        Shape.Radius = Math.Max(SizeStep, Shape.Radius + Direction * SizeStep);
                    }
                    else
                    {
                        Shape.Size.X = Math.Max(SizeStep, Shape.Size.X + Direction * SizeStep);
                    }

                    break;

                case Settings.Length:
                    if (Shape.ZoneShapeType == ZoneShape.ZoneShapeTypes.Rectangle)
                    {
                        Shape.Size.Y = Math.Max(SizeStep, Shape.Size.Y + Direction * SizeStep);
                    }

                    break;

                case Settings.Edge:
                    EdgeWidth = Math.Max(0f, EdgeWidth + Direction * EdgeStep);
                    break;

                case Settings.OwnGrass:
                    HasOwnGrass = !HasOwnGrass;
                    break;

                case Settings.Red:
                    Look.Tint.X = Math.Clamp(Look.Tint.X + Direction * TintStep, LowestTint, HighestTint);
                    break;

                case Settings.Green:
                    Look.Tint.Y = Math.Clamp(Look.Tint.Y + Direction * TintStep, LowestTint, HighestTint);
                    break;

                case Settings.Blue:
                    Look.Tint.Z = Math.Clamp(Look.Tint.Z + Direction * TintStep, LowestTint, HighestTint);
                    break;

                case Settings.BladeHeight:
                    Look.BladeHeight = Math.Clamp(Look.BladeHeight + Direction * ShareStep, 0f, HighestBlades);
                    break;

                case Settings.BareEarth:
                    Look.BareShare = Math.Clamp(Look.BareShare + Direction * ShareStep, 0f, 1f);
                    break;

                case Settings.Layer:
                    // The first choice is no layer.
                    int ChoiceCount = WorldStream.Slot.Grounds.ListLayer.Count + 1;
                    Layer = (Layer + 1 + Direction + ChoiceCount) % ChoiceCount - 1;
                    break;

                case Settings.LayerShare:
                    LayerShare = Math.Clamp(LayerShare + Direction * ShareStep, 0f, 1f);
                    break;

                case Settings.Snow:
                    SnowThickness = Math.Clamp(SnowThickness + Direction * ShareStep, 0f, MeadowZone.MostSnow);
                    break;

                case Settings.Sea:
                    if (Sea != null)
                    {
                        Sea = null;
                    }
                    else if (GetSeaCount() >= Ocean.MostSeaRegions)
                    {
                        return "A world holds " + Ocean.MostSeaRegions + " zones with their own sea.";
                    }
                    else
                    {
                        Sea = new SeaColors(WorldStream.Slot.Sea);
                    }

                    break;
            }

            Shape.Position = Center - Shape.Size / 2f;
            Commit(EditedZone, new MeadowZone(EditedZone.Name, Shape, EdgeWidth, HasOwnGrass, Look, Layer, LayerShare, SnowThickness, Sea));
            return GetSettingLabel(Setting);
        }

        private static MeadowZone GetChangedZone(MeadowZone Source, ZoneShape Shape, float EdgeWidth, MeadowLook Look)
        {
            return new MeadowZone(Source.Name, Shape, EdgeWidth, Source.HasOwnGrass, Look, Source.Layer, Source.LayerShare, Source.SnowThickness, Source.Sea);
        }

        private static int GetSeaCount()
        {
            int SeaCount = 0;
            foreach (MeadowZone PlacedZone in WorldStream.Slot.Meadows.ListZone)
            {
                if (PlacedZone.Sea != null)
                {
                    SeaCount++;
                }
            }

            return SeaCount;
        }

        // Gives the chosen zone other sea colors.
        public void ChangeSea(SeaColors Sea)
        {
            MeadowZone EditedZone = GetSelectedZone();
            Commit(EditedZone, new MeadowZone(EditedZone.Name, EditedZone.Shape, EditedZone.EdgeWidth, EditedZone.HasOwnGrass, EditedZone.Look, EditedZone.Layer, EditedZone.LayerShare, EditedZone.SnowThickness, Sea));
        }

        private static ZoneShape CopyShape(ZoneShape Shape)
        {
            return new ZoneShape(Shape.ZoneShapeType, Shape.Position, Shape.Size, Shape.Radius);
        }

        private void Commit(MeadowZone Before, MeadowZone After)
        {
            MeadowZoneEdit Edit = new MeadowZoneEdit(Before, After);
            if (Edit.Switch())
            {
                History.Add(Edit);
                SelectedZone = After;
            }
        }
    }
}
