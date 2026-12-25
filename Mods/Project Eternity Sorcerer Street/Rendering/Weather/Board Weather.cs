using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// The weather of a board, from the values of its current time period. It only changes what is shown.
    /// </summary>
    public class BoardWeather
    {
        private const float ShortestFadeInSeconds = 5f;
        // The sky keeps its full light until this much of it is covered.
        private const float LightCloudCover = 0.4f;
        private const float CloudShade = 0.3f;
        private const float StormShade = 0.25f;

        private static readonly Vector3 FlashLight = new Vector3(1.15f, 1.2f, 1.3f);

        private readonly SorcererStreetMap Map;
        private readonly BoardWeatherShader Shader;
        private readonly BoardPrecipitation Precipitation;
        private readonly BoardCloudLayers CloudLayers;
        private readonly BoardWeatherSounds Sounds;
        private readonly BoardLightning Lightning;

        private BoardWeatherSquares Squares;
        private TimePeriod ShownTimePeriod;
        private BoardWeatherValues ShownValues;
        private BoardWeatherValues FadingValues;
        private float FadeLengthInSeconds;
        private float RemainingFadeInSeconds;

        public BoardWeather(SorcererStreetMap Map)
        {
            this.Map = Map;
            Shader = new BoardWeatherShader();
            Precipitation = new BoardPrecipitation();
            CloudLayers = new BoardCloudLayers();
            Sounds = new BoardWeatherSounds();
            Lightning = new BoardLightning(Sounds);
        }

        public void PreloadSounds(List<TimePeriod> ListPossibleWeather)
        {
            foreach (TimePeriod PossibleWeather in ListPossibleWeather)
            {
                if (PossibleWeather.Rain > 0)
                {
                    Sounds.LoadRain();
                }
                if (PossibleWeather.LightningRate > 0)
                {
                    Sounds.LoadThunder();
                }
            }
        }

        public void Update(GameTime gameTime, TimePeriod ActiveTimePeriod)
        {
            float ElapsedSeconds = Convert.ToSingle(gameTime.ElapsedGameTime.TotalSeconds);
            UpdateShownValues(ElapsedSeconds, ActiveTimePeriod);
            Precipitation.Update(ElapsedSeconds, ShownValues);
            CloudLayers.Update(ElapsedSeconds, ShownValues);
            Lightning.Update(ElapsedSeconds, ShownValues.StrikesPerMinute);
            Sounds.UpdateRain(ShownValues.Rain);
        }

        private void UpdateShownValues(float ElapsedSeconds, TimePeriod ActiveTimePeriod)
        {
            if (ActiveTimePeriod != ShownTimePeriod)
            {
                // The first period is already there when the board appears.
                if (ShownTimePeriod != null)
                {
                    FadingValues = ShownValues;
                    FadeLengthInSeconds = Math.Max(ShownTimePeriod.CrossfadeLength, ShortestFadeInSeconds);
                    RemainingFadeInSeconds = FadeLengthInSeconds;
                }
                ShownTimePeriod = ActiveTimePeriod;
            }

            ShownValues = new BoardWeatherValues(ActiveTimePeriod);
            if (RemainingFadeInSeconds > 0)
            {
                RemainingFadeInSeconds = Math.Max(0, RemainingFadeInSeconds - ElapsedSeconds);
                ShownValues = BoardWeatherValues.Lerp(ShownValues, FadingValues, RemainingFadeInSeconds / FadeLengthInSeconds);
            }
        }

        /// <summary>
        /// What is left of the light of the hour under the clouds, or the light of a strike.
        /// </summary>
        public Vector3 GetLight(Vector3 DaylightTint)
        {
            float ShadingCover = MathHelper.Clamp((ShownValues.CloudCover - LightCloudCover) / (1f - LightCloudCover), 0f, 1f);
            Vector3 CloudyLight = DaylightTint * (1f - ShadingCover * CloudShade - ShownValues.CloudDarkness * StormShade);

            return Vector3.Lerp(CloudyLight, FlashLight, Lightning.Brightness);
        }

        /// <summary>
        /// The part of the weather that is over the scenery but behind the squares and the pieces.
        /// </summary>
        public void DrawBehindSquares(GraphicsDevice g, Camera3D BoardCamera, Vector3 Light)
        {
            if (ShownValues.Fog <= 0)
            {
                return;
            }

            FindSquares();
            Shader.Begin(g, Map.Content, BoardCamera, Map.TileSize.X, Light, Squares.HighestHeight, true);
            CloudLayers.DrawFog(g, Shader, ShownValues, Squares);
            Shader.End(g);
        }

        public void Draw(CustomSpriteBatch g, Camera3D BoardCamera, Vector3 Light)
        {
            if (!ShownValues.IsVisible())
            {
                return;
            }

            FindSquares();
            bool IsBoardIn3D = Map.LayerManager.IsBoardShownIn3D();
            g.End();
            Shader.Begin(g.GraphicsDevice, Map.Content, BoardCamera, Map.TileSize.X, Light, Squares.HighestHeight, IsBoardIn3D);
            CloudLayers.DrawVeil(g.GraphicsDevice, Shader, ShownValues, Squares);
            Precipitation.Draw(g.GraphicsDevice, Shader, ShownValues, Squares, IsBoardIn3D);
            Shader.End(g.GraphicsDevice);
            g.Begin();
        }

        private void FindSquares()
        {
            if (Squares == null)
            {
                Squares = new BoardWeatherSquares(Map);
            }
        }

        public void StopSounds()
        {
            Sounds.StopRain();
        }

        public void Unload()
        {
            Precipitation.Unload();
            CloudLayers.Unload();
            Sounds.Unload();
        }
    }
}
