using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// Removes every enchantment of the board, the spell user gains gold for each of them.
    /// </summary>
    public sealed class RemoveAllEnchantsForGoldEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Remove All Enchants For Gold";

        private int _GoldPerEnchant = 50;

        public RemoveAllEnchantsForGoldEffect()
            : this(null)
        {
        }

        public RemoveAllEnchantsForGoldEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _GoldPerEnchant = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_GoldPerEnchant);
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


            long EstimatedValue = CountEnchants() * _GoldPerEnchant;
            foreach (Player EnchantedPlayer in Params.Map.ListPlayer)
            {
                if (EnchantedPlayer.Enchant != null)
                {
                    SpellActivationContext EnchantedPlayerContext = new SpellActivationContext(SpellContext);
                    EnchantedPlayerContext.Target = EnchantedPlayer;
                    EstimatedValue -= SpellBoardValue.GetPlayerEnchantValue(Params.Map, EnchantedPlayerContext);
                }
            }

            if (Params.Map.ActiveWorldEnchant != null)
            {
                EstimatedValue += SpellBoardValue.GetWorldEnchantRemovalValueForAI(Params.Map, SpellContext.SpellUser);
            }

            Params.AIEffectPreview.ResourceEstimates.AddBoardGoldEstimate(EstimatedValue);
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            SorcererStreetMap Map = Params.Map;
            int EnchantCount = CountEnchants();
            foreach (TerrainSorcererStreet CreatureTerritory in Map.ListSummonedCreature)
            {
                if (CreatureTerritory.DefendingCreature.Enchant != null)
                {
                    CreatureTerritory.DefendingCreature.Enchant = null;
                    CreatureTerritory.DefendingCreature.ClearAbilities();
                }
            }

            foreach (Player EnchantedPlayer in Map.ListPlayer)
            {
                if (EnchantedPlayer.Enchant != null)
                {
                    EnchantedPlayer.Enchant = null;
                    EnchantedPlayer.ClearAbilities();
                }
            }

            foreach (TerrainSorcererStreet EnchantedLand in EnchantHelper.GetEnchantedLands(Map))
            {
                EnchantedLand.Enchant = null;
            }

            Map.ActiveWorldEnchant = null;
            LocalContext.SpellContext.SpellUser.Gold += EnchantCount * _GoldPerEnchant;
            Map.UpdateTotalMagic();
            return "Acquired " + EnchantCount * _GoldPerEnchant + "G";
        }

        private int CountEnchants()
        {
            int EnchantCount = EnchantHelper.GetEnchantedLands(Params.Map).Count;
            if (Params.Map.ActiveWorldEnchant != null)
            {
                EnchantCount++;
            }

            foreach (TerrainSorcererStreet CreatureTerritory in Params.Map.ListSummonedCreature)
            {
                if (CreatureTerritory.DefendingCreature.Enchant != null)
                {
                    EnchantCount++;
                }
            }

            foreach (Player EnchantedPlayer in Params.Map.ListPlayer)
            {
                if (EnchantedPlayer.Enchant != null)
                {
                    EnchantCount++;
                }
            }

            return EnchantCount;
        }

        protected override BaseEffect DoCopy()
        {
            RemoveAllEnchantsForGoldEffect NewEffect = new RemoveAllEnchantsForGoldEffect(Params);
            NewEffect.DoCopyMembers(this);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            RemoveAllEnchantsForGoldEffect Source = (RemoveAllEnchantsForGoldEffect)Copy;
            _GoldPerEnchant = Source._GoldPerEnchant;
        }

        #region Properties

        [Category("Effects")]
        [Description("The gold gained for each enchantment.")]
        [DefaultValue(50)]
        public int GoldPerEnchant
        {
            get
            {
                return _GoldPerEnchant;
            }
            set
            {
                _GoldPerEnchant = value;
            }
        }

        #endregion
    }
}
