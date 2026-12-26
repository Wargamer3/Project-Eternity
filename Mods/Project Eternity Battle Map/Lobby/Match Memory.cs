using System;
using System.Runtime;

namespace ProjectEternity.GameScreens.BattleMapScreen
{
    public static class MatchMemory
    {
        /// <summary>
        /// Gives back what the lobby and the loading of the map no longer use. Called once the map covers the lobby.
        /// </summary>
        public static void ReleaseLobbyAndLoading()
        {
            CubeBackgroundSmall.ReleasePicture();

            //Loading a map leaves hundreds of empty megabytes that would otherwise stay reserved for the whole match.
            GCSettings.LargeObjectHeapCompactionMode = GCLargeObjectHeapCompactionMode.CompactOnce;
            GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, true, true);
        }
    }
}
