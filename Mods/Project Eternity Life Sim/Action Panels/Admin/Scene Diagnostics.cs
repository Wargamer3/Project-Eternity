using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The diagnostic overlay the Scene tools show over the view, one at a time, for the buildings and chunks within reach of the focus.
    // It is drawn again when the focus moves a few metres, the shown floor changes or an edit lands; light probes also every second,
    // as bakes arrive. Interior surveys are kept per building until its content changes.
    sealed class SceneDiagnostics
    {
        public enum Overlays { None, Collision, WalkMesh, Headroom, FloorHeight, LightProbes, ActiveLod }

        const float RebuildDistance = 4f * PracticeMath.UnitsPerMeter;
        const int ProbeRebuildFrames = 60;

        public Overlays Overlay;
        public readonly List<string> ListLegend;
        // The overlays in the order the stepper goes through them.
        readonly List<Overlays> ListOrder;
        readonly OverlaySketch Sketch;
        readonly OverlayArea Area;
        readonly HeadroomOverlay Headroom;
        readonly Dictionary<Structure, InteriorSurvey> DicSurveyByHouse;
        readonly Dictionary<Structure, long> DicSignatureByHouse;
        bool Built;
        Vector3 BuiltFocus;
        int BuiltRevision;
        int BuiltFloor;
        bool BuiltOnlyFloor;
        int FramesSinceBuild;

        public SceneDiagnostics()
        {
            ListLegend = new List<string>();
            ListOrder = new List<Overlays>();
            ListOrder.Add(Overlays.None);
            ListOrder.Add(Overlays.Collision);
            ListOrder.Add(Overlays.WalkMesh);
            ListOrder.Add(Overlays.Headroom);
            ListOrder.Add(Overlays.FloorHeight);
            ListOrder.Add(Overlays.LightProbes);
            ListOrder.Add(Overlays.ActiveLod);
            Sketch = new OverlaySketch();
            Area = new OverlayArea();
            Headroom = new HeadroomOverlay();
            DicSurveyByHouse = new Dictionary<Structure, InteriorSurvey>();
            DicSignatureByHouse = new Dictionary<Structure, long>();
        }

        public static string GetOverlayName(Overlays Overlay)
        {
            switch (Overlay)
            {
                case Overlays.Collision:
                    return "Collision";

                case Overlays.WalkMesh:
                    return "Walk mesh";

                case Overlays.Headroom:
                    return "Headroom";

                case Overlays.FloorHeight:
                    return "Floor height";

                case Overlays.LightProbes:
                    return "Light probes";

                case Overlays.ActiveLod:
                    return "Active LOD";

                default:
                    return "No overlay";
            }
        }

        public string GetLabel()
        {
            return "Overlay: " + GetOverlayName(Overlay);
        }

        // Steps to the next or previous overlay. Returns the message for the editor.
        public string Shift(int Step)
        {
            int Count = ListOrder.Count;
            Overlay = ListOrder[((ListOrder.IndexOf(Overlay) + Step) % Count + Count) % Count];
            Built = false;
            Sketch.Clear();
            ListLegend.Clear();
            if (Overlay == Overlays.None)
            {
                DicSurveyByHouse.Clear();
                DicSignatureByHouse.Clear();
                return "Overlay off.";
            }
            return GetOverlayName(Overlay) + " overlay within 32 m of the view's focus. It draws through walls.";
        }

        // The interior survey of the building, walked again when its content changed since the last one.
        public InteriorSurvey GetSurvey(Structure House)
        {
            long Signature = StructureSignature.Of(House);
            InteriorSurvey Survey;
            long SurveyedSignature;
            if (DicSurveyByHouse.TryGetValue(House, out Survey) && DicSignatureByHouse.TryGetValue(House, out SurveyedSignature) && SurveyedSignature == Signature)
            {
                return Survey;
            }
            Survey = new InteriorSurvey(House, House.Lot);
            DicSurveyByHouse[House] = Survey;
            DicSignatureByHouse[House] = Signature;
            return Survey;
        }

        public void Refresh(Vector3 Focus, int Revision, int Floor, bool OnlyFloor, IList<MapInfo> Chunks, RenderCostFrame Costs, HouseLightAtlas Atlas)
        {
            Costs.PieceLods.Drawn.Enabled = Overlay == Overlays.ActiveLod;
            if (Overlay == Overlays.None)
            {
                return;
            }
            FramesSinceBuild++;
            bool Moved = Vector3.Distance(Focus, BuiltFocus) > RebuildDistance;
            bool Changed = Revision != BuiltRevision || Floor != BuiltFloor || OnlyFloor != BuiltOnlyFloor;
            bool ProbesDue = Overlay == Overlays.LightProbes && FramesSinceBuild >= ProbeRebuildFrames;
            if (!Built || Moved || Changed || ProbesDue || Overlay == Overlays.ActiveLod)
            {
                Build(Focus, Revision, Floor, OnlyFloor, Costs, Atlas);
            }
            if (Overlay == Overlays.Headroom && Headroom.IsChecking())
            {
                Headroom.Advance(Chunks, Sketch);
                ListLegend.Clear();
                Headroom.AddLegend(ListLegend);
            }
        }

        void Build(Vector3 Focus, int Revision, int Floor, bool OnlyFloor, RenderCostFrame Costs, HouseLightAtlas Atlas)
        {
            Built = true;
            BuiltFocus = Focus;
            BuiltRevision = Revision;
            BuiltFloor = Floor;
            BuiltOnlyFloor = OnlyFloor;
            FramesSinceBuild = 0;
            Area.Gather(Focus, Floor, OnlyFloor);
            Sketch.Clear();
            ListLegend.Clear();
            switch (Overlay)
            {
                case Overlays.Collision:
                    CollisionOverlay.Build(Area, Sketch, ListLegend);
                    break;

                case Overlays.WalkMesh:
                    WalkOverlay.Build(Area, Sketch, ListLegend, this);
                    break;

                case Overlays.Headroom:
                    Headroom.Build(Area, this);
                    Headroom.AddLegend(ListLegend);
                    break;

                case Overlays.FloorHeight:
                    FloorHeightOverlay.Build(Area, Sketch, ListLegend);
                    break;

                case Overlays.LightProbes:
                    LightProbeOverlay.Build(Area, Sketch, ListLegend, Atlas);
                    break;

                case Overlays.ActiveLod:
                    ActiveLodOverlay.AddLegend(ListLegend, Costs);
                    break;
            }
        }

        public void Draw(CustomSpriteBatch Batch, EditorRing Ring, RenderCostFrame Costs)
        {
            if (Overlay == Overlays.None)
            {
                return;
            }
            if (Overlay == Overlays.ActiveLod)
            {
                ActiveLodOverlay.Draw(Batch, Ring, Area, Costs);
                return;
            }
            Sketch.Draw(Batch, Ring);
        }
    }
}
