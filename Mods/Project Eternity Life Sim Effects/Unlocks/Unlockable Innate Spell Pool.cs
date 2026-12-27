using System;
using System.IO;
using System.ComponentModel;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Innate spells that share how many times they are cast, as a fan that holds several spells or a talent that gives one of three spells each day.
    // Several of these with the same pool name add their uses, each with its own spells and rank.
    public class UnlockableInnateSpellPool : UnlcokableItemType
    {
        public const string UnlockableTypeName = "Innate Spell Pool";

        private string _PoolName = "";
        private string _SourceName = "";
        private string _SpellPaths = "";
        private string _ChoiceName = "";
        private int _Rank = 0;
        private int _UsesPerDay = 1;
        private int _RestHours = 0;
        private InnateSpellRules.Aims _Aim = InnateSpellRules.Aims.Anyone;
        private string _CastChoices = "";
        private int _DrawnPerDay = 0;
        private readonly List<Spell> ListPoolSpell;

        public UnlockableInnateSpellPool()
            : base(UnlockableTypeName)
        {
            ListPoolSpell = new List<Spell>();
        }

        public override void Unlock()
        {
            if (ListPoolSpell.Count == 0)
            {
                foreach (string SpellPath in _SpellPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
                {
                    ListPoolSpell.Add(new Spell(SpellPath));
                }
            }

            if (_DrawnPerDay > 0)
            {
                LearnDrawnSpells();
            }
            else if (_ChoiceName.Length > 0)
            {
                LearnChosenSpell();
            }
            else
            {
                foreach (Spell PoolSpell in ListPoolSpell)
                {
                    Learn(PoolSpell, _PoolName);
                }

                Params.Owner.Spells.SetPoolUses(_PoolName, _SpellPaths, _UsesPerDay);
            }
        }

        // The day decides: each draw is a use of its own, and the same spell drawn twice can be cast twice.
        private void LearnDrawnSpells()
        {
            PlayerCharacter SpellOwner = Params.Owner;
            for (int D = 1; D <= _DrawnPerDay; D++)
            {
                string DrawnPoolName = _PoolName + " " + D;
                int Result = DailyRoll.GetResult(SpellOwner.Name + DrawnPoolName, SpellOwner.SimHour, ListPoolSpell.Count);
                Learn(ListPoolSpell[Result - 1], DrawnPoolName);
                SpellOwner.Spells.SetPoolUses(DrawnPoolName, _SpellPaths, _UsesPerDay);
            }
        }

        private void LearnChosenSpell()
        {
            PlayerCharacter SpellOwner = Params.Owner;
            if (SpellOwner.IsLevelUpChoiceApplied(_ChoiceName))
            {
                return;
            }

            LevelUpChoice SpellChoice = new LevelUpChoice(_ChoiceName);
            string Selection = SpellOwner.GetLevelUpSelection(_ChoiceName);
            Spell SelectedSpell = null;
            foreach (Spell OfferedSpell in ListPoolSpell)
            {
                if (SpellOwner.Spells.KnowsInnately(OfferedSpell.RelativePath, _SourceName))
                {
                    continue;
                }

                SpellChoice.ListOption.Add(new LevelUpChoiceOption(OfferedSpell.RelativePath, OfferedSpell.Name));
                if (OfferedSpell.RelativePath == Selection)
                {
                    SelectedSpell = OfferedSpell;
                }
            }

            SpellOwner.OfferLevelUpChoice(SpellChoice);
            if (SelectedSpell != null)
            {
                Learn(SelectedSpell, _PoolName);
                SpellOwner.Spells.SetPoolUses(_PoolName, _SpellPaths, _UsesPerDay);
                SpellOwner.RecordAppliedLevelUpChoice(_ChoiceName);
            }
        }

        private void Learn(Spell PoolSpell, string SpellPoolName)
        {
            int Rank = _Rank;
            if (Rank == 0)
            {
                Rank = Math.Max(PoolSpell.Rank, (Params.Owner.Level + 1) / 2);
            }

            Params.Owner.Spells.LearnFromPool(PoolSpell, _SourceName, Rank, new InnateSpellRules(SpellPoolName, _RestHours, _Aim, _CastChoices, _DrawnPerDay > 0));
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_PoolName);
            BW.Write(_SourceName);
            BW.Write(_SpellPaths);
            BW.Write(_ChoiceName);
            BW.Write(_Rank);
            BW.Write(_UsesPerDay);
            BW.Write(_RestHours);
            BW.Write((byte)_Aim);
            BW.Write(_CastChoices);
            BW.Write(_DrawnPerDay);
        }

        public override UnlcokableItemType Copy()
        {
            UnlockableInnateSpellPool NewItem = new UnlockableInnateSpellPool();
            NewItem._PoolName = _PoolName;
            NewItem._SourceName = _SourceName;
            NewItem._SpellPaths = _SpellPaths;
            NewItem._ChoiceName = _ChoiceName;
            NewItem._Rank = _Rank;
            NewItem._UsesPerDay = _UsesPerDay;
            NewItem._RestHours = _RestHours;
            NewItem._Aim = _Aim;
            NewItem._CastChoices = _CastChoices;
            NewItem._DrawnPerDay = _DrawnPerDay;
            return NewItem;
        }

        public override UnlcokableItemType LoadCopy(BinaryReader BR)
        {
            UnlockableInnateSpellPool LoadedItem = new UnlockableInnateSpellPool();
            LoadedItem._PoolName = BR.ReadString();
            LoadedItem._SourceName = BR.ReadString();
            LoadedItem._SpellPaths = BR.ReadString();
            LoadedItem._ChoiceName = BR.ReadString();
            LoadedItem._Rank = BR.ReadInt32();
            LoadedItem._UsesPerDay = BR.ReadInt32();
            LoadedItem._RestHours = BR.ReadInt32();
            LoadedItem._Aim = (InnateSpellRules.Aims)BR.ReadByte();
            LoadedItem._CastChoices = BR.ReadString();
            LoadedItem._DrawnPerDay = BR.ReadInt32();
            return LoadedItem;
        }

        #region Properties

        [Category("Innate Spell Pool")]
        [Description("What the uses of its spells are counted with. Several unlockables with the same name add their uses.")]
        [DefaultValue("")]
        public string PoolName
        {
            get
            {
                return _PoolName;
            }
            set
            {
                _PoolName = value;
            }
        }

        [Category("Innate Spell Pool")]
        [Description("The source the spells are cast from, as a Spellcasting unlockable names it: Innate Primal Spells.")]
        [DefaultValue("")]
        public string SourceName
        {
            get
            {
                return _SourceName;
            }
            set
            {
                _SourceName = value;
            }
        }

        [Category("Innate Spell Pool")]
        [Description("The spells, separated by |, relative to Life Sim/Spells and without the file extension.")]
        [DefaultValue("")]
        public string SpellPaths
        {
            get
            {
                return _SpellPaths;
            }
            set
            {
                _SpellPaths = value;
            }
        }

        [Category("Innate Spell Pool")]
        [Description("The name of the choice when the character gets only one of the spells, for good. Unique on the character. Empty for all of them.")]
        [DefaultValue("")]
        public string ChoiceName
        {
            get
            {
                return _ChoiceName;
            }
            set
            {
                _ChoiceName = value;
            }
        }

        [Category("Innate Spell Pool")]
        [Description("The rank the spells are cast at. 0 for half the level of the character, rounded up.")]
        [DefaultValue(0)]
        public int Rank
        {
            get
            {
                return _Rank;
            }
            set
            {
                _Rank = value;
            }
        }

        [Category("Innate Spell Pool")]
        [Description("How many casts it adds to the pool.")]
        [DefaultValue(1)]
        public int UsesPerDay
        {
            get
            {
                return _UsesPerDay;
            }
            set
            {
                _UsesPerDay = value;
            }
        }

        [Category("Innate Spell Pool")]
        [Description("How many hours pass until a spell of the pool can be cast again, for one cast once an hour. 0 for uses that come back with the daily preparations.")]
        [DefaultValue(0)]
        public int RestHours
        {
            get
            {
                return _RestHours;
            }
            set
            {
                _RestHours = value;
            }
        }

        [Category("Innate Spell Pool")]
        [Description("On whom the spells can be cast.")]
        [DefaultValue(InnateSpellRules.Aims.Anyone)]
        public InnateSpellRules.Aims Aim
        {
            get
            {
                return _Aim;
            }
            set
            {
                _Aim = value;
            }
        }

        [Category("Innate Spell Pool")]
        [Description("The options the spells can be cast with, separated by |, among those they offer, as Canine for an animal form that is always a wolf. Empty for all.")]
        [DefaultValue("")]
        public string CastChoices
        {
            get
            {
                return _CastChoices;
            }
            set
            {
                _CastChoices = value;
            }
        }

        [Category("Innate Spell Pool")]
        [Description("How many of the spells the day gives the character at random, each cast as many times as its uses. 0 for spells that aren't drawn.")]
        [DefaultValue(0)]
        public int DrawnPerDay
        {
            get
            {
                return _DrawnPerDay;
            }
            set
            {
                _DrawnPerDay = value;
            }
        }
        #endregion
    }
}
