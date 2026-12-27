using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character has a circumstance bonus to Seek some kinds of creatures.
    public sealed class PassiveSeekBonusAgainstEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Passive Seek Bonus Against";

        private int _Bonus = 2;
        private int _DistanceFeet = 30;
        private string _TraitPaths = "";

        public PassiveSeekBonusAgainstEffect()
            : base(Name, false)
        {
        }

        public PassiveSeekBonusAgainstEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Bonus = BR.ReadInt32();
            _DistanceFeet = BR.ReadInt32();
            _TraitPaths = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Bonus);
            BW.Write(_DistanceFeet);
            BW.Write(_TraitPaths);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            List<string> ListTraitPath = new List<string>(_TraitPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));
            Params.BattleContext.Self.Combat.ListSeekBonus.Add(new SeekBonus(_Bonus, _DistanceFeet, false, ListTraitPath));
            return "+" + _Bonus + " to Seek them";
        }

        protected override BaseEffect DoCopy()
        {
            PassiveSeekBonusAgainstEffect NewEffect = new PassiveSeekBonusAgainstEffect(Params);
            NewEffect._Bonus = _Bonus;
            NewEffect._DistanceFeet = _DistanceFeet;
            NewEffect._TraitPaths = _TraitPaths;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            PassiveSeekBonusAgainstEffect CopyEffect = (PassiveSeekBonusAgainstEffect)Copy;
            _Bonus = CopyEffect._Bonus;
            _DistanceFeet = CopyEffect._DistanceFeet;
            _TraitPaths = CopyEffect._TraitPaths;
        }

        #region Properties

        [Category("Seek")]
        [Description("The bonus.")]
        [DefaultValue(2)]
        public int Bonus
        {
            get
            {
                return _Bonus;
            }

            set
            {
                _Bonus = value;
            }
        }

        [Category("Seek")]
        [Description("How near they must be, in feet.")]
        [DefaultValue(30)]
        public int DistanceFeet
        {
            get
            {
                return _DistanceFeet;
            }

            set
            {
                _DistanceFeet = value;
            }
        }

        [Category("Seek")]
        [Description("The traits of these creatures, separated by |, under Life Sim/Traits.")]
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
