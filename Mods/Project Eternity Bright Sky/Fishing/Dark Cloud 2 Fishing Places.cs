using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// fishing.cfg: which fish bite where.
    /// </summary>
    public class DarkCloud2FishingPlaces
    {
        private const string MapTag = "FISH_MAP";
        private const string PlaceTag = "FISH_PLACE";
        private const string FishTag = "FISH";
        private const int AreaCircle = 2;
        private const int AnyMap = -1;

        private readonly List<DarkCloud2FishingPlace> ListPlace;

        public DarkCloud2FishingPlaces(List<string> ListLoadError)
        {
            ListPlace = new List<DarkCloud2FishingPlace>();
            string PlacePath = BrightSky2Content.DataPath + DarkCloud2FishingContent.PlacePath;
            if (!File.Exists(PlacePath))
            {
                ListLoadError.Add("Missing " + PlacePath);
                return;
            }

            Encoding ShiftJis = CodePagesEncodingProvider.Instance.GetEncoding(932);
            DarkCloud2FishingPlace ReadPlace = null;
            foreach (GridMapStatement ActiveStatement in GridMapStatement.Split(ShiftJis.GetString(File.ReadAllBytes(PlacePath))))
            {
                if (ActiveStatement.Tag == MapTag)
                {
                    bool IsExclusive = ActiveStatement.ListArgument.Count >= 2 && ActiveStatement.GetInteger(1) != 0;
                    ReadPlace = new DarkCloud2FishingPlace(ActiveStatement.GetInteger(0), IsExclusive);
                    ListPlace.Add(ReadPlace);
                }
                else if (ActiveStatement.Tag == PlaceTag && ActiveStatement.GetInteger(0) == AreaCircle)
                {
                    ReadPlace.SetCircle(new Vector2(ActiveStatement.GetNumber(2), ActiveStatement.GetNumber(3)), ActiveStatement.GetNumber(4));
                }
                else if (ActiveStatement.Tag == FishTag)
                {
                    ReadPlace.ListFish.Add(new DarkCloud2FishingPlace.PlaceFish(ActiveStatement.GetInteger(0), ActiveStatement.GetNumber(1),
                        ActiveStatement.GetNumber(2)));
                }
            }
        }

        /// <summary>
        /// GetAppearFish: the fish of a place of a map, copies the caller may change.
        /// </summary>
        public List<DarkCloud2FishingPlace.PlaceFish> GetFish(int MapNumber, Vector3 Position)
        {
            List<DarkCloud2FishingPlace.PlaceFish> ListFound = new List<DarkCloud2FishingPlace.PlaceFish>();
            foreach (DarkCloud2FishingPlace ActivePlace in ListPlace)
            {
                if (ActivePlace.MapNumber != MapNumber || !ActivePlace.Contains(Position))
                {
                    continue;
                }

                if (ActivePlace.IsExclusive)
                {
                    ListFound.Clear();
                }

                AddFish(ListFound, ActivePlace);
                if (ActivePlace.IsExclusive)
                {
                    break;
                }
            }

            if (ListFound.Count == 0 && MapNumber != AnyMap)
            {
                return GetFish(AnyMap, Position);
            }

            return ListFound;
        }

        private static void AddFish(List<DarkCloud2FishingPlace.PlaceFish> ListFound, DarkCloud2FishingPlace AddedPlace)
        {
            foreach (DarkCloud2FishingPlace.PlaceFish SourceFish in AddedPlace.ListFish)
            {
                DarkCloud2FishingPlace.PlaceFish KnownFish = null;
                foreach (DarkCloud2FishingPlace.PlaceFish ActiveFish in ListFound)
                {
                    if (ActiveFish.KindNumber == SourceFish.KindNumber)
                    {
                        KnownFish = ActiveFish;
                    }
                }

                if (KnownFish == null)
                {
                    ListFound.Add(new DarkCloud2FishingPlace.PlaceFish(SourceFish.KindNumber, SourceFish.Rate, SourceFish.WaitBias));
                }
                else
                {
                    KnownFish.Rate = Math.Max(KnownFish.Rate, SourceFish.Rate);
                    KnownFish.WaitBias = Math.Max(KnownFish.WaitBias, SourceFish.WaitBias);
                }
            }
        }
    }
}
