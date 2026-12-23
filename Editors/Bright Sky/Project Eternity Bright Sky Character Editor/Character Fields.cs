using ProjectEternity.Core.Editor;
using ProjectEternity.Editors.BrightSkyControls;
using ProjectEternity.GameScreens.BrightSkyScreen;

namespace ProjectEternity.Editors.BrightSkyCharacterEditor
{
    /// <summary>
    /// The fields of the monster and character editors.
    /// </summary>
    public static class CharacterFields
    {
        /// <summary>
        /// Everything a Dark Cloud monster uses beside its lists. Dark Cloud 2's values go to the page of the other values.
        /// </summary>
        public static FieldPanel CreateMonsterPanel()
        {
            FieldPanel pnlMonster = new FieldPanel(typeof(Monster));
            pnlMonster.StartColumn(350);
            FieldGroup gbGeneral = pnlMonster.AddGroup("General", 96);
            gbGeneral.AddField("Name", nameof(Monster.Name));
            gbGeneral.AddField("Kind", nameof(Monster.Kind));
            gbGeneral.AddField("Family", nameof(Monster.Family));
            gbGeneral.AddFile("Model", nameof(Monster.ModelPath), new ModelFile());
            gbGeneral.AddField("Shadow model", nameof(Monster.ShadowModelName));
            gbGeneral.AddField("Script", nameof(Monster.ScriptPath));

            FieldGroup gbStats = pnlMonster.AddGroup("Stats", 150);
            gbStats.AddField("HP", nameof(Monster.MaximumHP));
            gbStats.AddField("Defense", nameof(Monster.Defense));
            gbStats.AddField("Weapon wear", nameof(Monster.Hardness));
            gbStats.AddField("Status chance %", nameof(Monster.StatusChance));
            gbStats.AddField("Knockback scale", nameof(Monster.KnockbackScale));
            gbStats.AddField("Collision radius", nameof(Monster.CollisionRadius));
            gbStats.AddField("Body height", nameof(Monster.BodyHeight));

            pnlMonster.StartColumn(220);
            FieldGroup gbDamage = pnlMonster.AddGroup("Damage taken %", 120);
            gbDamage.AddField("Toan", nameof(Monster.ToanDamageRate));
            gbDamage.AddField("Xiao", nameof(Monster.XiaoDamageRate));
            gbDamage.AddField("Goro", nameof(Monster.GoroDamageRate));
            gbDamage.AddField("Ruby", nameof(Monster.RubyDamageRate));
            gbDamage.AddField("Ungaga", nameof(Monster.UngagaDamageRate));
            gbDamage.AddField("Osmond", nameof(Monster.OsmondDamageRate));
            gbDamage.AddField("Thrown items", nameof(Monster.ItemDamageRate));

            FieldGroup gbAttributes = pnlMonster.AddGroup("Attributes taken %", 120);
            gbAttributes.AddField("Fire", nameof(Monster.FireRate));
            gbAttributes.AddField("Ice", nameof(Monster.IceRate));
            gbAttributes.AddField("Thunder", nameof(Monster.ThunderRate));
            gbAttributes.AddField("Wind", nameof(Monster.WindRate));
            gbAttributes.AddField("Holy", nameof(Monster.HolyRate));

            pnlMonster.StartColumn(300);
            FieldGroup gbRewards = pnlMonster.AddGroup("Rewards", 110);
            gbRewards.AddField("ABS", nameof(Monster.Abs));
            gbRewards.AddField("Drops something", nameof(Monster.DropsItems));
            gbRewards.AddField("Least money", nameof(Monster.Money));
            gbRewards.AddField("Money chance %", nameof(Monster.MoneyChance));
            gbRewards.AddFile("Rare item", nameof(Monster.RareItem), new RewardFile());
            gbRewards.AddFile("Stolen item", nameof(Monster.StealItem), new RewardFile());
            return pnlMonster;
        }

        public static FieldPanel CreateGeneralPanel()
        {
            FieldPanel pnlGeneral = new FieldPanel(typeof(PlayerCharacter));
            pnlGeneral.StartColumn(390);
            FieldGroup gbGeneral = pnlGeneral.AddGroup("General", 118);
            gbGeneral.AddField("Name", nameof(PlayerCharacter.Name));
            gbGeneral.AddField("Number", nameof(PlayerCharacter.Number));
            gbGeneral.AddLongText("Description", nameof(PlayerCharacter.Description));
            gbGeneral.AddFile("Model", nameof(PlayerCharacter.ModelPath), new ModelFile());
            gbGeneral.AddFile("Starting weapon", nameof(PlayerCharacter.StartingWeaponPath), new ContentFile(EditorHelper.GUIRootPathBrightSkyWeapons, Weapon.ContentPath, Weapon.FileExtension));
            gbGeneral.AddFile("Broken weapon", nameof(PlayerCharacter.BrokenWeaponPath), new ContentFile(EditorHelper.GUIRootPathBrightSkyWeapons, Weapon.ContentPath, Weapon.FileExtension));
            gbGeneral.AddField("Voice set", nameof(PlayerCharacter.VoiceSet));

            FieldGroup gbDamage = pnlGeneral.AddGroup("Damage", 118);
            gbDamage.AddField("Uses the range factor", nameof(PlayerCharacter.UsesRangeFactor));
            gbDamage.AddField("Plays the element sounds", nameof(PlayerCharacter.PlaysElementSounds));
            gbDamage.AddField("Hits wear the weapon", nameof(PlayerCharacter.WearsWeaponOnHit));
            gbDamage.AddField("Halves the monster's defense", nameof(PlayerCharacter.HalvesDefense));

            pnlGeneral.StartColumn(250);
            FieldGroup gbStats = pnlGeneral.AddGroup("Stats", 130);
            gbStats.AddField("HP", nameof(PlayerCharacter.MaximumHP));
            gbStats.AddField("Highest HP", nameof(PlayerCharacter.MaximumHPLimit));
            gbStats.AddField("Water", nameof(PlayerCharacter.MaximumWater));
            gbStats.AddField("Defense", nameof(PlayerCharacter.Defense));
            gbStats.AddFile("Favourite food", nameof(PlayerCharacter.FavouriteFoodPath), new ContentFile(EditorHelper.GUIRootPathBrightSkyItems, Item.ContentPath, Item.FileExtension));

            FieldGroup gbFace = pnlGeneral.AddGroup("Menu face", 100);
            gbFace.AddField("Picture", nameof(PlayerCharacter.FaceSheetPath));
            gbFace.AddField("X", nameof(PlayerCharacter.FaceX));
            gbFace.AddField("Y", nameof(PlayerCharacter.FaceY));

            FieldGroup gbWeaponBox = pnlGeneral.AddGroup("Weapon in the menu box", 130);
            gbWeaponBox.AddField("Turn X", nameof(PlayerCharacter.BoxWeaponTurnX));
            gbWeaponBox.AddField("Turn Y", nameof(PlayerCharacter.BoxWeaponTurnY));
            gbWeaponBox.AddField("Turn Z", nameof(PlayerCharacter.BoxWeaponTurnZ));
            gbWeaponBox.AddField("Shift", nameof(PlayerCharacter.BoxWeaponShift));
            gbWeaponBox.AddField("Scale", nameof(PlayerCharacter.BoxWeaponScale));

            pnlGeneral.StartColumn(250);
            FieldGroup gbMoveSound = pnlGeneral.AddGroup("Sound while moving", 130);
            gbMoveSound.AddField("Sound", nameof(PlayerCharacter.MoveLoopSound));
            gbMoveSound.AddField("Interval", nameof(PlayerCharacter.MoveLoopInterval));
            gbMoveSound.AddField("Ticks", nameof(PlayerCharacter.MoveLoopTicks));
            gbMoveSound.AddField("Voices", nameof(PlayerCharacter.MoveLoopVoiceCount));
            return pnlGeneral;
        }

        public static FieldPanel CreateBodyPanel()
        {
            FieldPanel pnlBody = new FieldPanel(typeof(PlayerCharacter));
            pnlBody.StartColumn(330);
            FieldGroup gbBody = pnlBody.AddGroup("Body", 130);
            gbBody.AddField("Height", nameof(PlayerCharacter.Height));
            gbBody.AddField("Lock-on reach", nameof(PlayerCharacter.LockOnReach));
            gbBody.AddField("Run speed", nameof(PlayerCharacter.RunSpeed));
            gbBody.AddField("Collision mode", nameof(PlayerCharacter.CollisionMode));
            gbBody.AddField("Hovers", nameof(PlayerCharacter.IsHovering));

            FieldGroup gbFrames = pnlBody.AddGroup("Moving frames", 130);
            gbFrames.AddField("Spinning frame", nameof(PlayerCharacter.SpinFrame));
            gbFrames.AddField("Spin step", nameof(PlayerCharacter.SpinStep));
            gbFrames.AddField("Looking frame", nameof(PlayerCharacter.LookFrame));

            pnlBody.StartColumn(330);
            FieldGroup gbShadow = pnlBody.AddGroup("Shadow", 130);
            gbShadow.AddField("Model", nameof(PlayerCharacter.ShadowModelName));
            gbShadow.AddField("Drop", nameof(PlayerCharacter.ShadowDrop));
            return pnlBody;
        }

        public static FieldPanel CreateEyeCameraPanel()
        {
            FieldPanel pnlEyeCamera = new FieldPanel(typeof(PlayerCharacter));
            pnlEyeCamera.StartColumn(330);
            FieldGroup gbEyeCamera = pnlEyeCamera.AddGroup("Eye camera", 130);
            gbEyeCamera.AddField("Has an eye camera", nameof(PlayerCharacter.HasEyeCamera));
            gbEyeCamera.AddField("Attacks from the eye", nameof(PlayerCharacter.AttacksFromEye));
            gbEyeCamera.AddField("Eye drop", nameof(PlayerCharacter.EyeDrop));
            gbEyeCamera.AddField("Shows its hand", nameof(PlayerCharacter.IsHandSeen));
            gbEyeCamera.AddField("Hand model", nameof(PlayerCharacter.HandModelName));
            gbEyeCamera.AddField("Hand drop", nameof(PlayerCharacter.HandDrop));
            gbEyeCamera.AddField("Weapon frame", nameof(PlayerCharacter.HandWeaponFrame));
            return pnlEyeCamera;
        }

        public static FieldPanel CreateAttackPanel()
        {
            FieldPanel pnlAttack = new FieldPanel(typeof(PlayerCharacter));
            pnlAttack.StartColumn(330);
            FieldGroup gbAttack = pnlAttack.AddGroup("Attack", 130);
            gbAttack.AddField("Kind", nameof(PlayerCharacter.AttackKind));
            gbAttack.AddField("Starts", nameof(PlayerCharacter.AttackStart));
            gbAttack.AddField("End keys", nameof(PlayerCharacter.AttackEndKeys));
            gbAttack.AddField("Start sound", nameof(PlayerCharacter.AttackStartSound));

            FieldGroup gbCombo = pnlAttack.AddGroup("Combo", 130);
            gbCombo.AddField("Next hit gauge", nameof(PlayerCharacter.NextHitGauge));
            gbCombo.AddField("Next hit cost", nameof(PlayerCharacter.NextHitCost));
            gbCombo.AddField("Swing cooldown", nameof(PlayerCharacter.SwingCooldown));

            FieldGroup gbGauge = pnlAttack.AddGroup("Gauge", 130);
            gbGauge.AddField("Refill rate", nameof(PlayerCharacter.GaugeRate));

            FieldGroup gbGaugeStop = pnlAttack.AddGroup("Motions stopping the gauge", 130);
            gbGaugeStop.AddNumberList(nameof(PlayerCharacter.ListGaugeStopMotion));

            pnlAttack.StartColumn(330);
            FieldGroup gbCharge = pnlAttack.AddGroup("Charge", 150);
            gbCharge.AddField("Motion", nameof(PlayerCharacter.ChargeMotion));
            gbCharge.AddField("Key", nameof(PlayerCharacter.ChargeKey));
            gbCharge.AddField("Restart cost", nameof(PlayerCharacter.ChargeRestartCost));
            gbCharge.AddField("End keys", nameof(PlayerCharacter.ChargeEndKeys));
            gbCharge.AddField("Last level needs the skill", nameof(PlayerCharacter.LastChargeNeedsSkill));
            gbCharge.AddField("Flash ticks", nameof(PlayerCharacter.ChargeFlashTicks));
            gbCharge.AddField("Flash lead", nameof(PlayerCharacter.ChargeFlashLead));

            FieldGroup gbChargeLevel = pnlAttack.AddGroup("Ticks of each charge level", 130);
            gbChargeLevel.AddNumberList(nameof(PlayerCharacter.ListChargeLevelTicks));

            pnlAttack.StartColumn(300);
            FieldGroup gbChargeSound = pnlAttack.AddGroup("Charge sounds", 130);
            gbChargeSound.AddField("Hold sound", nameof(PlayerCharacter.ChargeHoldSound));
            gbChargeSound.AddField("Loop sound", nameof(PlayerCharacter.ChargeLoopSound));
            gbChargeSound.AddField("Loop ticks", nameof(PlayerCharacter.ChargeLoopTicks));

            FieldGroup gbOrb = pnlAttack.AddGroup("Charge orb", 130);
            gbOrb.AddField("Frame", nameof(PlayerCharacter.ChargeOrbFrame));
            gbOrb.AddField("Effect", nameof(PlayerCharacter.ChargeOrbEffectChoice));
            gbOrb.AddField("Loop phase", nameof(PlayerCharacter.ChargeOrbLoopPhase));
            return pnlAttack;
        }

        public static FieldPanel CreateHitPanel()
        {
            FieldPanel pnlHit = new FieldPanel(typeof(PlayerHit));
            pnlHit.StartColumn(225);
            FieldGroup gbHit = pnlHit.AddGroup("Hit", 125);
            gbHit.AddField("Motion", nameof(PlayerHit.Motion));
            gbHit.AddField("Charge level", nameof(PlayerHit.ChargeLevel));
            gbHit.AddField("First key", nameof(PlayerHit.StartKey));
            gbHit.AddField("Last key", nameof(PlayerHit.EndKey));
            gbHit.AddField("Radius", nameof(PlayerHit.Radius));
            gbHit.AddField("Damage multiplier", nameof(PlayerHit.DamageMultiplier));
            gbHit.AddField("Knockback speed", nameof(PlayerHit.KnockbackSpeed));
            gbHit.AddField("Knockback decay", nameof(PlayerHit.KnockbackDecay));
            gbHit.AddField("Attack number", nameof(PlayerHit.AttackNumber));
            gbHit.AddField("Release wear", nameof(PlayerHit.ReleaseWear));

            FieldGroup gbLunge = pnlHit.AddGroup("Lunge", 125);
            gbLunge.AddField("First key", nameof(PlayerHit.LungeStartKey));
            gbLunge.AddField("Last key", nameof(PlayerHit.LungeEndKey));
            gbLunge.AddField("Power", nameof(PlayerHit.LungePower));
            gbLunge.AddField("Decay", nameof(PlayerHit.LungeDecay));

            pnlHit.StartColumn(215);
            FieldGroup gbTrail = pnlHit.AddGroup("Trail", 115);
            gbTrail.AddField("First key", nameof(PlayerHit.TrailStartKey));
            gbTrail.AddField("Last key", nameof(PlayerHit.TrailEndKey));
            gbTrail.AddField("Hold ticks", nameof(PlayerHit.TrailHoldTicks));
            gbTrail.AddField("Fade", nameof(PlayerHit.TrailFade));
            gbTrail.AddField("Fade out", nameof(PlayerHit.TrailFadeOut));

            FieldGroup gbShake = pnlHit.AddGroup("Camera shake", 115);
            gbShake.AddField("First key", nameof(PlayerHit.ShakeStartKey));
            gbShake.AddField("Last key", nameof(PlayerHit.ShakeEndKey));
            gbShake.AddField("Amount", nameof(PlayerHit.ShakeAmount));
            gbShake.AddField("Decay", nameof(PlayerHit.ShakeDecay));
            gbShake.AddField("Ticks", nameof(PlayerHit.ShakeTicks));
            return pnlHit;
        }

        public static FieldPanel CreateSoundPanel()
        {
            FieldPanel pnlSound = new FieldPanel(typeof(PlayerSoundCue));
            pnlSound.StartColumn(300);
            FieldGroup gbSound = pnlSound.AddGroup("Sound", 110);
            gbSound.AddField("Key", nameof(PlayerSoundCue.Key));
            gbSound.AddField("Sound", nameof(PlayerSoundCue.Sound));
            gbSound.AddField("Kept ticks", nameof(PlayerSoundCue.KeptTicks));
            gbSound.AddField("Voice", nameof(PlayerSoundCue.Voice));
            return pnlSound;
        }

        public static FieldPanel CreateHitFramePanel()
        {
            FieldPanel pnlFrame = new FieldPanel(typeof(ListText));
            pnlFrame.StartColumn(300);
            FieldGroup gbFrame = pnlFrame.AddGroup("Hit frame", 110);
            gbFrame.AddField("Frame", nameof(ListText.Text));
            return pnlFrame;
        }

        public static FieldPanel CreateShotPanel()
        {
            FieldPanel pnlShot = new FieldPanel(typeof(MonsterShot));
            pnlShot.StartColumn(400);
            FieldGroup gbShot = pnlShot.AddGroup("Shot", 110);
            gbShot.AddField("Effect number", nameof(MonsterShot.EffectNumber));
            gbShot.AddFile("Model", nameof(MonsterShot.ModelPath), new ModelFile());
            gbShot.AddField("Stays in place", nameof(MonsterShot.IsStationary));
            gbShot.AddField("Faces its flight", nameof(MonsterShot.FacesFlight));

            FieldGroup gbPhases = pnlShot.AddGroup("Phases: start, flight, hit, end", 110);
            gbPhases.AddNumberArray("Speeds", nameof(MonsterShot.ArraySpeed), MonsterShot.PhaseCount);
            gbPhases.AddNumberArray("Radii", nameof(MonsterShot.ArrayRadius), MonsterShot.PhaseCount);
            gbPhases.AddNumberArray("Motions", nameof(MonsterShot.ArrayMotion), MonsterShot.PhaseCount);
            gbPhases.AddNumberArray("Sounds", nameof(MonsterShot.ArraySound), MonsterShot.PhaseCount);
            gbPhases.AddField("Flight ticks", nameof(MonsterShot.FlightTicks));

            FieldGroup gbHit = pnlShot.AddGroup("Hit", 110);
            gbHit.AddField("Damage", nameof(MonsterShot.Damage));
            gbHit.AddField("Flags", nameof(MonsterShot.HitFlags));
            gbHit.AddField("Kind", nameof(MonsterShot.HitKind));
            gbHit.AddField("Target", nameof(MonsterShot.Target));

            FieldGroup gbBlast = pnlShot.AddGroup("Blast", 110);
            gbBlast.AddField("Explodes at the end", nameof(MonsterShot.ExplodesAtEnd));
            gbBlast.AddField("Scale", nameof(MonsterShot.BlastScale));
            gbBlast.AddField("Damage", nameof(MonsterShot.BlastDamage));
            return pnlShot;
        }

        public static FieldPanel CreateAttachmentPanel()
        {
            FieldPanel pnlAttachment = new FieldPanel(typeof(MonsterAttachment));
            pnlAttachment.StartColumn(400);
            FieldGroup gbAttachment = pnlAttachment.AddGroup("Model", 110);
            gbAttachment.AddFile("Model", nameof(MonsterAttachment.ModelPath), new ModelFile());
            return pnlAttachment;
        }

        public static FieldPanel CreateFootStepPanel()
        {
            FieldPanel pnlFootStep = new FieldPanel(typeof(PlayerFootStep));
            pnlFootStep.StartColumn(300);
            FieldGroup gbFootStep = pnlFootStep.AddGroup("Foot step", 110);
            gbFootStep.AddField("Key", nameof(PlayerFootStep.Frame));
            gbFootStep.AddField("Foot", nameof(PlayerFootStep.Foot));
            gbFootStep.AddField("FOOT line", nameof(PlayerFootStep.IsFootLine));
            return pnlFootStep;
        }

        public static FieldPanel CreateDustKeyPanel()
        {
            FieldPanel pnlDustKey = new FieldPanel(typeof(PlayerDustKey));
            pnlDustKey.StartColumn(300);
            FieldGroup gbDustKey = pnlDustKey.AddGroup("Dust", 110);
            gbDustKey.AddField("First key", nameof(PlayerDustKey.Start));
            gbDustKey.AddField("Last key", nameof(PlayerDustKey.End));
            gbDustKey.AddField("Motion", nameof(PlayerDustKey.Motion));
            gbDustKey.AddField("Least move", nameof(PlayerDustKey.MinimumMove));
            gbDustKey.AddField("A step", nameof(PlayerDustKey.IsStep));
            return pnlDustKey;
        }
    }
}
