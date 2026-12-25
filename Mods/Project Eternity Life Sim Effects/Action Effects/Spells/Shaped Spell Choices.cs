using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The spells a character can cast now through an action that shapes them, as a blow that delivers one: those the action does something with.
    /// </summary>
    public sealed class ShapedSpellChoices
    {
        // OwnCasts: the spells it can cast now. HighestSlot: any spell it knows from the source of its slots, cast from its highest slot, some ranks lower than it.
        // Scrolls: the spells of the scrolls it carries.
        public enum Sources : byte { OwnCasts, HighestSlot, Scrolls }

        private const string ScrollTraitName = "Scroll";

        private readonly PlayerCharacter SpellUser;
        private readonly CastableSpell ShapingAction;
        private readonly Sources Source;
        private readonly string SpellKinds;
        private readonly int MaximumActions;
        private readonly int SlotRankLoss;
        // How high the ranks of two spells cast together can add up to. 0 for an action that delivers one.
        public readonly int JoinedRankLimit;

        public ShapedSpellChoices(PlayerCharacter SpellUser, CastableSpell ShapingAction, Sources Source, string SpellKinds, int MaximumActions, int SlotRankLoss, int JoinedRankLimit)
        {
            this.SpellUser = SpellUser;
            this.ShapingAction = ShapingAction;
            this.Source = Source;
            this.SpellKinds = SpellKinds;
            this.MaximumActions = MaximumActions;
            this.SlotRankLoss = SlotRankLoss;
            this.JoinedRankLimit = JoinedRankLimit;
        }

        public List<ShapedSpellChoice> GetChoices()
        {
            List<ShapedSpellChoice> ListChoice = new List<ShapedSpellChoice>();
            foreach (CastableSpell OwnedCast in GetCasts())
            {
                AddVersions(ListChoice, OwnedCast.CreateShapedBy(ShapingAction, null, 0));
            }

            return ListChoice;
        }

        public bool HasChoice()
        {
            foreach (CastableSpell OwnedCast in GetCasts())
            {
                List<ShapedSpellChoice> ListVersion = new List<ShapedSpellChoice>();
                AddVersions(ListVersion, OwnedCast.CreateShapedBy(ShapingAction, null, 0));
                if (ListVersion.Count > 0)
                {
                    return true;
                }
            }

            return false;
        }

        // The first spell with each other one the same Strike can deliver with it. A prepared spell joins itself only from another slot.
        public List<ShapedSpellChoice> GetJoinedChoices(ShapedSpellChoice FirstChoice)
        {
            List<ShapedSpellChoice> ListJoinedChoice = new List<ShapedSpellChoice>();
            CastableSpell FirstSpell = FirstChoice.ShapedSpell;
            foreach (ShapedSpellChoice SecondChoice in GetChoices())
            {
                CastableSpell SecondSpell = SecondChoice.ShapedSpell;
                bool IsSameSpell = SecondSpell.CastSpell.RelativePath == FirstSpell.CastSpell.RelativePath && SecondSpell.CastSpell.SpellType != Spell.SpellTypes.Cantrip;
                if (!IsSameSpell && FirstSpell.GetCastRank() + SecondSpell.GetCastRank() <= JoinedRankLimit)
                {
                    ListJoinedChoice.Add(new ShapedSpellChoice(FirstSpell.CreateShapedBy(ShapingAction, SecondSpell, SecondChoice.ActionsSpent), FirstChoice.ActionsSpent));
                }
            }

            return ListJoinedChoice;
        }

        private void AddVersions(List<ShapedSpellChoice> ListChoice, CastableSpell ShapedSpell)
        {
            if (!ShapedSpell.CanCast())
            {
                return;
            }

            Spell CastSpell = ShapedSpell.CastSpell;
            int LeastActions = CastSpell.MinActions;
            LeastActions = Math.Max(1, LeastActions);
            int MostActions = CastSpell.MaxActions;
            MostActions = Math.Min(MaximumActions, MostActions);
            for (int A = LeastActions; A <= MostActions; A++)
            {
                if (!ShapedSpell.CanCastWithActions(A))
                {
                    continue;
                }

                List<string> ListCastChoice = ShapedSpell.GetCastChoices(A);
                if (ListCastChoice.Count == 0)
                {
                    ListCastChoice.Add(string.Empty);
                }

                foreach (string CastChoice in ListCastChoice)
                {
                    // An option can be all the damage of a spell: the action sees it.
                    CastableSpell ChosenSpell = ShapedSpell.CreateWithChoice(CastChoice);
                    if (ChosenSpell.IsShaped(A))
                    {
                        ListChoice.Add(new ShapedSpellChoice(ChosenSpell, A));
                    }
                }
            }
        }

        private List<CastableSpell> GetCasts()
        {
            switch (Source)
            {
                case Sources.HighestSlot:
                    return GetSlotCasts();

                case Sources.Scrolls:
                    return GetScrollCasts();

                default:
                    return GetOwnCasts();
            }
        }

        private List<CastableSpell> GetOwnCasts()
        {
            List<CastableSpell> ListCast = new List<CastableSpell>();
            string[] ArrayKind = SpellKinds.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            foreach (Spell OwnedSpell in SpellUser.GetKnownAndPreparedSpells())
            {
                CastableSpell OwnedCast = new CastableSpell(SpellUser, OwnedSpell);
                if (!OwnedSpell.IsAction() && OwnedSpell.CastingTime == Spell.CastingTimes.Actions && Array.IndexOf(ArrayKind, OwnedCast.GetCastKind().ToString()) >= 0)
                {
                    ListCast.Add(OwnedCast);
                }
            }

            return ListCast;
        }

        private List<CastableSpell> GetSlotCasts()
        {
            List<CastableSpell> ListCast = new List<CastableSpell>();
            int SlotRank = SpellUser.Combat.GetHighestUnspentSlotRank();
            if (SlotRank == 0)
            {
                return ListCast;
            }

            string SlotSourceName = SpellUser.Combat.SlotSpellcastingSourceName;
            foreach (KnownSpell OwnedSpell in SpellUser.Spells.GetSpells())
            {
                bool IsFromSlots = OwnedSpell.SourceName.Length == 0 || string.Equals(OwnedSpell.SourceName, SlotSourceName, StringComparison.OrdinalIgnoreCase);
                if (IsFromSlots && OwnedSpell.LearnedSpell.SpellType == Spell.SpellTypes.Spell && OwnedSpell.LearnedSpell.CastingTime == Spell.CastingTimes.Actions)
                {
                    ListCast.Add(new CastableSpell(SpellUser, OwnedSpell.LearnedSpell).CreateFromSlotOfRank(SlotRank, SlotRankLoss));
                }
            }

            return ListCast;
        }

        private List<CastableSpell> GetScrollCasts()
        {
            List<CastableSpell> ListCast = new List<CastableSpell>();
            List<ItemInfo> ListCarriedStack = new List<ItemInfo>();
            SpellUser.Inventory.CopyCarried(ListCarriedStack);
            foreach (ItemInfo CarriedStack in ListCarriedStack)
            {
                Item CarriedItem = CarriedStack.OwnedItem;
                if (CarriedItem.ArrayCapability == null || !SaveEffect.HasTraitName(CarriedItem.ListTraitsRelativePath, ScrollTraitName))
                {
                    continue;
                }

                foreach (CharacterCapability ItemCapability in CarriedItem.ArrayCapability)
                {
                    Spell StoredSpell = ItemCapability.SourceItemSpell;
                    if (StoredSpell != null && StoredSpell.CastingTime == Spell.CastingTimes.Actions)
                    {
                        ListCast.Add(new CastableSpell(SpellUser, StoredSpell, string.Empty, CarriedItem, ItemCapability.SourceItemSpellRank, false));
                    }
                }
            }

            return ListCast;
        }
    }
}
