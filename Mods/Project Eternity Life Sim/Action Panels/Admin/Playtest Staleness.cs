using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Remembers the content of the structures each playtest used when it last ran. A test is stale once one of those structures
    // differs from that content; undoing the edit makes it fresh again. Only stale tests need to run again.
    sealed class PlaytestStaleness
    {
        readonly Dictionary<SavedNpcPlaytest, PlaytestStamp> DicStampByTest;

        public PlaytestStaleness()
        {
            DicStampByTest = new Dictionary<SavedNpcPlaytest, PlaytestStamp>();
        }

        // Stamps each test whose run has just finished, then compares the stamped structures that changed revision.
        public void Update(ScenePlaytestBatch Runner)
        {
            if (WorldStream.Slot == null)
            {
                return;
            }
            foreach (SavedNpcPlaytest Test in WorldStream.Slot.Playtests)
            {
                ScenePlaytestResult Result = Runner.ResultOf(Test);
                if (Result == null || Test == Runner.Current)
                {
                    continue;
                }
                PlaytestStamp Stamp;
                if (!DicStampByTest.TryGetValue(Test, out Stamp) || Stamp.Result != Result)
                {
                    DicStampByTest[Test] = StampRun(Test, Result);
                }
            }
            foreach (PlaytestStamp Stamp in DicStampByTest.Values)
            {
                foreach (StructureStamp UsedStructure in Stamp.ListStructures)
                {
                    UsedStructure.Compare();
                }
            }
        }

        static PlaytestStamp StampRun(SavedNpcPlaytest Test, ScenePlaytestResult Result)
        {
            PlaytestStamp Stamp = new PlaytestStamp(Result);
            foreach (Structure House in WorldStream.Structures.Structures)
            {
                if (!House.Alive || !Test.UsesStructure(House, WorldStream.Slot.ChunkSize))
                {
                    continue;
                }
                StructureFile.LoadPieces(WorldStream.Slot, WorldStream.Structures, House);
                Stamp.ListStructures.Add(new StructureStamp(House, StructureSignature.Of(House)));
            }
            return Stamp;
        }

        public bool IsStale(SavedNpcPlaytest Test)
        {
            PlaytestStamp Stamp;
            return DicStampByTest.TryGetValue(Test, out Stamp) && Stamp.IsStale();
        }

        public void GatherStaleTests(List<SavedNpcPlaytest> ListStale)
        {
            ListStale.Clear();
            if (WorldStream.Slot == null)
            {
                return;
            }
            foreach (SavedNpcPlaytest Test in WorldStream.Slot.Playtests)
            {
                if (IsStale(Test))
                {
                    ListStale.Add(Test);
                }
            }
        }

        // The test's row in the validation panel: whether it is stale, then its last result.
        public string GetTestLabel(SavedNpcPlaytest Test, ScenePlaytestBatch Runner)
        {
            if (IsStale(Test))
            {
                return "Stale - " + Runner.Row(Test);
            }
            if (Runner.ResultOf(Test) == null)
            {
                return "Not run - " + Test.Name;
            }
            return Runner.Row(Test);
        }
    }
}
