namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class RandomWeatherMutator : SorcererStreetMutator
    {
        public RandomWeatherMutator()
            : base("Random Weather", "The weather changes every 8 rounds and replaces the one of the map. Maps without a sky keep theirs.")
        {
        }

        public override void AddToMap(SorcererStreetMap Map)
        {
            Map.Weather.WeatherChoice = MatchWeather.WeatherChoices.Random;
        }
    }
}
