using System;
using System.IO;
using System.ComponentModel;
using Microsoft.Xna.Framework.Content;
using ProjectEternity.Core.Item;
using ProjectEternity.GameScreens.AnimationScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ReplaceDefeatedCreatureEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Replace Defeated Creature";
        private string _CreaturePath = string.Empty;
        private string _ItemBattleAnimation = string.Empty;
        private string _BattleAnimation = string.Empty;

        public ReplaceDefeatedCreatureEffect()
            : this(null)
        {
        }

        public ReplaceDefeatedCreatureEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            CreaturePath = BR.ReadString();
            _ItemBattleAnimation = BR.ReadString();
            _BattleAnimation = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(CreaturePath);
            BW.Write(_ItemBattleAnimation);
            BW.Write(_BattleAnimation);
        }

        public override bool CanActivate()
        {
            return true;
        }

        private bool CanReplaceDefeatedCreature(SorcererStreetBattleContext Context, BattleCreatureInfo DefeatedCreature)
        {
            if (!Context.CanUseEndBattleEffects || DefeatedCreature.FinalHP > 0 || DefeatedCreature.DefeatReturnSucceeded || SorcererStreetBattleContext.IsBattleParalyzed(DefeatedCreature))
            {
                return false;
            }

            // The creature is only replaced by one of its current abilities, played once every reward has been given.
            if (!Context.SkillActivation.HasCurrentSkillActivation(DefeatedCreature))
            {
                return false;
            }

            if (!BattleSkillActivation.ActivationHasRequirement(Context.ActiveSkillActivation, ActionPanelBattleLateDefeatPhase.RequirementName))
            {
                return false;
            }

            // The creature's ability and its item's ability each replace it once.
            if (Context.ActiveSkillItem != null)
            {
                return !DefeatedCreature.ItemDefeatTransformResolved;
            }

            return !DefeatedCreature.DefeatTransformResolved;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            SorcererStreetBattleContext Context = Params.GlobalContext;
            BattleCreatureInfo SelfCreature = LocalContext.SelfCreature;
            if (!CanReplaceDefeatedCreature(Context, SelfCreature))
            {
                return null;
            }

            Card ItemWithReplacementAbility = Context.ActiveSkillItem;
            Player CreatureOwner = SelfCreature.Owner;
            SorcererStreetMap Map = Params.Map;
            TerrainSorcererStreet ActiveTerrain = null;
            ContentManager Content = GameScreen.ContentFallback;
            if (Map != null)
            {
                Content = Map.Content;
                if (SelfCreature == Context.DefenderCreature)
                {
                    ActiveTerrain = Context.ActiveTerrain;
                }
                else if (Map.ActiveSpellInvasion != null)
                {
                    ActiveTerrain = Map.ActiveSpellInvasion.Source;
                }
            }
            CreatureCard OriginalCreature = SelfCreature.Creature;
            if (ActiveTerrain != null)
            {
                bool OccupantChanged = ActiveTerrain.DefendingCreature != null && ActiveTerrain.DefendingCreature != OriginalCreature;
                bool OwnerChanged = ActiveTerrain.PlayerOwner != null && ActiveTerrain.PlayerOwner != CreatureOwner;
                if (OccupantChanged || OwnerChanged)
                {
                    return null;
                }
            }

            CreatureCard ReplacementCreature = new CreatureCard(CreaturePath, Content, Params.DicRequirement, Params.DicEffect, Params.DicAutomaticSkillTarget, Params.DicManualSkillTarget);

            ReplacementCreature.ClearAbilities();
            ReplacementCreature.InitBattleBonuses();
            ReplacementCreature.GamePiece.SetPosition(OriginalCreature.GamePiece.Position);
            if (ActiveTerrain != null)
            {
                if (ActiveTerrain.DefendingCreature == OriginalCreature)
                {
                    Map.KillCreature(ActiveTerrain);
                }
                Map.PlaceSpellCreature(ActiveTerrain, CreatureOwner, ReplacementCreature);
            }

            SelfCreature.Creature = ReplacementCreature;
            SelfCreature.LandHP = 0;
            SelfCreature.BonusHP = 0;
            SelfCreature.BonusST = 0;
            if (SelfCreature.Animation != null)
            {
                SimpleAnimation PreviousAnimation = SelfCreature.Animation;
                SelfCreature.Animation = new SimpleAnimation(PreviousAnimation.Name, PreviousAnimation.Path, ReplacementCreature.sprCard)
                {
                    Position = PreviousAnimation.Position,
                    Origin = PreviousAnimation.Origin,
                    Scale = PreviousAnimation.Scale,
                    Angle = PreviousAnimation.Angle,
                    Depth = PreviousAnimation.Depth
                };
                if (PreviousAnimation.ActiveAnimation != null)
                {
                    PreviousAnimation.ActiveAnimation.Unload();
                }
            }

            // The replacement is a new creature, not a temporary transformation to undo at the end of the battle.
            SelfCreature.TemporarilyTransformed = false;
            SelfCreature.OriginalCreature = null;
            SelfCreature.DefeatTransformResolved = true;
            if (ItemWithReplacementAbility != null)
            {
                SelfCreature.ItemDefeatTransformResolved = true;
            }

            if (ItemWithReplacementAbility != null && _ItemBattleAnimation.Length > 0)
            {
                Context.AbilityPlayback.QueueBattleAnimation(SelfCreature, _ItemBattleAnimation, ItemWithReplacementAbility);
            }

            if (_BattleAnimation.Length > 0)
            {
                Context.AbilityPlayback.QueueBattleAnimation(SelfCreature, _BattleAnimation);
            }

            return "Replaced defeated creature";
        }

        protected override BaseEffect DoCopy()
        {
            ReplaceDefeatedCreatureEffect NewEffect = new ReplaceDefeatedCreatureEffect(Params);

            NewEffect._CreaturePath = _CreaturePath;
            NewEffect._ItemBattleAnimation = _ItemBattleAnimation;
            NewEffect._BattleAnimation = _BattleAnimation;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            ReplaceDefeatedCreatureEffect SourceEffect = (ReplaceDefeatedCreatureEffect)Copy;

            _CreaturePath = SourceEffect._CreaturePath;
            _ItemBattleAnimation = SourceEffect._ItemBattleAnimation;
            _BattleAnimation = SourceEffect._BattleAnimation;
        }

        #region Properties

        [Category("Effects")]
        [Description("The path of the creature used as the replacement.")]
        [DefaultValue("")]
        public string CreaturePath
        {
            get
            {
                return _CreaturePath;
            }
            set
            {
                _CreaturePath = value;
            }
        }

        [Category("Animation")]
        [Description("The animation that shows the equipped item when the item grants this replacement. Leave empty to play none.")]
        [DefaultValue("")]
        public string ItemBattleAnimation
        {
            get
            {
                return _ItemBattleAnimation;
            }
            set
            {
                _ItemBattleAnimation = value;
            }
        }

        [Category("Animation")]
        [Description("The animation played on the creature when it is replaced. Leave empty to play none.")]
        [DefaultValue("")]
        public string BattleAnimation
        {
            get
            {
                return _BattleAnimation;
            }
            set
            {
                _BattleAnimation = value;
            }
        }

        #endregion
    }
}
