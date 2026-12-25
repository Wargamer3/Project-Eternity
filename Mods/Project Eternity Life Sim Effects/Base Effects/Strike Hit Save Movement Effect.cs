using System.IO;
using System.ComponentModel;
using System.Collections.Generic;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The target of a hit makes a save against a fixed difficulty or is moved in the direction the attacker chooses, as by a hauling weapon.
    public sealed class StrikeHitSaveMovementEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Strike Hit Save Movement";

        private string _EffectName = "";
        private string _SaveType = "Reflex";
        private int _DC = 20;
        private int _DistanceFeet = 5;

        public StrikeHitSaveMovementEffect()
            : base(Name, false)
        {
        }

        public StrikeHitSaveMovementEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _EffectName = BR.ReadString();
            _SaveType = BR.ReadString();
            _DC = BR.ReadInt32();
            _DistanceFeet = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_EffectName);
            BW.Write(_SaveType);
            BW.Write(_DC);
            BW.Write(_DistanceFeet);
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
            SaveEffect HitEffect = new SaveEffect(Attacker, _EffectName, new List<string>(), new List<string>(), false, Target);
            DefensiveSave MovementSave = Fight.RollDefensiveSave(HitEffect, Target, _SaveType, RandomHelper.Next(20) + 1, Target.Combat.GetSaveModifier(_SaveType, 0), 0, ClassDifficulty.GetItemDC(Attacker, _DC), 0);
            Fight.StartSequence(new EncounterSaveMovement(Fight, Attacker, Target, _SaveType, MovementSave, _DistanceFeet), Attacker);

            return "Save against " + _EffectName;
        }

        protected override BaseEffect DoCopy()
        {
            StrikeHitSaveMovementEffect NewEffect = new StrikeHitSaveMovementEffect(Params);

            NewEffect._EffectName = _EffectName;
            NewEffect._SaveType = _SaveType;
            NewEffect._DC = _DC;
            NewEffect._DistanceFeet = _DistanceFeet;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            StrikeHitSaveMovementEffect CopyEffect = (StrikeHitSaveMovementEffect)Copy;

            _EffectName = CopyEffect._EffectName;
            _SaveType = CopyEffect._SaveType;
            _DC = CopyEffect._DC;
            _DistanceFeet = CopyEffect._DistanceFeet;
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
        [DefaultValue("Reflex")]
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
        [DefaultValue(20)]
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

        [Category("Movement")]
        [Description("How far a target that fails is moved, in feet.")]
        [DefaultValue(5)]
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

        #endregion
    }
}
