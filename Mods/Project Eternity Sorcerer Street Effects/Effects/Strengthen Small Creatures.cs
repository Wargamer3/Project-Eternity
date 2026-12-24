using System.IO;
using System.Collections.Generic;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// The weak creatures of the spell user gain HP and their owner gains gold, or the card goes back to the book when there are not enough of them.
    /// </summary>
    public sealed class StrengthenSmallCreaturesEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Strengthen Small Creatures";

        private int _MinimumCount = 5;
        private int _MaximumMaxHP = 30;
        private int _HPGain = 10;
        private int _Gold = 500;

        public StrengthenSmallCreaturesEffect()
            : this(null)
        {
        }

        public StrengthenSmallCreaturesEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _MinimumCount = BR.ReadInt32();
            _MaximumMaxHP = BR.ReadInt32();
            _HPGain = BR.ReadInt32();
            _Gold = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_MinimumCount);
            BW.Write(_MaximumMaxHP);
            BW.Write(_HPGain);
            BW.Write(_Gold);
        }

        public override bool CanActivate()
        {
            return true;
        }

        public override bool PreviewForAI()
        {
            SpellActivationContext SpellContext = Params.AIEffectPreview.SpellContext;
            if (SpellContext == null)
            {
                return false;
            }


            int SmallCreatureCount = GetSmallCreatures(SpellContext.SpellUser).Count;
            if (SmallCreatureCount >= _MinimumCount)
            {
                Params.AIEffectPreview.ResourceEstimates.AddBoardGoldEstimate(_Gold + SmallCreatureCount * _HPGain);
            }

            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            Player SpellUser = LocalContext.SpellContext.SpellUser;
            List<CreatureCard> ListSmallCreature = GetSmallCreatures(SpellUser);
            if (ListSmallCreature.Count < _MinimumCount)
            {
                RecycleToBookEffect.ReturnSpellToBook(Params, LocalContext.SpellContext);
                return "Recycle to Book";
            }

            foreach (CreatureCard SmallCreature in ListSmallCreature)
            {
                if (!SmallCreature.IsHPProtected(SorcererStreetBattleContext.EffectActivationPhases.Enchant))
                {
                    SmallCreature.MaxHP += _HPGain;
                    SmallCreature.CurrentHP += _HPGain;
                }
            }

            SpellUser.Gold += _Gold;
            Params.Map.UpdateTotalMagic();
            return "Acquired " + _Gold + "G";
        }

        private List<CreatureCard> GetSmallCreatures(Player SpellUser)
        {
            List<CreatureCard> ListSmallCreature = new List<CreatureCard>();
            foreach (TerrainSorcererStreet OwnedTerritory in SpellUser.ListSummonedCreature)
            {
                if (OwnedTerritory.DefendingCreature.MaxHP <= _MaximumMaxHP)
                {
                    ListSmallCreature.Add(OwnedTerritory.DefendingCreature);
                }
            }

            return ListSmallCreature;
        }

        protected override BaseEffect DoCopy()
        {
            StrengthenSmallCreaturesEffect NewEffect = new StrengthenSmallCreaturesEffect(Params);
            NewEffect.DoCopyMembers(this);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StrengthenSmallCreaturesEffect Source = (StrengthenSmallCreaturesEffect)Copy;
            _MinimumCount = Source._MinimumCount;
            _MaximumMaxHP = Source._MaximumMaxHP;
            _HPGain = Source._HPGain;
            _Gold = Source._Gold;
        }

        #region Properties

        [Category("Effects")]
        [Description("The number of small creatures the spell user must own.")]
        [DefaultValue(5)]
        public int MinimumCount
        {
            get
            {
                return _MinimumCount;
            }
            set
            {
                _MinimumCount = value;
            }
        }

        [Category("Effects")]
        [Description("The highest maximum HP of a small creature.")]
        [DefaultValue(30)]
        public int MaximumMaxHP
        {
            get
            {
                return _MaximumMaxHP;
            }
            set
            {
                _MaximumMaxHP = value;
            }
        }

        [Category("Effects")]
        [Description("The HP and maximum HP each of them gains.")]
        [DefaultValue(10)]
        public int HPGain
        {
            get
            {
                return _HPGain;
            }
            set
            {
                _HPGain = value;
            }
        }

        [Category("Effects")]
        [Description("The gold the spell user gains.")]
        [DefaultValue(500)]
        public int Gold
        {
            get
            {
                return _Gold;
            }
            set
            {
                _Gold = value;
            }
        }

        #endregion
    }
}
