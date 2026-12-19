using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Chooses how the houses near the camera and the shown dungeon floor bake their light: the fast bake that runs on its own,
    // the traced ones with soft shadows and bounced light, or Max, which adds path-traced lightmaps to the models of the houses and the dungeon,
    // and ground maps to the loaded chunks.
    public class ActionPanelBakeLighting : ActionPanelLifeSimPlayer
    {
        public ActionPanelBakeLighting(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice)
            : base("BakeLighting", Owner, MapManager, ListActionMenuChoice, true)
        {
        }

        public override void OnSelect()
        {
            AddChoiceToCurrentPanel(new ActionPanelBakeLightingChoice(Owner, MapManager, ListActionMenuChoice, null));
            AddChoiceToCurrentPanel(new ActionPanelBakeLightingChoice(Owner, MapManager, ListActionMenuChoice, LightTraceSettings.Quality));
            AddChoiceToCurrentPanel(new ActionPanelBakeLightingChoice(Owner, MapManager, ListActionMenuChoice, LightTraceSettings.Ultra));
            AddChoiceToCurrentPanel(new ActionPanelBakeLightingChoice(Owner, MapManager, ListActionMenuChoice, LightTraceSettings.Max));
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (NavigateThroughNextChoices(MapManager.sndSelection))
            {
            }
            else if (ConfirmNextChoices(MapManager.sndConfirm))
            {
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
            return new ActionPanelBakeLighting(Owner, MapManager, ListActionMenuChoice);
        }

        public override string ToString()
        {
            LifeSimRenderResources Resources = LifeSimRenderResources.Get(GameScreen.GraphicsDevice);
            if (Resources.HouseLight.IsTracing() || Resources.DungeonLight.IsTracing() || Resources.GroundMaps.IsTracing())
            {
                return "Bake Lighting (tracing)";
            }

            int Stale = Resources.HouseLight.StaleQualityCount() + Resources.GroundMaps.StaleCount();
            if (Stale > 0)
            {
                return "Bake Lighting (" + Stale + " to trace again)";
            }

            return "Bake Lighting";
        }

        public override void Draw(CustomSpriteBatch g)
        {
            DrawNextChoice(g);
        }
    }

    public class ActionPanelBakeLightingChoice : ActionPanelLifeSimPlayer
    {
        // Null for the fast bake.
        readonly LightTraceSettings Settings;

        public ActionPanelBakeLightingChoice(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice, LightTraceSettings Settings)
            : base("BakeLightingChoice", Owner, MapManager, ListActionMenuChoice, true)
        {
            this.Settings = Settings;
        }

        public override void OnSelect()
        {
            LifeSimRenderResources Resources = LifeSimRenderResources.Get(GameScreen.GraphicsDevice);
            if (Settings != null)
            {
                Resources.HouseLight.RequestQuality(Settings);
                Resources.DungeonLight.RequestQuality(Settings);
                if (Settings == LightTraceSettings.Max)
                {
                    Resources.GroundMaps.Request();
                }
            }
            else
            {
                Resources.HouseLight.RequestFast();
                Resources.DungeonLight.RequestFast();
                Resources.GroundMaps.RequestFast();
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
            return new ActionPanelBakeLightingChoice(Owner, MapManager, ListActionMenuChoice, Settings);
        }

        public override string ToString()
        {
            if (Settings == LightTraceSettings.Max)
            {
                return "Max: Ultra, plus path-traced lightmaps on house and dungeon models and the ground";
            }

            if (Settings == LightTraceSettings.Ultra)
            {
                return "Ultra: traced finer, more rays and bounces";
            }

            if (Settings == LightTraceSettings.Quality)
            {
                return "Quality: traced, soft shadows and bounced light";
            }

            return "Fast: direct light, rebakes on its own";
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }
    }
}
