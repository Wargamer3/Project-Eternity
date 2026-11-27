using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class DestroyBattleCreatureEffect : SorcererStreetEffect
    {
        public enum Targets { Self, Opponent, Both }

        public static string Name = "Sorcerer Street Destroy Battle Creature";

        private Targets _Target;
        private bool _RequiresLivingSelfCreature;
        private bool _RequiresUndamagedOpponent;
        private int _MaximumSelfFinalHP = -1;
        private string _AnimationPath = string.Empty;
        private string _ItemActivationAnimationPath = string.Empty;

        public DestroyBattleCreatureEffect()
            : this(null)
        {
        }

        public DestroyBattleCreatureEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            Target = (Targets)BR.ReadByte();
            RequiresLivingSelfCreature = BR.ReadBoolean();
            RequiresUndamagedOpponent = BR.ReadBoolean();
            MaximumSelfFinalHP = BR.ReadInt32();
            AnimationPath = BR.ReadString();
            ItemActivationAnimationPath = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write((byte)Target);
            BW.Write(RequiresLivingSelfCreature);
            BW.Write(RequiresUndamagedOpponent);
            BW.Write(MaximumSelfFinalHP);
            BW.Write(AnimationPath);
            BW.Write(ItemActivationAnimationPath);
        }

        public override bool CanActivate()
        {
            return MaximumSelfFinalHP >= -1;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            SorcererStreetBattleContext Context = Params.GlobalContext;
            BattleCreatureInfo SelfCreature = LocalContext.SelfCreature;
            BattleCreatureInfo Opponent = LocalContext.OpponentCreature;

            if ((RequiresLivingSelfCreature || Target == Targets.Self) && SelfCreature.FinalHP <= 0 || Target == Targets.Opponent && Opponent.FinalHP <= 0 || MaximumSelfFinalHP != -1
                && SelfCreature.FinalHP > Convert.ToUInt32(MaximumSelfFinalHP) || RequiresUndamagedOpponent && Opponent.AttackDamageReceived > 0)
            {
                return null;
            }

            BattleCreatureInfo Victim = Opponent;
            if (Target == Targets.Self || (Target == Targets.Both && Opponent.FinalHP <= 0))
            {
                Victim = SelfCreature;
            }

            if (Target == Targets.Self || Target == Targets.Both)
            {
                SelfCreature.InstantKill();
            }

            if (Target == Targets.Opponent || Target == Targets.Both)
            {
                Opponent.InstantKill();
            }

            if (Context.ActiveSkillItem != null && !string.IsNullOrEmpty(ItemActivationAnimationPath))
            {
                Context.AbilityPlayback.QueueAnimation(new BattleAbilityAnimation(SelfCreature, ItemActivationAnimationPath, Context.ActiveSkillItem));
            }

            if (!string.IsNullOrEmpty(AnimationPath))
            {
                Context.AbilityPlayback.QueueBattleAnimation(Victim, AnimationPath);
            }

            Params.RemoveDeadBattleCreaturesFromBoard();

            return "Destroyed " + Target;
        }

        protected override BaseEffect DoCopy()
        {
            DestroyBattleCreatureEffect Copy = new DestroyBattleCreatureEffect(Params);
            Copy.DoCopyMembers(this);
            return Copy;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            DestroyBattleCreatureEffect Source = (DestroyBattleCreatureEffect)Copy;

            Target = Source.Target;
            RequiresLivingSelfCreature = Source.RequiresLivingSelfCreature;
            RequiresUndamagedOpponent = Source.RequiresUndamagedOpponent;
            MaximumSelfFinalHP = Source.MaximumSelfFinalHP;
            AnimationPath = Source.AnimationPath;
            ItemActivationAnimationPath = Source.ItemActivationAnimationPath;
        }

        #region Properties

        [Category("Effects")]
        [Description("The combatant or combatants to destroy.")]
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

        [Category("Effects")]
        [Description("Require the creature using the effect to be alive.")]
        [DefaultValue(false)]
        public bool RequiresLivingSelfCreature
        {
            get
            {
                return _RequiresLivingSelfCreature;
            }
            set
            {
                _RequiresLivingSelfCreature = value;
            }
        }

        [Category("Effects")]
        [Description("Require the opponent to have taken no attack damage.")]
        [DefaultValue(false)]
        public bool RequiresUndamagedOpponent
        {
            get
            {
                return _RequiresUndamagedOpponent;
            }
            set
            {
                _RequiresUndamagedOpponent = value;
            }
        }

        [Category("Effects")]
        [Description("The maximum remaining HP of the creature using the effect. Use -1 for no maximum.")]
        [DefaultValue(-1)]
        public int MaximumSelfFinalHP
        {
            get
            {
                return _MaximumSelfFinalHP;
            }
            set
            {
                _MaximumSelfFinalHP = value;
            }
        }

        [Category("Animation")]
        [Description("The animation played when a combatant is destroyed.")]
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
        [Description("The animation that shows the equipped item before the destruction, when an item causes it. Leave empty to play none.")]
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
