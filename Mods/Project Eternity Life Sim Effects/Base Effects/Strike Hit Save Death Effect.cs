using System;
using System.IO;
using System.ComponentModel;
using System.Collections.Generic;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The target of a hit makes a save against a fixed difficulty or dies, as one a vorpal blade decapitates.
    public sealed class StrikeHitSaveDeathEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Hit Save Death";

        private string _EffectName = "";
        private string _SaveType = "Fortitude";
        private int _DC = 37;
        private int _IncapacitationLevel = 17;
        private string _TraitPaths = "";

        public StrikeHitSaveDeathEffect()
            : base(Name, false)
        {
        }

        public StrikeHitSaveDeathEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _EffectName = BR.ReadString();
            _SaveType = BR.ReadString();
            _DC = BR.ReadInt32();
            _IncapacitationLevel = BR.ReadInt32();
            _TraitPaths = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_EffectName);
            BW.Write(_SaveType);
            BW.Write(_DC);
            BW.Write(_IncapacitationLevel);
            BW.Write(_TraitPaths);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            PlayerCharacter Attacker = Params.BattleContext.Self;
            PlayerCharacter Target = Params.BattleContext.Opponent;
            Skirmish Fight = Params.BattleContext.Fight;
            List<string> ListTraitPath = new List<string>(_TraitPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));
            List<PlayerCharacter> ListTarget = new List<PlayerCharacter>();
            ListTarget.Add(Target);
            SaveEffect HitEffect = new SaveEffect(Attacker, _EffectName, ListTraitPath, new List<string>(), false, false, ListTarget, _IncapacitationLevel, null, null, false, null);
            DefensiveSave DeathSave = Fight.RollDefensiveSave(HitEffect, Target, _SaveType, RandomHelper.Next(20) + 1, Target.Combat.GetSaveModifier(_SaveType, 0), 0, ClassDifficulty.GetItemDC(Attacker, _DC), 0);
            Fight.StartSequence(new EncounterSaveDeath(Fight, Target, _SaveType, DeathSave), Attacker);

            return "Save against " + _EffectName;
        }

        protected override BaseEffect DoCopy()
        {
            StrikeHitSaveDeathEffect NewEffect = new StrikeHitSaveDeathEffect(Params);

            NewEffect._EffectName = _EffectName;
            NewEffect._SaveType = _SaveType;
            NewEffect._DC = _DC;
            NewEffect._IncapacitationLevel = _IncapacitationLevel;
            NewEffect._TraitPaths = _TraitPaths;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StrikeHitSaveDeathEffect CopyEffect = (StrikeHitSaveDeathEffect)Copy;

            _EffectName = CopyEffect._EffectName;
            _SaveType = CopyEffect._SaveType;
            _DC = CopyEffect._DC;
            _IncapacitationLevel = CopyEffect._IncapacitationLevel;
            _TraitPaths = CopyEffect._TraitPaths;
        }

        #region Properties

        [Category("Save")]
        [Description("Name of the effect in the combat log, such as Hauling.")]
        [DefaultValue("")]
        public string EffectName
        {
            get
            {
                return _EffectName;
            }
            set
            {
                _EffectName = value;
            }
        }

        [Category("Save")]
        [Description("The save of the target: Fortitude, Reflex or Will.")]
        [DefaultValue("Fortitude")]
        public string SaveType
        {
            get
            {
                return _SaveType;
            }
            set
            {
                _SaveType = value;
            }
        }

        [Category("Save")]
        [Description("Difficulty of the save.")]
        [DefaultValue(37)]
        public int DC
        {
            get
            {
                return _DC;
            }
            set
            {
                _DC = value;
            }
        }

        [Category("Save")]
        [Description("Highest level the effect holds, the level of its item. A higher creature uses the outcome one degree better. 0 for an effect without incapacitation.")]
        [DefaultValue(17)]
        public int IncapacitationLevel
        {
            get
            {
                return _IncapacitationLevel;
            }
            set
            {
                _IncapacitationLevel = value;
            }
        }

        [Category("Save")]
        [Description("Traits of the effect, as paths under Life Sim/Traits, separated by |.")]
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
