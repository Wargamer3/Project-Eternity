namespace ProjectEternity.GameScreens.BattleMapScreen
{
    /// <summary>
    /// A model of the map that scripts turn by name, such as a gear that turns with a platform.
    /// The prop that draws the model adds it to its map, so a script reaches it without knowing the prop.
    /// </summary>
    public class BattleMapRotatingModel
    {
        public string Name;
        public float Yaw;//Radians around the up axis, added to the rotation of the prop that draws the model.

        public BattleMapRotatingModel(string Name)
        {
            this.Name = Name;
            Yaw = 0;
        }
    }
}
