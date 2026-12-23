using System.IO;
using System.ComponentModel;
using System;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The weapon has traits for this Strike, as the runes a spell puts on it: their skills act at the moments of the Strike from this one on. A trait the weapon has
    // already is not added again. Runs at the Before Strike Roll moment.
    public sealed class StrikeAddedTraitsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Added Traits";

        private string _TraitPaths = "";
        private readonly List<Trait> ListAddedTrait;

        public StrikeAddedTraitsEffect()
            : base(Name, false)
        {
            ListAddedTrait = new List<Trait>();
        }

        public StrikeAddedTraitsEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
            ListAddedTrait = new List<Trait>();
        }

        protected override void Load(BinaryReader BR)
        {
            _TraitPaths = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_TraitPaths);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            StrikeRoll Roll = Params.BattleContext.Roll;
            if (ListAddedTrait.Count == 0)
            {
                foreach (string AddedTraitPath in _TraitPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
                {
                    ListAddedTrait.Add(new Trait(AddedTraitPath));
                }
            }

            foreach (Trait AddedTrait in ListAddedTrait)
            {
                if (!Roll.HasWeaponTrait(AddedTrait.AssetPath))
                {
                    Roll.ListAddedTrait.Add(AddedTrait);
                }
            }

            return "Added traits";
        }

        protected override BaseEffect DoCopy()
        {
            StrikeAddedTraitsEffect NewEffect = new StrikeAddedTraitsEffect(Params);
            NewEffect._TraitPaths = _TraitPaths;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StrikeAddedTraitsEffect CopyEffect = (StrikeAddedTraitsEffect)Copy;
            _TraitPaths = CopyEffect._TraitPaths;
        }

        #region Properties

        [Category("Traits")]
        [Description("Traits added to the weapon, as paths under Life Sim/Traits, separated by |.")]
        [DefaultValue("")]
        public string TraitPaths
        {
            get
            {
                return _TraitPaths;
            }
            set
            {
                _TraitPaths = value;
            }
        }

        #endregion
    }
}
