using System;
using System.IO;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// A creature that belongs to one player and grows with the parts that they build into it. Its card takes the form that goes with its strength.
    /// </summary>
    public class RaisedCreature
    {
        public enum PartRefusals
        {
            None,
            WrongSlot,
            LockedSlot,
            NoEffect,
            NeedsElement,
            ElementInUse,
            TooManyDiscards,
            SameCategory,
            NegativeCost,
            NegativeST,
            NoHP,
            MaximumST,
            MaximumHP,
            NotEnoughSkillPoints
        }

        private const int StatsPerSkillPoint = 10;

        public readonly RaisedCreatureSpecies Species;
        public readonly string CardPath;//Tells this creature from all the others, even from the ones of other players.
        public readonly List<RaisingSlot> ListSlot;

        public string Name;//Empty until its owner names it.
        public int Age;
        public int SkillPoints;
        public int ST;
        public int HP;
        public int MagicCost;//Without the parts in the slots, which have their own cost.

        public RaisedCreature(RaisedCreatureSpecies Species)
        {
            this.Species = Species;
            CardPath = Species.Path + "/" + Guid.NewGuid();
            ListSlot = Species.CreateSlots();
            Name = string.Empty;
            Reset();
        }

        /// <summary>
        /// The same creature, to see what a part would change.
        /// </summary>
        public RaisedCreature(RaisedCreature Clone)
        {
            Species = Clone.Species;
            CardPath = Clone.CardPath;
            ListSlot = new List<RaisingSlot>(Clone.ListSlot.Count);
            Name = Clone.Name;
            Age = Clone.Age;
            SkillPoints = Clone.SkillPoints;
            ST = Clone.ST;
            HP = Clone.HP;
            MagicCost = Clone.MagicCost;

            foreach (RaisingSlot SourceSlot in Clone.ListSlot)
            {
                ListSlot.Add(new RaisingSlot(SourceSlot));
            }
        }

        public RaisedCreature(BinaryReader BR, Dictionary<string, BaseSkillRequirement> DicRequirement, Dictionary<string, BaseEffect> DicEffect,
            Dictionary<string, AutomaticSkillTargetType> DicAutomaticSkillTarget, Dictionary<string, ManualSkillTarget> DicManualSkillTarget)
        {
            Species = new RaisedCreatureSpecies(BR.ReadString());
            CardPath = BR.ReadString();
            ListSlot = Species.CreateSlots();
            Name = BR.ReadString();
            Age = BR.ReadInt32();
            SkillPoints = BR.ReadInt32();
            ST = BR.ReadInt32();
            HP = BR.ReadInt32();
            MagicCost = BR.ReadInt32();

            foreach (RaisingSlot LoadedSlot in ListSlot)
            {
                string PartName = BR.ReadString();
                if (PartName.Length > 0)
                {
                    LoadedSlot.InstalledPart = Species.GetPart(PartName);
                    LoadedSlot.InstalledPart.LoadCard(DicRequirement, DicEffect, DicAutomaticSkillTarget, DicManualSkillTarget);
                }
            }
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(Species.Path);
            BW.Write(CardPath);
            BW.Write(Name);
            BW.Write(Age);
            BW.Write(SkillPoints);
            BW.Write(ST);
            BW.Write(HP);
            BW.Write(MagicCost);

            foreach (RaisingSlot SavedSlot in ListSlot)
            {
                if (SavedSlot.InstalledPart == null)
                {
                    BW.Write(string.Empty);
                }
                else
                {
                    BW.Write(SavedSlot.InstalledPart.Name);
                }
            }
        }

        /// <summary>
        /// As it was before its owner raised it, except for its name. The parts in its slots are lost.
        /// </summary>
        public void Reset()
        {
            Age = 0;
            SkillPoints = Species.StartingSkillPoints;
            ST = Species.StartingST;
            HP = Species.StartingHP;
            MagicCost = Species.StartingMagicCost;
            foreach (RaisingSlot UsedSlot in ListSlot)
            {
                UsedSlot.InstalledPart = null;
            }
        }

        public int GetResetMoney()
        {
            return Age * Species.ResetMoneyPerYear;
        }

        public bool CanGrowOlder()
        {
            return Age < Species.MaximumAge;
        }

        public bool OpensSlotAtCurrentAge()
        {
            foreach (RaisingSlot OwnedSlot in ListSlot)
            {
                if (OwnedSlot.RequiredAge == Age)
                {
                    return true;
                }
            }

            return false;
        }

        public void GrowOlder()
        {
            ++Age;
            SkillPoints += Species.SkillPointsPerYear;
        }

        public List<RaisingPart> GetInstalledParts()
        {
            List<RaisingPart> ListInstalledPart = new List<RaisingPart>();
            foreach (RaisingSlot UsedSlot in ListSlot)
            {
                if (UsedSlot.InstalledPart != null)
                {
                    ListInstalledPart.Add(UsedSlot.InstalledPart);
                }
            }

            return ListInstalledPart;
        }

        public CreatureCard.ElementalAffinity GetElement()
        {
            foreach (RaisingPart InstalledPart in GetInstalledParts())
            {
                if (InstalledPart.PartType == RaisingPart.PartTypes.Element)
                {
                    return InstalledPart.Card.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.None).ArrayElementAffinity[0];
                }
            }

            return CreatureCard.ElementalAffinity.Neutral;
        }

        public int GetTotalMagicCost()
        {
            int TotalMagicCost = MagicCost;
            foreach (RaisingPart InstalledPart in GetInstalledParts())
            {
                TotalMagicCost += InstalledPart.Card.MagicCost;
            }

            return TotalMagicCost;
        }

        /// <summary>
        /// The stronger the creature is, the more points it needs to grow.
        /// </summary>
        public int GetSkillPointCost(RaisingPart NewPart)
        {
            int GrownStat = 0;
            if (NewPart.Card.OriginalST != 0)
            {
                GrownStat = ST;
            }

            if (NewPart.Card.OriginalMaxHP != 0)
            {
                GrownStat = Math.Max(GrownStat, HP);
            }

            return NewPart.SkillPoints + (GrownStat + StatsPerSkillPoint - 1) / StatsPerSkillPoint;
        }

        public PartRefusals GetGrowthRefusal(RaisingPart GrowthPart)
        {
            int GrownST = ST + GrowthPart.Card.OriginalST;
            int GrownHP = HP + GrowthPart.Card.OriginalMaxHP;
            if (MathHelper.Clamp(GrownST, 0, Species.MaximumST) == ST && MathHelper.Clamp(GrownHP, 1, Species.MaximumHP) == HP)
            {
                return PartRefusals.NoEffect;
            }

            if (GetTotalMagicCost() + GrowthPart.Card.MagicCost < 0)
            {
                return PartRefusals.NegativeCost;
            }

            if (GrownST < 0)
            {
                return PartRefusals.NegativeST;
            }

            if (GrownHP < 1)
            {
                return PartRefusals.NoHP;
            }

            if (GrownST > Species.MaximumST)
            {
                return PartRefusals.MaximumST;
            }

            if (GrownHP > Species.MaximumHP)
            {
                return PartRefusals.MaximumHP;
            }

            if (GetSkillPointCost(GrowthPart) > SkillPoints)
            {
                return PartRefusals.NotEnoughSkillPoints;
            }

            return PartRefusals.None;
        }

        public PartRefusals GetInstallationRefusal(RaisingPart NewPart, RaisingSlot TargetSlot)
        {
            if (TargetSlot.InstalledPart != null || TargetSlot.PartType != NewPart.PartType)
            {
                return PartRefusals.WrongSlot;
            }

            if (Age < TargetSlot.RequiredAge)
            {
                return PartRefusals.LockedSlot;
            }

            if (NewPart.NeedsElement && GetElement() == CreatureCard.ElementalAffinity.Neutral)
            {
                return PartRefusals.NeedsElement;
            }

            int DiscardCount = NewPart.Card.DiscardCardRequired;
            foreach (RaisingPart InstalledPart in GetInstalledParts())
            {
                if (NewPart.Category.Length > 0 && InstalledPart.Category == NewPart.Category)
                {
                    return PartRefusals.SameCategory;
                }

                DiscardCount += InstalledPart.Card.DiscardCardRequired;
            }

            if (DiscardCount > Species.MaximumDiscards)
            {
                return PartRefusals.TooManyDiscards;
            }

            if (GetTotalMagicCost() + NewPart.Card.MagicCost < 0)
            {
                return PartRefusals.NegativeCost;
            }

            if (GetSkillPointCost(NewPart) > SkillPoints)
            {
                return PartRefusals.NotEnoughSkillPoints;
            }

            return PartRefusals.None;
        }

        public PartRefusals GetErasureRefusal(RaisingSlot TargetSlot)
        {
            if (TargetSlot.InstalledPart == null)
            {
                return PartRefusals.WrongSlot;
            }

            if (TargetSlot.PartType == RaisingPart.PartTypes.Element)
            {
                foreach (RaisingPart InstalledPart in GetInstalledParts())
                {
                    if (InstalledPart.NeedsElement)
                    {
                        return PartRefusals.ElementInUse;
                    }
                }
            }

            if (GetTotalMagicCost() - TargetSlot.InstalledPart.Card.MagicCost < 0)
            {
                return PartRefusals.NegativeCost;
            }

            return PartRefusals.None;
        }

        public void Grow(RaisingPart GrowthPart)
        {
            SkillPoints -= GetSkillPointCost(GrowthPart);
            ST += GrowthPart.Card.OriginalST;
            HP += GrowthPart.Card.OriginalMaxHP;
            MagicCost += GrowthPart.Card.MagicCost;
        }

        public void InstallPart(RaisingPart NewPart, RaisingSlot TargetSlot)
        {
            SkillPoints -= GetSkillPointCost(NewPart);
            TargetSlot.InstalledPart = NewPart;
        }

        public string GetForm()
        {
            return Species.GetForm(ST, HP);
        }

        public string GetName()
        {
            if (Name.Length > 0)
            {
                return Name;
            }

            return GetForm();
        }

        /// <summary>
        /// With its picture, unless Content is null.
        /// </summary>
        public CreatureCard CreateCard(ContentManager Content, Dictionary<string, BaseSkillRequirement> DicRequirement, Dictionary<string, BaseEffect> DicEffect,
            Dictionary<string, AutomaticSkillTargetType> DicAutomaticSkillTarget, Dictionary<string, ManualSkillTarget> DicManualSkillTarget)
        {
            string FormAssetPath = Species.GetFormAssetPath(GetElement(), GetForm());
            CreatureCard FormCard = new CreatureCard(CardPath, FormAssetPath, Content, DicRequirement, DicEffect, DicAutomaticSkillTarget, DicManualSkillTarget);

            return new CreatureCard(FormCard, this, DicRequirement, DicEffect, DicAutomaticSkillTarget, DicManualSkillTarget);
        }
    }
}
