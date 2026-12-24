namespace ProjectEternity.Editors.BrightSkyControls
{
    /// <summary>
    /// The eight elements of Dark Cloud 2 in the order its weapons, hits and monsters hold their values.
    /// </summary>
    public static class DarkCloud2Elements
    {
        private static readonly string[] ArrayElementName = { "Flame", "Chill", "Lightning", "Cyclone", "Smash", "Exorcism", "Beast", "Scale" };

        /// <summary>
        /// A field for each element of an array.
        /// </summary>
        public static void AddFields(FieldGroup gbElements, string ArrayPropertyName)
        {
            AddFields(gbElements, ArrayPropertyName, 0);
        }

        /// <summary>
        /// The elements start after other values of the array.
        /// </summary>
        public static void AddFields(FieldGroup gbElements, string ArrayPropertyName, int FirstElement)
        {
            for (int E = 0; E < ArrayElementName.Length; ++E)
            {
                gbElements.AddField(ArrayElementName[E], ArrayPropertyName + "." + (FirstElement + E));
            }
        }
    }
}
