using System.IO;
using System;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What a reaction changes in the roll of the save for the creatures it reaches (SaveReaction): a status and a circumstance bonus, the roll made twice keeping
    // the better, the reactor's save modifier used when it is better, as a united defense, and levels added against incapacitation. A fortune reaction keeps
    // other fortune effects off the save. Added at the Before Save moment.
    public sealed class SaveReactionRollEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Save Reaction Roll";

        private int _StatusBonus = 0;
        private int _CircumstanceBonus = 0;
        private bool _RollsTwice = false;
        private bool _LendsModifier = false;
        private int _IncapacitationLevels = 0;
        private bool _Fortune = false;

        public SaveReactionRollEffect()
            : base(Name, false)
        {
        }

        public SaveReactionRollEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _StatusBonus = BR.ReadInt32();
            _CircumstanceBonus = BR.ReadInt32();
            _RollsTwice = BR.ReadBoolean();
            _LendsModifier = BR.ReadBoolean();
            _IncapacitationLevels = BR.ReadInt32();
            _Fortune = BR.ReadBoolean();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_StatusBonus);
            BW.Write(_CircumstanceBonus);
            BW.Write(_RollsTwice);
            BW.Write(_LendsModifier);
            BW.Write(_IncapacitationLevels);
            BW.Write(_Fortune);
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            SaveReaction UsedReaction = Params.SaveContext.UsedReaction;
            UsedReaction.StatusBonus = Math.Max(UsedReaction.StatusBonus, _StatusBonus);
            UsedReaction.CircumstanceBonus = Math.Max(UsedReaction.CircumstanceBonus, _CircumstanceBonus);
            UsedReaction.IncapacitationLevels = Math.Max(UsedReaction.IncapacitationLevels, _IncapacitationLevels);
            UsedReaction.RollsTwice |= _RollsTwice;
            UsedReaction.LendsReactorModifier |= _LendsModifier;
            UsedReaction.IsFortune |= _Fortune;

            return "Save roll";
        }

        // The AI helps the save of a creature that isn't its foe, and lends its modifier only when it is better than the one of an ally the effect targets.
        public override bool PreviewForAI()
        {
            DefensiveSave Save = Params.SaveContext.Save;
            PlayerCharacter Reactor = Params.BattleContext.Self;
            CombatRelations FightRelations = Params.BattleContext.Fight.Relations;
            if (FightRelations.IsHostile(Reactor, Save.Defender))
            {
                return false;
            }

            if (!_LendsModifier)
            {
                return true;
            }

            int ReactorModifier = Reactor.Combat.GetSaveModifier(Save.Save, 0);
            foreach (PlayerCharacter EffectTarget in Save.Effect.ListTarget)
            {
                if (EffectTarget != Reactor && FightRelations.IsAllied(Reactor, EffectTarget) && EffectTarget.Combat.GetSaveModifier(Save.Save, 0) < ReactorModifier)
                {
                    return true;
                }
            }

            return false;
        }

        protected override BaseEffect DoCopy()
        {
            SaveReactionRollEffect NewEffect = new SaveReactionRollEffect(Params);

            NewEffect._StatusBonus = _StatusBonus;
            NewEffect._CircumstanceBonus = _CircumstanceBonus;
            NewEffect._RollsTwice = _RollsTwice;
            NewEffect._LendsModifier = _LendsModifier;
            NewEffect._IncapacitationLevels = _IncapacitationLevels;
            NewEffect._Fortune = _Fortune;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SaveReactionRollEffect CopyEffect = (SaveReactionRollEffect)Copy;

            _StatusBonus = CopyEffect._StatusBonus;
            _CircumstanceBonus = CopyEffect._CircumstanceBonus;
            _RollsTwice = CopyEffect._RollsTwice;
            _LendsModifier = CopyEffect._LendsModifier;
            _IncapacitationLevels = CopyEffect._IncapacitationLevels;
            _Fortune = CopyEffect._Fortune;
        }

        #region Properties

        [Category("Save")]
        [Description("Status bonus to the save.")]
        [DefaultValue(0)]
        public int StatusBonus
        {
            get
            {
                return _StatusBonus;
            }
            set
            {
                _StatusBonus = value;
            }
        }

        [Category("Save")]
        [Description("Circumstance bonus to the save.")]
        [DefaultValue(0)]
        public int CircumstanceBonus
        {
            get
            {
                return _CircumstanceBonus;
            }
            set
            {
                _CircumstanceBonus = value;
            }
        }

        [Category("Save")]
        [Description("The save is rolled twice and the better result kept. This is a fortune effect.")]
        [DefaultValue(false)]
        public bool RollsTwice
        {
            get
            {
                return _RollsTwice;
            }
            set
            {
                _RollsTwice = value;
            }
        }

        [Category("Save")]
        [Description("Each creature reached uses the reactor's save modifier instead of its own when it is better.")]
        [DefaultValue(false)]
        public bool LendsModifier
        {
            get
            {
                return _LendsModifier;
            }
            set
            {
                _LendsModifier = value;
            }
        }

        [Category("Save")]
        [Description("Levels the creatures count as higher against an incapacitation effect.")]
        [DefaultValue(0)]
        public int IncapacitationLevels
        {
            get
            {
                return _IncapacitationLevels;
            }
            set
            {
                _IncapacitationLevels = value;
            }
        }

        [Category("Save")]
        [Description("The reaction is a fortune effect: no other fortune applies to the save, and its reroll can't be one.")]
        [DefaultValue(false)]
        public bool Fortune
        {
            get
            {
                return _Fortune;
            }
            set
            {
                _Fortune = value;
            }
        }

        #endregion
    }
}
