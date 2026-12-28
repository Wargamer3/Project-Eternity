using System;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// A kind of creature that a player raises. Its folder holds a creature card for each of its forms, by element, and for each part that can be built into it.
    /// Species.ini says which form goes with which strength, the age that opens each slot, and what each part is.
    /// </summary>
    public class RaisedCreatureSpecies
    {
        private const string SpeciesFolder = "Sorcerer Street/Raised Creatures/";
        private const string StartHeader = "Start";
        private const string LimitsHeader = "Limits";
        private const string GrowthHeader = "Growth";
        private const string SlotsHeader = "Slots";
        private const string FormsHeader = "Forms";
        private const string PartsHeader = "Parts";
        private const int StatsPerForm = 10;

        public readonly string Path;
        public readonly int StartingST;
        public readonly int StartingHP;
        public readonly int StartingMagicCost;
        public readonly int StartingSkillPoints;
        public readonly int MaximumST;
        public readonly int MaximumHP;
        public readonly int MaximumDiscards;
        public readonly int MaximumAge;
        public readonly int SkillPointsPerYear;
        public readonly int ResetMoneyPerYear;
        public readonly List<RaisingPart> ListPart;

        private readonly List<string[]> ListFormByHP;//One line for each 10 HP, one form for each 10 ST
        private readonly Dictionary<string, string> DicSlotAgesByPartType;

        public RaisedCreatureSpecies(string Path)
        {
            this.Path = Path;
            ListPart = new List<RaisingPart>();
            ListFormByHP = new List<string[]>();

            IniFile IniSpecies = IniFile.ReadFromFile("Content/" + SpeciesFolder + Path + "/Species.ini");
            StartingST = int.Parse(IniSpecies.ReadField(StartHeader, "ST"));
            StartingHP = int.Parse(IniSpecies.ReadField(StartHeader, "HP"));
            StartingMagicCost = int.Parse(IniSpecies.ReadField(StartHeader, "Magic Cost"));
            StartingSkillPoints = int.Parse(IniSpecies.ReadField(StartHeader, "Skill Points"));
            MaximumST = int.Parse(IniSpecies.ReadField(LimitsHeader, "ST"));
            MaximumHP = int.Parse(IniSpecies.ReadField(LimitsHeader, "HP"));
            MaximumDiscards = int.Parse(IniSpecies.ReadField(LimitsHeader, "Discards"));
            MaximumAge = int.Parse(IniSpecies.ReadField(LimitsHeader, "Age"));
            SkillPointsPerYear = int.Parse(IniSpecies.ReadField(GrowthHeader, "Skill Points Per Year"));
            ResetMoneyPerYear = int.Parse(IniSpecies.ReadField(GrowthHeader, "Reset Money Per Year"));

            foreach (string FormLine in IniSpecies.ReadAllValues(FormsHeader))
            {
                ListFormByHP.Add(FormLine.Split(','));
            }

            DicSlotAgesByPartType = IniSpecies.ReadHeader(SlotsHeader);
            foreach (KeyValuePair<string, string> PartLine in IniSpecies.ReadHeader(PartsHeader))
            {
                ListPart.Add(new RaisingPart(PartLine.Key, PartLine.Value, Path, SpeciesFolder + Path));
            }
        }

        public string GetForm(int ST, int HP)
        {
            return ListFormByHP[HP / StatsPerForm][ST / StatsPerForm];
        }

        public string GetFormAssetPath(CreatureCard.ElementalAffinity Element, string Form)
        {
            return SpeciesFolder + Path + "/" + Element + "/" + Form;
        }

        public List<RaisingSlot> CreateSlots()
        {
            List<RaisingSlot> ListSlot = new List<RaisingSlot>();
            foreach (KeyValuePair<string, string> SlotAges in DicSlotAgesByPartType)
            {
                RaisingPart.PartTypes PartType = Enum.Parse<RaisingPart.PartTypes>(SlotAges.Key);
                foreach (string RequiredAge in SlotAges.Value.Split(','))
                {
                    ListSlot.Add(new RaisingSlot(PartType, int.Parse(RequiredAge)));
                }
            }

            return ListSlot;
        }

        public string GetEmptySlotAssetPath()
        {
            return SpeciesFolder + Path + "/Empty Slot";
        }

        public RaisingPart GetPart(string PartName)
        {
            foreach (RaisingPart NamedPart in ListPart)
            {
                if (NamedPart.Name == PartName)
                {
                    return NamedPart;
                }
            }

            return null;
        }
    }
}
