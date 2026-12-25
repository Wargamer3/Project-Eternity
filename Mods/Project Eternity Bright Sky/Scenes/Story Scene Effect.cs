using System.Collections.Generic;
using System.Globalization;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// An effect of Dark Cloud 2 in a scene of the scene editor. Its World Name is "Effect " and the name Max's pack gives it, who it follows and who it goes for by
    /// their names in the scene, the point it goes to, the numbers it is given, and " #2" for a second one of the same name, each if any:
    /// "Effect fire @ Monica|monster > 10 0 25.5 = 8 1 #2". The first number of one that follows somebody is his for the effect's script. It starts at its place once the scene shows
    /// it, and is gone when the scene hides it.
    /// </summary>
    public class StorySceneEffect
    {
        public const string NameStart = "Effect ";
        private const string NumberSeparator = " = ";
        private const string AimSeparator = " > ";

        private readonly IStorySceneWorld World;
        private readonly string EffectName;
        private readonly Vector3 Aim;

        /// <summary>
        /// Who it follows, then who it goes for.
        /// </summary>
        private readonly string[] ArrayHolderName;
        private readonly string[] ArrayNumber;
        public readonly EditedSceneStillModel Model;

        /// <summary>
        /// The effect started, which may be over before the scene hides it.
        /// </summary>
        private ActionEffect StartedEffect;

        public StorySceneEffect(IStorySceneWorld World, string WorldName)
        {
            this.World = World;
            Model = new EditedSceneStillModel();
            StartedEffect = null;
            string FullName = WorldName.Substring(NameStart.Length);
            int CopyStart = FullName.IndexOf(StorySceneCharacter.CopySeparator, System.StringComparison.Ordinal);
            if (CopyStart >= 0)
            {
                FullName = FullName.Substring(0, CopyStart);
            }

            ArrayNumber = new string[0];
            int NumberStart = FullName.IndexOf(NumberSeparator, System.StringComparison.Ordinal);
            if (NumberStart >= 0)
            {
                ArrayNumber = FullName.Substring(NumberStart + NumberSeparator.Length).Split(' ');
                FullName = FullName.Substring(0, NumberStart);
            }

            Aim = Vector3.Zero;
            int AimStart = FullName.IndexOf(AimSeparator, System.StringComparison.Ordinal);
            if (AimStart >= 0)
            {
                StorySceneWaves.ReadNumbers(FullName.Substring(AimStart + AimSeparator.Length), out Aim);
                FullName = FullName.Substring(0, AimStart);
            }

            ArrayHolderName = new string[0];
            int HolderStart = FullName.IndexOf(StorySceneCharacter.HolderSeparator, System.StringComparison.Ordinal);
            if (HolderStart >= 0)
            {
                ArrayHolderName = FullName.Substring(HolderStart + StorySceneCharacter.HolderSeparator.Length).Split(StorySceneCharacter.NodeSeparator);
                FullName = FullName.Substring(0, HolderStart);
            }

            EffectName = FullName;
        }

        private StoryEventObject GetHolder(Dictionary<string, StoryEventObject> DicObjectByModelName, int Index)
        {
            StoryEventObject Holder;
            if (Index < ArrayHolderName.Length && DicObjectByModelName.TryGetValue(ArrayHolderName[Index], out Holder))
            {
                return Holder;
            }

            return null;
        }

        private int GetNumber(int Index)
        {
            int Number;
            if (Index < ArrayNumber.Length && int.TryParse(ArrayNumber[Index], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out Number))
            {
                return Number;
            }

            return 0;
        }

        /// <summary>
        /// DicObjectByModelName: everybody of the scene, and the parts of the map it moves, by their names there.
        /// </summary>
        public void Place(Vector3 Position, float Opacity, Dictionary<string, StoryEventObject> DicObjectByModelName)
        {
            if (Opacity <= 0f)
            {
                if (StartedEffect != null && !StartedEffect.IsEnded)
                {
                    World.DeleteSceneEffect(StartedEffect);
                }

                StartedEffect = null;
                return;
            }

            if (StartedEffect == null)
            {
                StartedEffect = World.CreateSceneEffect(EffectName, GetHolder(DicObjectByModelName, 0), GetNumber(0), GetHolder(DicObjectByModelName, 1));
                if (StartedEffect == null)
                {
                    return;
                }

                for (int N = 0; N < ArrayNumber.Length; ++N)
                {
                    StartedEffect.SetValue(N, GetNumber(N));
                }
            }

            StartedEffect.WorkVector1 = Position;
            StartedEffect.WorkVector2 = Aim;
        }
    }
}
