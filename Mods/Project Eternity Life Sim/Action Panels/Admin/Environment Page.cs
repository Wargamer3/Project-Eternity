using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The world editor's Environment tab: weather zones, and baking the light around the camera. The editor's camera becomes the
    // player's while the tab is open, so the weather and the bake follow what the editor looks at.
    internal sealed class EnvironmentPage
    {
        // Which buildings the Quality, Ultra and Max bakes trace.
        public enum BakeScopes { AroundCamera, NeedingRebake, SceneBuilding }

        // How many frames the bake estimates are kept before they are measured again.
        const int EstimateFrames = 30;

        internal readonly WeatherEditor Weather;
        // The sea panel, opened beside the Sky button.
        internal readonly SeaColorEditor Sea;
        // The zone panel, opened beside the sea's button, and the one for the pictures and the colors of the grounds, under it.
        internal readonly MeadowEditor Meadows;
        public readonly GroundLooksEditor Grounds;
        public BakeScopes Scope;
        // The building shown in Scene, for the Scene building scope, or null.
        public Structure SceneBuilding;
        readonly List<Structure> ListScope;
        readonly List<Structure> ListStale;
        readonly List<Structure> ListShownStructures;
        readonly float[] ArrayEstimateSeconds;
        int EstimateAge;
        int LampsToRebake;
        // The hour the tab holds the clock at, so the room can be judged at night.
        public readonly DayPreview Preview;
        readonly WorldWeather WorldZones;
        // The Bake Lighting row is chosen instead of a zone.
        internal bool Lighting;
        // The bake chosen this frame, started after the next draw has gathered the structures around the camera, or -1.
        int PendingBake;
        Camera3D PreviousCamera;
        // The selected zone's place in the list before an undo or redo, so the same place stays selected after it.
        int ZoneIndexBeforeStep;
        int ZoneCountBeforeStep;

        internal EnvironmentPage(WorldWeather WorldZones, WorldEditHistory History, EditorTextPrompt TextPrompt)
        {
            this.WorldZones = WorldZones;
            Weather = new WeatherEditor(WorldZones, History);
            Meadows = new MeadowEditor(History);
            Sea = new SeaColorEditor(History, Meadows);
            Grounds = new GroundLooksEditor(History, TextPrompt);
            Preview = new DayPreview();
            PendingBake = -1;
            ListScope = new List<Structure>();
            ListStale = new List<Structure>();
            ListShownStructures = new List<Structure>();
            ArrayEstimateSeconds = new float[3];
            EstimateAge = EstimateFrames;
        }

        internal void Open(PlayerOverseer Owner, Camera3D EditorCamera)
        {
            PreviousCamera = Owner.Camera;
            Owner.Camera = EditorCamera;
        }

        internal void Leave(PlayerOverseer Owner, Camera3D EditorCamera)
        {
            Preview.Release();
            if (Owner.Camera == EditorCamera)
            {
                Owner.Camera = PreviousCamera;
            }
        }

        internal void Cancel()
        {
            Weather.Cancel();
            Lighting = false;
        }

        internal void AddRows(List<string> ListRows, string Search)
        {
            Weather.Rows(ListRows, Search);
        }

        internal void Choose(int Row)
        {
            Lighting = false;
            Weather.Select(Weather.ListRows[Row]);
        }

        // Returns true when the zones changed, so the rows are listed again.
        internal bool Activate(EditorButton Button)
        {
            switch (Button.Control)
            {
                case EditorControls.Lighting:
                    Weather.Select(null);
                    Lighting = true;
                    return false;

                case EditorControls.Bake:
                    LifeSimRenderResources Resources = LifeSimRenderResources.Get(GameScreen.GraphicsDevice);
                    if (!Resources.HouseLight.IsTracing() && !Resources.GroundMaps.IsTracing())
                    {
                        PictureOptions.Lamps = true;
                        PictureOptions.BakedLight = true;
                        PendingBake = Button.Value;
                    }
                    return false;

                case EditorControls.Weather:
                    Weather.Command(Button.Value);
                    return true;

                case EditorControls.SkyLook:
                    ChangeSkyLook();
                    return false;
            }

            return false;
        }

        // Turns the world's sky to the next look; the save writes it in world.bin.
        void ChangeSkyLook()
        {
            switch (WorldStream.Slot.SkyLook)
            {
                case SkyLooks.Temperate:
                    WorldStream.Slot.SkyLook = SkyLooks.Tropical;
                    break;

                case SkyLooks.Tropical:
                    WorldStream.Slot.SkyLook = SkyLooks.Northern;
                    break;

                default:
                    WorldStream.Slot.SkyLook = SkyLooks.Temperate;
                    break;
            }

            WorldStream.Slot.LooksNeedSave = true;
        }

        // Returns true when a zone was placed or picked, so the rows are listed again.
        internal bool Press(bool HasHit)
        {
            if (HasHit && !Lighting)
            {
                Weather.Press();
                return true;
            }

            return false;
        }

        internal void RememberSelection()
        {
            ZoneIndexBeforeStep = WorldZones.ListZones.IndexOf(Weather.Selected);
            ZoneCountBeforeStep = WorldZones.ListZones.Count;
        }

        // Keeps the zone at the same place selected when the undo or redo did not add or remove one, and shows what it did.
        internal void RestoreSelection(string StepMessage)
        {
            Weather.Cancel();
            if (ZoneIndexBeforeStep >= 0 && ZoneCountBeforeStep == WorldZones.ListZones.Count)
            {
                Weather.Select(WorldZones.ListZones[ZoneIndexBeforeStep]);
            }
            Weather.Reconcile();
            Weather.Hint = StepMessage;
        }

        internal int GetSelectedIndex()
        {
            if (Lighting)
            {
                return -1;
            }

            return Weather.ListRows.IndexOf(Weather.Selected);
        }

        internal string GetDetails()
        {
            if (Lighting)
            {
                return "Bake Lighting";
            }
            if (Weather.Selected != null)
            {
                return Weather.Selected.Name;
            }

            return "Global weather";
        }

        internal string GetLocation(NavMapGameManager MapManager, Vector3 Focus)
        {
            if (!Lighting)
            {
                return "At focus: " + WorldWeather.Describe(Forecast.At(MapManager, Focus.X, Focus.Z));
            }

            LifeSimRenderResources Resources = LifeSimRenderResources.Get(GameScreen.GraphicsDevice);
            if (Resources.GroundMaps.IsTracing())
            {
                return Resources.GroundMaps.TraceStatus();
            }

            return Resources.HouseLight.LightingAtCamera();
        }

        internal string GetHint()
        {
            if (!Lighting)
            {
                return Weather.Hint;
            }

            LifeSimRenderResources Resources = LifeSimRenderResources.Get(GameScreen.GraphicsDevice);
            string Hint = Resources.HouseLight.LightingAtCamera();
            if (LampsToRebake > 0)
            {
                Hint += "   Lamps needing a rebake: " + LampsToRebake + " in " + ListStale.Count + " buildings (orange)";
            }
            if (Resources.GroundMaps.IsTracing())
            {
                Hint += "   " + Resources.GroundMaps.TraceStatus();
            }
            int DirtyChunks = Resources.GroundMaps.StaleCount();
            if (DirtyChunks > 0)
            {
                Hint += "   Ground chunks needing a Max rebake: " + DirtyChunks;
            }
            return Hint;
        }

        internal string GetBakeLabel()
        {
            LifeSimRenderResources Lights = LifeSimRenderResources.Get(GameScreen.GraphicsDevice);
            if (Lights.GroundMaps.IsTracing() || Lights.HouseLight.IsTracing())
            {
                return "Bake Lighting (in progress)";
            }

            int Stale = Lights.GroundMaps.StaleCount() + Lights.HouseLight.StaleQualityCount();
            if (Stale > 0)
            {
                return "Bake Lighting (" + Stale + " need rebake)";
            }

            return "Bake Lighting";
        }

        // Called after the chunks are drawn: the draw has now selected this camera's structures with baked lighting enabled.
        internal void StartPendingBake(GraphicsDevice Device)
        {
            if (PendingBake < 0)
            {
                return;
            }

            LifeSimRenderResources Resources = LifeSimRenderResources.Get(Device);
            if (PendingBake == 0)
            {
                Resources.HouseLight.RequestFast();
                Resources.GroundMaps.RequestFast();
            }
            else
            {
                LightTraceSettings Settings = LightTraceSettings.Quality;
                if (PendingBake == 2)
                {
                    Settings = LightTraceSettings.Ultra;
                }
                else if (PendingBake == 3)
                {
                    Settings = LightTraceSettings.Max;
                    Resources.GroundMaps.Request();
                }
                if (Scope == BakeScopes.AroundCamera)
                {
                    Resources.HouseLight.RequestQuality(Settings);
                }
                else
                {
                    GatherScope(Resources.HouseLight, ListScope);
                    Resources.HouseLight.RequestQuality(Settings, ListScope);
                }
            }
            PendingBake = -1;
            EstimateAge = EstimateFrames;
        }

        public void ChangeScope(int Step)
        {
            int Count = 3;
            int Next = ((Convert.ToInt32(Scope) + Step) % Count + Count) % Count;
            Scope = BakeScopes.AroundCamera;
            if (Next == 1)
            {
                Scope = BakeScopes.NeedingRebake;
            }
            else if (Next == 2)
            {
                Scope = BakeScopes.SceneBuilding;
            }
            EstimateAge = EstimateFrames;
        }

        public string GetScopeLabel()
        {
            switch (Scope)
            {
                case BakeScopes.NeedingRebake:
                    return "Buildings needing a rebake (" + ListStale.Count + ")";

                case BakeScopes.SceneBuilding:
                    if (SceneBuilding == null || !SceneBuilding.Alive)
                    {
                        return "Scene building (none shown)";
                    }
                    return SceneBuilding.DisplayName;

                default:
                    return "Around the camera";
            }
        }

        void GatherScope(HouseLightAtlas Atlas, List<Structure> ListTarget)
        {
            ListTarget.Clear();
            if (Scope == BakeScopes.AroundCamera)
            {
                Atlas.GatherCameraStructures(ListTarget);
            }
            else if (Scope == BakeScopes.NeedingRebake)
            {
                ListTarget.AddRange(ListStale);
            }
            else if (SceneBuilding != null && SceneBuilding.Alive)
            {
                ListTarget.Add(SceneBuilding);
            }
        }

        // Measures again, every few frames, the buildings needing a rebake, their lamps, and what each bake level would cost.
        public void RefreshBakeEstimates()
        {
            if (!Lighting)
            {
                return;
            }
            EstimateAge++;
            if (EstimateAge < EstimateFrames)
            {
                return;
            }
            EstimateAge = 0;
            HouseLightAtlas Atlas = LifeSimRenderResources.Get(GameScreen.GraphicsDevice).HouseLight;
            Atlas.GatherStaleBakes(ListStale);
            LampsToRebake = 0;
            foreach (Structure House in ListStale)
            {
                foreach (FurnitureItem Lamp in House.Furniture)
                {
                    if (Atlas.GetLampBakeState(Lamp) == HouseLightAtlas.LampBakeStates.NeedsRebake)
                    {
                        LampsToRebake++;
                    }
                }
            }
            GatherScope(Atlas, ListScope);
            ArrayEstimateSeconds[0] = Atlas.EstimateBakeSeconds(ListScope, LightTraceSettings.Quality);
            ArrayEstimateSeconds[1] = Atlas.EstimateBakeSeconds(ListScope, LightTraceSettings.Ultra);
            ArrayEstimateSeconds[2] = Atlas.EstimateBakeSeconds(ListScope, LightTraceSettings.Max);
        }

        // The label of the Quality (1), Ultra (2) or Max (3) bake button with its estimated time for the scope.
        public string GetBakeButtonLabel(int Level, string Name)
        {
            float Seconds = ArrayEstimateSeconds[Level - 1];
            if (ListScope.Count == 0)
            {
                return Name + " (nothing to bake)";
            }
            string Time = Math.Max(1, Convert.ToInt32(MathF.Ceiling(Seconds))) + " s";
            if (Seconds >= 90f)
            {
                Time = MathF.Ceiling(Seconds / 60f) + " min";
            }
            return Name + " (~" + Time + ", " + ListScope.Count + " buildings)";
        }

        // Each lamp of the buildings around the focus, by bake state: green baked, orange needing a rebake, white lit in real time.
        public void DrawLamps(CustomSpriteBatch Batch, EditorRing Ring, Vector3 Focus)
        {
            if (!Lighting)
            {
                return;
            }
            HouseLightAtlas Atlas = LifeSimRenderResources.Get(GameScreen.GraphicsDevice).HouseLight;
            float Reach = 64f * PracticeMath.UnitsPerMeter;
            WorldStream.Structures.Overlapping(Focus.X - Reach, Focus.Z - Reach, Focus.X + Reach, Focus.Z + Reach, ListShownStructures);
            foreach (Structure House in ListShownStructures)
            {
                if (!House.Alive || !House.PiecesLoaded)
                {
                    continue;
                }
                Vector3 Shift = new Vector3(Convert.ToSingle(House.OriginX), 0f, Convert.ToSingle(House.OriginY));
                foreach (FurnitureItem Lamp in House.Furniture)
                {
                    Vector4 Light;
                    if (!LampGlow.HasLampLight(Lamp, Shift, out Light))
                    {
                        continue;
                    }
                    Vector3 Bulb = new Vector3(Light.X, Light.Y, Light.Z);
                    HouseLightAtlas.LampBakeStates State = Atlas.GetLampBakeState(Lamp);
                    if (State == HouseLightAtlas.LampBakeStates.NeedsRebake)
                    {
                        Ring.Draw(Batch, Bulb, 10f, Color.Orange);
                        Ring.DrawLabel(Batch, Bulb + new Vector3(0f, 14f, 0f), "Rebake", Color.Orange);
                    }
                    else if (State == HouseLightAtlas.LampBakeStates.Baked)
                    {
                        Ring.Draw(Batch, Bulb, 8f, Color.LimeGreen);
                    }
                    else
                    {
                        Ring.Draw(Batch, Bulb, 8f, Color.White);
                    }
                }
            }
        }

        internal void Draw(CustomSpriteBatch Batch, Viewport Pane, Matrix View, Matrix Projection)
        {
            if (!Lighting)
            {
                Weather.Draw(Batch, Pane, View, Projection);
            }
        }
    }
}
