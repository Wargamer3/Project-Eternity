using System;
using System.Collections.Generic;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The Strike gets the damage effects of the granted traits.
    // When its weapon already has one of the traits listed for the die increase, its damage die grows one step instead.
    public sealed class StrikeGrantedDamageTraitsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Granted Damage Traits";

        private string _GrantedTraits = "";
        private string _DieIncreaseTraits = "";
        // The granted traits, loaded at the first Strike. The copies of the effect share the list.
        private List<Trait> ListGrantedTrait;

        public StrikeGrantedDamageTraitsEffect()
            : base(Name, false)
        {
            ListGrantedTrait = new List<Trait>();
        }

        public StrikeGrantedDamageTraitsEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
            ListGrantedTrait = new List<Trait>();
        }

        protected override void Load(BinaryReader BR)
        {
            _GrantedTraits = BR.ReadString();
            _DieIncreaseTraits = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_GrantedTraits);
            BW.Write(_DieIncreaseTraits);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            StrikeRoll Roll = Params.BattleContext.Roll;
            foreach (string DieIncreaseTraitPath in _DieIncreaseTraits.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                if (Roll.Weapon.HasTraitAsset(DieIncreaseTraitPath))
                {
                    Roll.DiceFaces = GetNextDieFaces(Roll.DiceFaces);

                    return "Damage die d" + Roll.DiceFaces;
                }
            }

            if (ListGrantedTrait.Count == 0)
            {
                foreach (string GrantedTraitPath in _GrantedTraits.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
                {
                    ListGrantedTrait.Add(new Trait(GrantedTraitPath));
                }
            }

            foreach (Trait GrantedTrait in ListGrantedTrait)
            {
                LifeSimCombatOperations.RunDamage(GrantedTrait, Roll);
            }

            return "Granted damage traits";
        }

        protected override BaseEffect DoCopy()
        {
            StrikeGrantedDamageTraitsEffect NewEffect = new StrikeGrantedDamageTraitsEffect(Params);

            NewEffect._GrantedTraits = _GrantedTraits;
            NewEffect._DieIncreaseTraits = _DieIncreaseTraits;
            NewEffect.ListGrantedTrait = ListGrantedTrait;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StrikeGrantedDamageTraitsEffect CopyEffect = (StrikeGrantedDamageTraitsEffect)Copy;

            _GrantedTraits = CopyEffect._GrantedTraits;
            _DieIncreaseTraits = CopyEffect._DieIncreaseTraits;
            ListGrantedTrait = CopyEffect.ListGrantedTrait;
        }

        private static int GetNextDieFaces(int Faces)
        {
            switch (Faces)
            {
                case 4:
                    return 6;

                case 6:
                    return 8;

                case 8:
                    return 10;

                case 10:
                    return 12;

                default:
                    return Faces;
            }
        }

        #region Properties

        [Category("Strike")]
        [Description("Trait asset paths separated by |. Their damage effects apply to the Strike.")]
        [DefaultValue("")]
        public string GrantedTraits
        {
            get
            {
                return _GrantedTraits;
            }
            set
            {
                _GrantedTraits = value;
                ListGrantedTrait = new List<Trait>();
            }
        }

        [Category("Strike")]
        [Description("Trait asset paths separated by |. If the weapon of the Strike already has one of these, increase the main damage die instead.")]
        [DefaultValue("")]
        public string DieIncreaseTraits
        {
            get
            {
                return _DieIncreaseTraits;
            }
            set
            {
                _DieIncreaseTraits = value;
            }
        }

        #endregion
    }
}
