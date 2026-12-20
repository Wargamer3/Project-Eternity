using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class DestroyCreatureEffect : SorcererStreetEffect
    {
        public enum Targets { Self, Opponent, Source, Both }

        public static string Name = "Sorcerer Street Destroy Creature";
        private const int StatsPerEffectiveness = 10;

        private Targets _Target;
        private string _AnimationPath;
        private string _ItemActivationAnimationPath;

        public DestroyCreatureEffect()
            : base(Name, false)
        {
            _AnimationPath = string.Empty;
            _ItemActivationAnimationPath = string.Empty;
        }

        public DestroyCreatureEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
            _AnimationPath = string.Empty;
            _ItemActivationAnimationPath = string.Empty;
        }

        protected override void Load(BinaryReader BR)
        {
            _Target = (Targets)BR.ReadByte();
            _AnimationPath = BR.ReadString();
            _ItemActivationAnimationPath = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write((byte)_Target);
            BW.Write(_AnimationPath);
            BW.Write(_ItemActivationAnimationPath);
        }

        public override bool CanActivate()
        {
            return true;
        }

        public override bool PreviewForAI()
        {
            AIEffectPreview Preview = Params.AIEffectPreview;
            if (_Target == Targets.Source)
            {
                if (Preview.SpellContext == null)
                {
                    return false;
                }

                TerrainSorcererStreet SourceTerritory = Preview.SpellContext.TerritoryAbility.Terrain;
                Preview.SpellWideEstimates.SetSourceLossGoldEstimate(Math.Max(SourceTerritory.BaseValue, SourceTerritory.CurrentValue));
                return true;
            }

            AIExpectedCreatureState ExpectedCreatureState = Preview.ExpectedCreatureState;
            if (ExpectedCreatureState == null)
            {
                return false;
            }

            if (Preview.SpellContext != null && ExpectedCreatureState.Owner.TeamIndex != Preview.SpellContext.SpellUser.TeamIndex
                && ExpectedCreatureState.ST + ExpectedCreatureState.MaxHP <= (Preview.SpellUserPreferences.SpellEffectiveness + 1) * StatsPerEffectiveness)
            {
                Preview.TargetExcludedByAI = true;
            }

            ExpectedCreatureState.HP = 0;
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            if (_Target == Targets.Source)
            {
                LocalContext.SpellContext.TerritoryAbility.AbilityCreature.SacrificeAfterSpell = true;
                return "Sacrifice Source Creature";
            }

            BattleCreatureInfo SelfCreature = LocalContext.SelfCreature;
            BattleCreatureInfo Opponent = LocalContext.OpponentCreature;
            if ((_Target == Targets.Self && SelfCreature.FinalHP <= 0) || (_Target == Targets.Opponent && Opponent.FinalHP <= 0))
            {
                return null;
            }

            bool OpponentInBattle = Opponent.FinalHP > 0 && !Opponent.DisplacedFromBattle;
            BattleCreatureInfo Victim = Opponent;
            if (_Target == Targets.Self || (_Target == Targets.Both && !OpponentInBattle))
            {
                Victim = SelfCreature;
            }

            if (_Target == Targets.Self || _Target == Targets.Both)
            {
                SelfCreature.InstantKill();
            }

            if (_Target == Targets.Opponent || (_Target == Targets.Both && OpponentInBattle))
            {
                Opponent.InstantKill();
            }

            SorcererStreetBattleContext Context = Params.GlobalContext;
            if (Context.ActiveSkillItem != null && _ItemActivationAnimationPath.Length > 0)
            {
                Context.AbilityPlayback.QueueAnimation(new CreatureAbilityAnimation(SelfCreature, _ItemActivationAnimationPath, Context.ActiveSkillItem));
            }

            if (_AnimationPath.Length > 0)
            {
                Context.AbilityPlayback.QueueAnimation(new CreatureAbilityAnimation(Victim, _AnimationPath));
            }

            Params.RemoveDeadBattleCreaturesFromBoard();
            if (_Target == Targets.Self)
            {
                return "Perish";
            }

            if (_Target == Targets.Both)
            {
                return "Self-destruct";
            }

            return "Death";
        }

        protected override BaseEffect DoCopy()
        {
            DestroyCreatureEffect NewEffect = new DestroyCreatureEffect(Params);
            NewEffect._Target = _Target;
            NewEffect._AnimationPath = _AnimationPath;
            NewEffect._ItemActivationAnimationPath = _ItemActivationAnimationPath;
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            DestroyCreatureEffect SourceEffect = (DestroyCreatureEffect)Copy;
            _Target = SourceEffect._Target;
            _AnimationPath = SourceEffect._AnimationPath;
            _ItemActivationAnimationPath = SourceEffect._ItemActivationAnimationPath;
        }

        #region Properties

        [Category("Effects")]
        [Description("The creature destroyed: Self, Opponent, both battle creatures, or Source, the creature casting the spell, sacrificed after it.")]
        [DefaultValue(Targets.Self)]
        public Targets Target
        {
            get
            {
                return _Target;
            }
            set
            {
                _Target = value;
            }
        }

        [Category("Animation")]
        [Description("The animation played on the destroyed creature, or on the user when both die and the opponent was already dead. Leave empty to play none.")]
        [DefaultValue("")]
        public string AnimationPath
        {
            get
            {
                return _AnimationPath;
            }
            set
            {
                _AnimationPath = value;
            }
        }

        [Category("Animation")]
        [Description("The animation played on the item's holder when an item triggers the destruction. Leave empty to play none.")]
        [DefaultValue("")]
        public string ItemActivationAnimationPath
        {
            get
            {
                return _ItemActivationAnimationPath;
            }
            set
            {
                _ItemActivationAnimationPath = value;
            }
        }

        #endregion
    }
}
