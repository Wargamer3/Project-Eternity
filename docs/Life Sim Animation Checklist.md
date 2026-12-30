# Life Sim Animation Checklist

Last updated: **2026-12-22**. This Markdown file is the working checklist; update it as animation work progresses. The original PDF is retained as the 2026-11-16 audit snapshot.

## Next work

- [x] **Ledges and climbing** (2026-12-27): outside of a fight, a character that jumps to a wall catches what juts out of it, as its model draws it: a beam, a sill, a stone, the edge of a floor. It hangs there, moves along it, goes around corners, gets to the next edge by a leap or with a foot on the one it holds, climbs over the top where it can stand, drops to the one below and lets go. Rocks are climbed hand by hand. A crouched body lowers itself from an edge, and one too low to hang from is climbed at once. The weapon and the shield go on the back. Five new clips (Ledge Step Up, Drop Down, Hang Free Idle, Shimmy Free Left/Right). A climber gets over the eave of a roof and stands on it.
- [x] **Roofs** (2026-12-27): the roofs of houses are as solid as they are drawn. A character walks up and down their slope with its feet on the tiles, lands on them without sliding off, climbs onto them from a wall and lowers itself from the eave. Compared on 23 kinds of buildings and 5 dungeon floors, with and without their roofs: only the tops of the walls, inside of the roofs, can't be stood on anymore. A body that comes up a slope gets over the board of the ridge on its own, up to .4 m high, even where its worn edge is too steep to stand on (StepReach of the character controller); its drawn body follows each such step on a spring (Step Follow.cs), up and down. Against a step it can't get on, it stands still. The view behind a character stays out of the roofs and the floors (Camera Boom.cs, View Cover.cs): it comes closer, and rises over a slope that leaves it too little room. It still goes through the walls, which aren't drawn between it and the character.
- [x] **Jump and fall** (2026-12-27), after the user said they looked missing: the six clips are new and five were added. A jumper swings its arms and goes up with one knee ahead of the other, or in the stride of its run with the leg that was ahead; a fall of more than about two meters beats the air (Free Fall); a hard landing folds to the ground on a hand. Seen in the game's own rendering on two bodies, empty-handed, with a sword and with a shield.
- [x] **Whole body moves** (2026-12-26): 113 clips of rolls, slides, crawling, cover against a tall or a low wall, ledges and wall holds, beams, lunges, leaping strikes and attacks from behind, for each way the hands are held where a weapon matters. They are written by `Tools/Blender/body_motion.py` and the scripts listed in `Tools/Blender/Whole body moves authoring.txt`. The game plays the crawl of a prone body and of one under a low ceiling, the slide into a low passage, the roll of Tumble Through, Take Cover beside a wall, the hold on a wall after a jump, the lunge at a foe beyond the weapon's own reach, the leap made to Strike, and the attack on a foe that looks away and doesn't see the attacker, with what that foe's body does. Seen in the game's own rendering on Vampire Slayer and Forest Girl; not tried in a live game yet.
- [x] **Beams** (2026-12-27): outside of a fight, a character that stands on something at most .5 m wide with a drop of .7 m on both sides keeps its balance on it: a beam, the top of a wall or of a railing, the ridge of a steep roof. It walks or trots along its middle, turns back on one foot, takes the beam that meets it, steps over the boards that stand on a ridge, nearly falls as it lands from a jump, stops before the end, hops off when the player insists, and lowers itself to hang from it. Nothing at floor level is taken for a beam in 23 kinds of buildings and 4 dungeon floors. Twelve new clips (Beam Trot, Beam Turn Left/Right, Beam Idle Right).
- [x] **Hands of a climber** (2026-12-27), after the user's pictures: on an edge with room on its top the palm is against its side and the fingers go over it; the hands turn flat onto the top, around the edge, as the body goes over, and back as it comes down. Seen on four bodies on a beam, and on one on the eave of a roof and on a floor. The body goes over the edge with a knee on it first, then the other foot ahead (Ledge Climb Up and Ledge Lower Down): the first gesture opened the thigh so much that shorts tore.
- [x] **Melee Strikes**: a punch, one-handed thrust and overhead, and two-handed swing, overhead and thrust. Encounters pick the clip from the weapon's group, damage type and hands, and time the damage on its own contact. Native checks passed; visual review remains open. [Preview at normal and quarter speed](../.tools/life-sim-blender/melee-strikes/Melee%20strikes.mp4)
- [x] **Encounter spell casting** (2026-12-22): every spell cast in an encounter plays a Magic Spell Pack motion, picked by `GestureChoice.GetCastGesture` from the spell's defense, area and target (ten since 2026-12-27: a burst is hurled, a line comes out of both hands, an emanation opens the arms, and what covers an area is pushed into place). The effect starts when the spell leaves the hands, the target flinches, and the body eases in and out of each motion. [Movement and casting preview](../.tools/life-sim-blender/movement-and-casting/Movement%20and%20casting.mp4)
- [x] **Movement rework** (2026-12-22), after the user called the walk, run and shield hold janky: walk, run, sprint, strafes, starts and stops rebuilt from the Walking and Running captures at the stride the body really covers in the game; new sword, axe and shield holds, standing, sneaking and vaulting; feet no longer jump on stairs and slopes; the shield stays on guard during casts, strikes and flinches, clear of the knees. 171 native checks passed on Vampire Slayer and Forest Girl; the live game and the user's review remain open.
- [x] Movement speed: the user chose on 2026-12-22 to keep `BaseMoveSpeed` at 30. In body scale, walking is 1.0 m/s, running 1.8 and sprinting 2.5, and the strides in `create_locomotion.py` and `Ground Locomotion.cs` match that.
- [x] **Raise a Shield and combat maneuvers** (2026-12-22): Trip, Shove, Grapple, Disarm, Reposition, Feint, Escape and Stand play their own clip for each way the hands are held, and take effect when it reaches the target. Targets fall, stagger, flinch or struggle in the hold, and a pushed body slides to its new place. A prone creature strikes, shoots, casts and flinches from the ground, and a Strike against one is a stomp or a low chop. The raised shield stays in front of the chest while walking and striking, and a Shield Block shakes the body behind it. A shield also stays on the arm when the other hand is empty. Reposition could never move a target beside its user; it now leads it around. Nine native checks passed on Vampire Slayer and Forest Girl; the live game and the user's review remain open. [Preview at normal and half speed](../.tools/life-sim-blender/combat-maneuvers/Combat%20maneuvers.mp4). [Authoring notes](../Tools/Blender/Combat%20maneuvers%20authoring.txt)
- [x] **Leaps, shots, throws, creature attacks, flight and conditions** (2026-12-22): the jump of an action crouches, stretches over its whole distance and lands. Crossbows, guns and slings aim, shoot and reload, standing or prone; bombs, darts and thrown weapons leave the hand, fly and, when they return, are caught. Jaws bite, claws rake, tails and hooves slam, and heavy unarmed attacks kick. A flying body hovers and leans into its flight. Stunned, frightened, sickened and fatigued creatures stand accordingly. A Strike made inside another action or as a reaction now swings first and hurts at its contact. Checked in the game's renderer on Vampire Slayer and Forest Girl; the live game and the user's review remain open. [Preview](../.tools/life-sim-blender/leaps-shots-conditions/Leaps%20shots%20and%20conditions.mp4). [Authoring notes](../Tools/Blender/Leaps%2C%20shots%2C%20creature%20attacks%20and%20conditions%20authoring.txt)
- [ ] Connect the clips that exist but nothing plays: Dodging Back and Body Block. Knockdown Get Up is replaced by Fall Prone, Prone and Stand Up, and in fights the four condition idles by the Stances.
- [x] **Gun and sling models** (2026-12-22): 36 firearms, 6 slings and bolas and 2 worn launchers are modeled and attached to their base weapon files and to the bestiary strikes that name one. A sling and a bola hang from the hand, swing, and are whirled by Sling Shot; staff slings, the backpack catapult and the loading of slings and long guns have their own clips. See [Gun and sling models](../Tools/Blender/Gun%20and%20sling%20models.txt).
- [x] **Crossbow models and gunfire** (2026-12-23): Hand Crossbow, Heavy Crossbow, Arbalest, the three repeating crossbows, Sukgung, Gauntlet Bow (worn on the forearm) and Backpack Ballista (worn, shot over the head) are modeled and attached to their base weapon files; a creature's crossbow Strike shows the weapon file of the same name. A gun that burns powder has a Muzzle node in its model, and `MuzzleBlast` starts Gun Flash and Gun Smoke there when the shot leaves; air and spring guns have none. The world bursts were drawn 32 times too small: hit sparks, sprint dust and water splashes now show at their own size. See Tools/Blender/Gun and sling models.txt. Not tried in the live game yet.
- [x] **Bow shots** (2026-12-23): the hand takes an arrow behind the shoulder, lays it on the bow and pulls the string, which bends the limbs, standing and from the ground (Bow Draw Motion.cs, Bow String.cs). Tools/Life Sim/split_bow_model.py cuts Shortbow.glb into the parts that move. Arrow.glb was saved fully transparent, so arrows were never seen in flight either; it is opaque now. Not tried in the live game.
- [ ] Still missing: models for siege weapons and for what is worn on the hand (gauntlets, knuckle dusters, Tekko-kagi: the hand looks empty), a bow of its own for each bow, a clip choice per weapon and a weapon group on bestiary strikes (both change a file format).
- [x] Weapon data: the magic weapons, beast guns and siege weapons have their real numbers and runes since 2026-12-23 (304 files, and 6 new ones for the ranged side of the gun swords and of the rapier pistol), so each plays the clip of its group and hands. Left on purpose: 30 templates such as Magic Weapon (+1) and Silver Weapon, which vary by weapon. Siege weapons are plain Strikes by one creature: no crew, area or saving throw.
- [x] Weapon runes: since 2026-12-23 a returning weapon comes back to the hand with the catch of the thrown weapons, and a shifting weapon shows the model and plays the clips of the shape it takes. A Strike of an extending weapon still plays the usual swing, at a target up to 60 or 120 feet away: nothing shows the weapon stretching.
- [x] **Gesture files, part 1 of 5 of taking the choice of the animations out of the code** (2026-12-29): the 59 gestures of the Strikes, shots, spells, maneuvers and bare hands are files of `Content/Life Sim/Gestures` (`.peg`, Gesture Editor): the animation for empty hands, one hand and two hands, where it starts, when the blow lands, when the body is free again, and where a spell leaves it. The game picks the same gesture as before for each of the 977 weapons, the creature strikes and 8,392 of the 8,402 spells and actions, compared one by one (the other 10 are only prepared in a fight). A Grapple or a Reposition with a two-handed weapon, which had no gesture, makes the one-handed one.
- [x] **Weapon techniques, part 2 of 5** (2026-12-29): 37 files of `Content/Life Sim/Weapon Techniques` (`.pewt`, Weapon Technique Editor) say which gesture a kind of weapon makes in each situation, what it shoots, and which hands use it. A weapon (`.pew`), a creature strike (`.pebe`) and the three effects that give an attack can name one; otherwise a weapon is used as its base weapon or its group, and a creature's held weapon as the weapon file with its name. The 977 weapons and 5,953 creature strikes kept their gestures, compared one by one; only Wrecker (Melee) differs, on a target on the ground.
- [x] **Gestures that suit what makes them** (2026-12-29, data only): the creatures use their axes, hammers, clubs and picks as what they are, and the jaws, horns, claws, tails and hooves of creatures, characters, companions and transformations are made with that part of the body: 517 creature strikes, 166 weapon files and 323 attacks that spells and feats give. Quick Jaws and Quick Slam are those of the characters: in an action fight they still chain blows of the fists, as fast as before, until part 4 gives each technique its own chain.
- [x] **Spells, actions and maneuvers, part 3 of 5** (2026-12-29): `Effect Chains/Gestures/Usual Gestures.pesc` says which gesture goes with which form of spell, which healing, which action and which maneuver, one rule per skill, from the most general to the most precise, with conditions that anyone can change in the Effect Chain Editor: the last rule that holds is right, so a rule added at the end wins. `GestureChoice` reads it, then the traits of the character, then the spell itself: the effect "Life Sim Makes Gesture" with "Life Sim Chooses Cast Gesture" gives a spell or an action a gesture of its own, and with "Life Sim Chooses Maneuver Gesture" a trait changes a maneuver. The format of the spells did not change. 8,392 spells and actions kept their gestures, compared one by one (the other 10 are only prepared in a fight).
- [x] **Healing someone on the ground** (2026-12-29): the gesture Heal Fallen, for empty hands, one hand and two hands. The body goes down on a knee and puts its palms over someone who lies within 5 feet: healing spells, first aid, potions, elixirs, 128 in all. Creature bodies do not have the clips and make Heal Ally, as before. Its script is `Tools/Blender/create_fallen_healing.py`.
- [x] **Dungeon chains and arena, part 4 of 5** (2026-12-29): the blows a body chains in an action fight are in the weapon techniques (Chain, in the Weapon Technique Editor): for free hands, one hand and both hands, with others for piercing damage, each blow with its gesture, where it starts, its recovery and its arc. The 977 weapons and 5,953 creature strikes kept their chains, compared one by one, except jaws, tails and hooves, which had those of the fists: they bite, slam and kick, as fast as the fists. A creature without the clip of a blow makes its usual one, and the damage now comes with it. In the same way 187 creature strikes with a tail, a tentacle, a root or a hoof that punched now slam or kick.
- [x] **Blows of the arena** (2026-12-29): each arena weapon strikes the usual way of its technique (the sword swings, the spear thrusts, the hammer and the morning star come down) instead of the same sword swing, and its blow is on the target when the damage is. The Swing seconds of an arena weapon (`.peaw`), which nothing read when the body had an animation, now say how long a swing takes until the next one; the four files have 1.6, the pace the arena had, with the hit halfway. The files had 0.6 for the sword, 0.8 for the spear and the morning star and 1.1 for the hammer, never seen in the game.
- [x] **Arena blows on the move** (2026-12-29): a body that walks, runs or jumps as it strikes keeps the steps of its legs, and its trunk and arms make the blow over them (Blow Over Steps.cs); the chest turns at most 80 degrees from where the legs go. One that stops or starts in the middle goes on with the same blow, except while its weapon comes down. The clip of the blow is read as the character joins the match. No limb goes faster in a change than in the blow itself.
- [x] **The one-handed sword swing lands when its blade does** (2026-12-29): the blade crosses the front of the body at .97 second, and the gesture said 1.08. Its hit comes .11 second sooner in the turns; in an action fight it starts that much earlier in the clip, for the same pace.
- [x] **Preview in the Gesture Editor, part 5 of 5** (2026-12-29): a character makes the gesture in 3D (Gesture Preview.cs), with any body, any weapon and a target that stands 5 feet away or lies on the ground; a gesture of a shot is shown with a weapon that is shot with it. The bar under it (Gesture Timeline.cs) is as long as the animation: a press shows that moment, and Start, Contact and End are dragged or marked with a button where the animation is. It plays at 100, 50, 25 or 10 %, or a frame at a time. In the Effect Chain Editor each rule bears its description in the list, with the whole of it and its first condition in the tooltip.
- [x] **Hands on their weapons** (2026-12-30), after the user's picture of a spear held beside the hand: every weapon file has the offsets of one hand, 11 cm from the wrist to the knuckles, and the fingers were left to the clips. Now the handle lies in the palm of the body that holds it (Handle Hand.cs, asked by WeaponVisual.AttachmentWorld), as deep as it is thick there (Weapon Handle.cs measures each model once), and the four fingers and the thumb close around it (Weapon Grip Motion.cs, after everything that moves the arms). The offsets of a weapon file still count: what differs from the usual place moves it from there. With a melee weapon in two hands, Supporting Hand.cs brings the left hand to the handle in the carry and in every motion of a fight, no lower than the end of the handle, and lets go within a few frames when a clip takes the hand away. A model that was never drawn isn't read for it. 30 to 50 microseconds for each armed body. Seen on 5 bodies with 12 weapons, in the hand, in blows, with a shield, with a weapon in each hand; tests in Life Sim Weapon Grip Tests.cs.
- [x] **Ribs that went in under the arms** (2026-12-30), after the user's picture of Eleanor: the automatic weights gave the sides of the chest to the arms. Tools/Blender/repair_arm_weights.py gives them back to the spine, and says how far they go in: 31 thousandths of the height for Eleanor, 2 after. Run on the 30 bodies above 7; run it on each new body. Loli vampire is left as it is: her cape follows the arms.
- [x] **Chains played in the Weapon Technique Editor** (2026-12-29): a character makes the whole chain of an action fight, with a weapon that has this technique, at the speed of the weapon and with the slice it covers on the ground. The bar (Chain Timeline.cs) shows each blow as long as it takes, with the second it lands: a press shows that moment and the values of the blow. A blow is added, taken away, moved, or made to start at the shown moment. Chain Schedule.cs and Scheduled Blow.cs count the time with the shares of ActionFighter; a test compares them with a fighter that attacks, a frame apart per blow at most.
- [x] **Walk, run and sprint integration pass**: actual-speed playback, shared stride phase, planted feet, acceleration/stopping and wall blocking. Controls: walk by default, Shift to run, Shift+Alt to sprint. Native validation passed; visual review remains open to user feedback.
- [x] **Strafing and backward movement**: six walk/run clips, diagonal blending, camera-facing controls and reversal foot clearance. Native validation passed; preview ready for user review.
- [x] **Turn-in-place and pivots**: left/right step templates, planted support feet, moving reversal braking, and shared overworld/dungeon steering. Native validation passed; preview ready for user review.
- [x] **Standing turnaround**: dedicated left/right half-turn preparation and recovery, smooth heading change, planted steps and interruption on movement or release of camera facing.
- [x] **Jumping and landing base pass**: takeoff, rising, airborne/falling and normal/heavy landing clips, driven by actual velocity and support in overworld and dungeon. The clips were made again on 2026-12-27.
- [x] **Air control**: shared bounded acceleration, light coasting drag, braking/reversal and actual-travel body lean in physics and dungeon movement.
- [x] **Walk, run and sprint starts/stops**: six forward body-transition templates, actual-speed gait/support feet, stronger run/sprint push-off and braking, and interruption by new movement or jumping. Visual review remains open.
- [x] **One-handed melee movement**: right-hand idle/walk/run/sprint/air carries over the shared footwork, starts/stops and landing recovery. Native validation passed; preview ready for user review.
- [x] **Two-handed melee movement**: idle/walk/run/sprint/air carries over the shared body motion, with supporting-hand contact correction for retargeted rigs. Native validation passed. Battle axe is the base grip reference; individual weapon-family fit remains.
- [x] **Sword-and-shield movement**: five left-arm carry templates over approved sword and body motion, heater-shield attachment and automatic selection from HasShield. Visually accepted by the user on 2026-11-18, then called "hilariously bad" on 2026-12-22 and redone: see the movement rework above. Active blocking/parry remain separate.
- [x] **Armed sneaking**: one-handed, two-handed and sword/shield idle, walk, crouch entry and stand-up carries. All six native cases passed on Vampire Slayer and Forest Girl, including directional steps and moving exit. Visually accepted by the user on 2026-11-18.
- [x] **Armed vaulting and climbing**: one-handed, two-handed and sword/shield walking carries plus stow/retrieve handling for running vaults and high mantles. All twelve native traversal cases passed; accepted by the user on 2026-11-18.
- [x] **Hand-supported fence vaults**: standing/walking and running entries use a fixed right-hand plant, sideways leg sweep and stepped landing. All 13 native equipment/rig cases and 31 physics/regression cases pass, including rail support, foot clearance and retargeted landing corrections. Preview ready for user review.
- [x] **Left/right fence vaults**: mirrored left-hand support, automatic approach-side selection, opposite-side fallback, fence-relative hand placement and diagonal landing. All 56 targeted checks passed, including equipped characters and Forest Girl; visually accepted by the user on 2026-11-18.
- [ ] Other off-hand and left-hand movement and weapon-family fit checks. Separate lateral/backward start/stop templates and directional air poses remain.
- [x] **Stairs and uneven ground base pass**: shared walk/run/sprint ascent and descent, anticipatory swing clearance, sole alignment and pelvis support across different foot heights. Physical treads, terrain meshes and virtual building/dungeon ramps are connected. Native validation passed; visually accepted by the user on 2026-11-18.
- [x] **Stair reference refinement**: support-foot weight transfer, restrained body lean, forefoot push-off and earlier swing placement on descent, informed by the supplied Flora stair footage. Shared runtime adaptation on both character rigs; visual review remains open.
- [x] **Running wall-brace base pass**: fixed palm contact, approach-side selection, braking, torso compression and release when moving away or losing the wall. Connected in physics and dungeon movement; unarmed and a one-handed weapon with a free off-hand. Native validation passed; preview ready for user review.
- [x] **Wall runs and wall jumps.** Left, right and upward runs plant the shoe soles against the wall. Press jump near the opposite wall to plant a foot, push off and turn into the return jump. [Wall runs and slow-motion push-off](../.tools/life-sim-blender/wall-run/Wall%20plants%20and%20push-offs.mp4)
- [x] **Wall brace with full hands** (2026-12-28): a runner meets a wall with the face of its shield, with the hand that lets go of a weapon held by both, or with a forearm when it has a weapon in each hand (Wall Support.cs). At any time, a weapon tilts up and a shield turns aside just enough to stay out of a wall the body faces (Wall Clearance.cs). `Tools/Blender/Wall brace integration.txt`.
- [x] **Wall run into ledge catch and mantle.** An upward run can catch a reachable lip with both hands, settle into a brief hang and pull up onto a clear platform. Use the higher ledge at station 4. [Runtime preview](../.tools/life-sim-blender/wall-catch/Wall%20run%20to%20mantle.mp4)
- [x] **Two-handed area casting base motion**: ground-directed Release and Recover, shared preparation/channel handoff, and a documented 0.50s release cue. Gameplay hookup remains below.
- [x] **Self-healing base set**: Prepare, Channel, Release, Recover, Cancel and Interrupted; chest-facing right palm and lower supporting left palm.
- [x] **Ally-healing base set**: Prepare, Channel, Release, Recover, Cancel and Interrupted; directed right palm and lower supporting hand. Standing recipient preview; gameplay hookup remains pending.
- [ ] Healing of a creature on the ground, and additional buff gestures where shared casting does not fit.
- [x] **Spell gestures** (2026-12-27): Heal Ally, Heal Self, Sustain Spell and Counterspell, each for the three ways the hands are held, with the magic of the spell in the hands. `Tools/Blender/Spell gestures authoring.txt` has their seconds.
- [x] **Sitting and lying on the ground** (2026-12-28): outside of a fight, T sits a character on the ground, lays it on its back the second time and sits it up the third (on a pad, the left shoulder with the right stick pushed in). It gets up to move, jump or crouch, when it is hit, when a fight starts and when it has something to do. Its weapon lies under its hand and its shield stays on its arm. Each body lies at the height of its own back (Back Depth.cs), along the slope of the ground (Ground Tilt.cs), and the sand keeps its print. 21 clips (`Tools/Blender/create_resting.py`).
- [x] **Weapon models** (2026-12-28): 157 more weapons have their own model, 4 of them beast guns; 172 `.pew` files name one, and 154 magic, large and precious weapons show the one of their base weapon (Weapon Group Look.cs). Chains, whips and swords made of pieces bend: they hang, drag on the ground, slide on the trunk and the legs, and a Strike sends them to its target (Weapon Tail.cs, Weapon Chain Motion.cs, Body Capsule.cs). A leg that touches a chain gives it no speed, and it settles fast unless it strikes: without that, a run kicked its end up at every step. Chakrams, boomerangs and other round weapons spin flat; a blowgun goes to the lips and an atlatl throws its dart (`Blowgun Shot`, `Spear Thrower Shot`). Checked with Life Sim Weapon Model Tests.cs and in the live game, in a fight and while running. See `Tools/Blender/Weapon models.txt`.
- [x] **Creature gestures and blows** (2026-12-27): the 261 bodies of `Tools/Life Sim/Creature Bodies` have a gesture for each thing a creature does: cast (six kinds), throw, shoot, help, heal itself, cry, gather and hold a spell, lose it, sustain it and stop one; and new blows: claw, bite, slam, thrust, shove and grab, with a step ahead for those on two legs. `rig.py` names the arms, wings, tail and mouth of each body, by eye, and `gestures.py` moves them. The magic is in the hands, or at the mouth of a body without hands (nodes RightHand Palm, LeftHand Palm and Mouth), and a breath starts there. Their feet follow their legs, and tails and cloaks stay out of the ground when they walk.
- [x] **Phased casting** (2026-12-27): in a turn-based fight, a spell a reaction can answer is gathered (Spell Prepare), held as long as the choice takes (Spell Hold), then cast, or it bursts in the hands when it is wasted, disrupted or counteracted (Spell Interrupted). The older Prepare, Channel, Release, Recover, Cancel and Interrupted sets are not played.

Base movement is the current priority at the user's request. Creature/low-target healing and defensive magic remain queued behind movement. Integration is tracked independently.

## How to maintain this file

- **Base ready** means the named base motion is authored or implemented. It does not mean every rig, variation or gameplay path is finished.
- **Partial** means some of the row is covered. Keep the remaining motions explicit.
- **Existing** means an older clip/fallback is available; it still needs the indicated review or replacement.
- **Planned** means no dedicated base motion was verified in this migration. Conditional work remains conditional.
- Gameplay status is separate: **Connected**, **Pending**, or **Needs verification**, with qualifications where only part is connected.
- Checked boxes in the source inventory mean **the FBX exists in content source**, not visual approval or gameplay completion. Add new files there and update their requirement row.
- When finishing a set, record its clips, editable source/authoring notes, preview/test evidence, deployment and remaining integration work. Keep unresolved user feedback visible.
- Do not mark a whole category finished because one base clip is accepted. The RPG design calls for at least three action/reaction variations per character, distinct movement styles and character-specific criticals.

## Current evidence and limits

- **Wall runs and jump-offs.** Native captures show Vampire Slayer and Forest Girl on opposite wall sides, plus an upward run and backward push-off. Controller checks cover a wall ending, repeated input at one face, a second kick from the opposite wall in a dungeon, landing, ceiling collision and the existing grounded brace. Use station 6 to test. Equipped poses and target-PC frame times still need review. [Runtime preview](../.tools/life-sim-blender/wall-run/Wall%20runs%20and%20jump-offs.mp4)

- **Stair descent clearance correction**: ascent and descent now use separate swing clearance. Downward steps replace the larger clip/terrain lift with a small toe arc, increasing modestly at sprint speed; extra riser lift only applies uphill. Ten distinct terrain/course cases pass across `stair-descent-clearance.trx` and the final five-case `stair-descent-gaits.trx` run. Identical walking captures show unchanged ascent ankle positions and up to 3.1/3.3 units less descent lift on Vampire Slayer/Forest Girl. Maximum pelvis movement is now 1.82/2.89 units per tick, within the existing bounds; Forest Girl's deep compression on the steeper descent remains a separate visual issue. Debug/Release builds passed and the tested Debug DLL matches deployment. The [stair preview](../.tools/life-sim-blender/stair-reference/Stair%20weight%20transfer.mp4) and [validation record](../.tools/stair-reference-validation.json) now contain this correction; visual review remains open.
- **Stair reference refinement**: 20 distinct targeted cases pass across the shared-movement regression run and final terrain/course run on 2026-11-19. The final ten-case run checks the current stair implementation, including walk/run/sprint, rough terrain, building/dungeon support and both saved-course rigs. Added support-weighted pelvis motion, forefoot push-off, restrained lean and gait-dependent swing placement. Maximum per-frame pelvis movement on the saved walking lanes fell from about 3.1 to 1.2 units for Vampire Slayer and 3.9 to 1.8 for Forest Girl. Debug/Release builds passed with existing warnings; the tested Debug assembly matches deployment. [Native reference-pass preview](../.tools/life-sim-blender/stair-reference/Stair%20weight%20transfer.mp4). [Integration notes](../Tools/Blender/Stair%20reference%20integration.txt). [Validation record](../.tools/stair-reference-validation.json). Forest Girl still compresses deeply on the steeper descent; visual review remains open. Sole/toe checks do not cover every shoe vertex, side/backward stair choreography or target-PC performance.
- **Movement and parkour test world**: a separate saved `Test Map/Overworld` course now covers locomotion, three stair profiles, standing/running and left/right fence vaults, low vaults, two high ledges, jump gaps/drops, wall bracing, slopes, rough ground across a chunk seam, and swimming. Includes a numbered overview, native geometry capture, reproducible builder, and a launcher pending the map-selection menu. [Course guide](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Worlds/Test%20Map/README.md). This is test infrastructure, not completion of pending movement features or visual approval of every animation.

- Content source contains **249 FBX clips**. This is a file count, not a requirement completion count.
- **Running wall brace**: 14 distinct targeted cases passed across the final regression and sword/cooldown runs on 2026-11-18. Native captures cover frontal sprint impact, an angled run using the left hand, Forest Girl at another heading, the public dungeon movement path at 30Hz, and a sword with off-hand contact. Checks cover palm support, upright fingers, fixed anchors, joint continuity, release, no repeated impacts, low obstacles, wall removal and slow/glancing/airborne exclusions. The sword eases upright during contact and blade samples remain outside the wall. Existing wall-blocking locomotion, starts/stops, turning, jumping, sprint stair traversal and fence vaulting also passed. Debug/Release builds passed with existing warnings; the tested Debug DLL matches deployment. [Native wall-brace preview](../.tools/life-sim-blender/wall-brace/Running%20wall%20brace.mp4). [Runtime integration notes](../Tools/Blender/Wall%20brace%20integration.txt). [Validation record](../.tools/wall-brace-validation.json). No new FBX clips were needed. Shield/two-handed variants, dungeon furniture/door-specific contacts, broader wall/weapon/rig fit and target-PC profiling remain; visual review is open.
- **Stairs and uneven ground**: 18 targeted cases passed across the final terrain/regression and handoff runs on 2026-11-18. Native captures cover walk/run ascent and descent, sprinting on shorter treads with a landing stop/restart, Forest Girl, and a mesh with longitudinal and cross slopes. The public dungeon movement path passed at 30Hz; physical treads/mesh normals and virtual building-ramp support were checked separately. Existing gait/wall blocking, starts/stops, turning, jumping, fence vaulting, step/seam collision and foot-solver checks also passed. Debug/Release builds passed with six existing warnings; the tested Debug DLL matches deployment. Fixed turn-to-walk anchor initialization and unreachable-ground/vertical-teleport handling exposed by the regressions. [Native stair and uneven-ground preview](../.tools/life-sim-blender/terrain-movement/Stairs%20and%20uneven%20ground.mp4). [Runtime integration notes](../Tools/Blender/Terrain%20movement%20integration.txt). [Validation record](../.tools/terrain-movement-validation.json). No new FBX clips were required. Broader tread dimensions, side/backward stair approaches, equipped-rig fit and target-PC profiling remain; visual review is open.
- **Left/right fence vaults**: added Side Vault Left Hand and automatic support-side selection for angled approaches, with opposite-side fallback when space or hand support is missing. Actual rail geometry supplies the hand anchors and foot-clearance plane; diagonal travel is supported up to about 45 degrees off normal. The selected side stays fixed during traversal. Delayed foot-clearance correction avoids lifting/dropping the approach foot before takeoff. All **56 distinct targeted checks pass**: 40 physics/regression, 13 angled/fallback native equipment/rig cases and 3 original head-on entries. Debug/Release builds passed with six existing warnings each; all 249 clips match both deployments by SHA-256. [Left/right native preview](../.tools/life-sim-blender/fence-vault-sides/Fence%20vault%20-%20left%20and%20right.mp4). [Authoring notes](../Tools/Blender/Fence%20vault%20sides%20authoring.txt). Per-case evidence: `.tools/fence-vault-sides-validation.json`. Visually accepted by the user on 2026-11-18; wide-obstacle vault selection is unchanged.
- **Fence traversal clarification**: the user requested hand-supported parkour vaults, not airborne fence jumps. Runtime now selects the approved Side Vault motion for standing/walking and running approaches, with different pace, a right-hand rail anchor and existing stow/retrieve handling. [Native fence-vault preview](../.tools/life-sim-blender/fence-vault/Fence%20vault%20-%20standing%20walking%20and%20running.mp4). [Integration notes](../Tools/Blender/Fence%20vault%20integration.txt). All **44 distinct targeted cases pass** (13 native equipment/rig and 31 physics/regression). Both builds passed and all 248 deployed clips match source. Final per-case evidence: `.tools/fence-vault-validation.json`. Visual acceptance remains pending.
- Earlier Fence Jump, Fence Leap and Running Fence Leap sources remain in the inventory, but are superseded for fence traversal by the hand-supported vault requested by the user. Their historical test evidence remains in `.tools/fence-jump-validation.json` and `.tools/fence-leap-validation.json`; those results do not validate the current fence-vault path.
- Armed traversal: nine new clips keep equipment in hand for walking step-overs and stow/retrieve it for running vaults and high climbs. Preserved the approved body motion, support hands and mantle feet. Added carry entry/exit blending, scaled body attachments, and recovery from interruptions or equipment removal. All twelve native equipment/traversal cases passed, including Forest Girl mantles. Debug and Release builds passed; all 245 deployed clips match source. [Native three-version preview](../.tools/life-sim-blender/armed-traversal/Armed%20vaulting%20and%20climbing%20-%20three%20versions.mp4). [Authoring and integration notes](../Tools/Blender/Armed%20traversal%20authoring.txt). Reference fits are the arming sword, battle axe and heater shield. Visual review remains open.
- Final armed-traversal regression/refit pass: **28 cases passed**, covering unarmed contacts, cancellation, unequipping/incapacitation, existing standing carries, physics traversal and the lowered shield fit. Combined with the twelve native cases: **36 distinct passing cases** (four shield cases rerun). Evidence: `armed-traversal-native.trx`, `armed-traversal-regression.trx` and `.tools/armed-traversal-validation.json`.
- Armed-sneaking regression pass: all seven existing unarmed sneak cases and all three standing weapon-carry reference cases passed after the moving-exit correction. Together with the six armed-sneak cases, **16 targeted cases passed**. Evidence: `armed-sneak-complete.trx` and `armed-sneak-regression.trx`.
- Armed sneaking: twelve arm-carry clips cover one-handed, two-handed and sword/shield idle, walk, enter and exit. Shared sneak body motion and planted feet remain in control; standing carry sampling is skipped once crouch ownership is complete. Fixed moving exit to hand the feet to their current walking positions and rotations. All six native equipment/rig cases passed, covering 60Hz physics and the rotated 30Hz dungeon path, directional steps, both exit styles, grip/finger contact, wrists, elbow height, shield straps, equipment clearance, body/free-arm ownership and attack/reaction handoff. Debug/Release builds passed, with all 236 source clips matching deployment. [Three-version native preview](../.tools/life-sim-blender/armed-sneaking/Armed%20sneaking%20-%20three%20versions.mp4). [Authoring and integration notes](../Tools/Blender/Armed%20sneaking%20authoring.txt). Arming sword, battle axe and heater shield are the reference fits; other weapon families remain. Armed traversal is covered above. The user accepted the armed-sneak preview on 2026-11-18.
- Shield contact correction: attachment now uses the visible leather hand strap instead of the empty model origin, with the forearm inside its retaining loop. Adjusted left-arm spacing to clear the raised knee during the dungeon stop. All three native shield movement cases passed with mesh-based grip and forearm-loop checks; Debug/Release builds and deployment hashes passed. [Corrected grip close-up](../.tools/life-sim-blender/sword-shield-locomotion/runtime-80/grip-closeup.png) and [updated movement preview](../.tools/life-sim-blender/sword-shield-locomotion/Shield%20grip%20contact.mp4).
- **Debug and Release**: all 249 source FBXs match their deployed copies by SHA-256 on 2026-11-18.
- This migration inspected source files, authoring notes and selected gameplay paths; it did **not** rerun all animation tests or re-review every clip.
- Sword-and-shield movement: five shield-side carry clips are connected over the approved sword/body movement, with a closer carry and bent elbow. The normal equipment renderer attaches the heater shield to LeftHand when HasShield and a visible right-hand one-handed melee weapon are present. All 12 targeted movement/content/attachment/dungeon-combat checks passed; after the final closer-carry adjustment, all three shield movement cases passed again (Vampire Slayer, Forest Girl and rotated 30Hz dungeon). Checks cover grip/fingers, wrist/elbow limits, face direction, torso/head/thigh and sword clearance, starts/stops, jumping/landing, removal, two-handed suppression, right-arm/lower-body preservation and attack/reaction ownership. Debug/Release builds passed; all 224 source clips plus the shield model/profile match deployment. [Two-angle sword-and-shield movement preview](../.tools/life-sim-blender/sword-shield-locomotion/Sword%20and%20shield%20movement.mp4). [Authoring and integration notes](../Tools/Blender/Sword%20and%20shield%20locomotion%20authoring.txt). Active blocking/parry/recoil, shield-specific attacks and traversal, other shield fits and target-PC profiling remain; visual review is open.
- Sword cutting-edge correction: rotated the attachment 90 degrees around the blade axis, preserving the approved hand/body animation. The source Arming Sword.grip.json stores the corrected WeaponVisual configuration; Weapons/Sword.pew uses it with its previous gameplay bytes preserved. Both deploy to Debug and Release. All three native one-handed movement cases passed with blade-face-normal checks (in addition to shaft direction, contact and wrist checks); the actual equipped Sword content-loading check also passed. Debug/Release builds passed, and all 219 clips plus the grip JSON and Sword item match both deployments by SHA-256. [Cutting-edge alignment preview](../.tools/life-sim-blender/one-handed-locomotion/Sword%20cutting-edge%20alignment.mp4). This corrects the cutting plane that the previous tip-facing check missed.
- Sword facing and two-handed movement: the one-handed shaft now points forward with a lower grip and neutral wrist. Added five two-handed carry clips plus a supporting-arm contact correction that preserves segment lengths and eases wrist bend on retargeted rigs. All 12 final targeted cases passed: six native movement cases (one/two-handed on Vampire Slayer, Forest Girl and the rotated 30Hz dungeon path), shared weapon attachment/rendering, two dungeon melee cases and three casting cases. Movement checks cover both grip contacts, finger closure, forward weapon facing, wrist/elbow limits, blade clearance, starts/stops, jumps/landings, lower-body ownership and reactions while airborne. Debug/Release builds passed; all 219 source clips match deployment. [Corrected sword followed by two-handed axe preview](../.tools/life-sim-blender/two-handed-locomotion/Sword%20and%20two-handed%20movement.mp4). [Two-handed authoring/contact notes](../Tools/Blender/Two%20handed%20locomotion%20authoring.txt). The battle axe is the two-handed grip reference; individual sword/polearm fits, shield/off-hand and left-hand variants, dedicated armed sneak/traversal and target-PC profiling remain. Visual review is open.
- One-handed melee movement: five right-arm carry templates are connected over the existing body/gait, starts/stops, turns and jump/landing poses. Nine targeted native movement, shared weapon-renderer and dungeon melee/casting cases passed; the final three native movement cases also passed after adding airborne-reaction ownership coverage. Native movement covers Vampire Slayer, Forest Girl and the rotated 30Hz dungeon path, checking the arming-sword grip, finger closure, wrist/elbow limits, blade clearance, gait transitions, lower-body/free-arm preservation and equipment removal. Debug/Release builds passed; all 214 source clips match deployment. [Native one-handed movement preview](../.tools/life-sim-blender/one-handed-locomotion/One-handed%20movement.mp4). [Authoring and runtime mask notes](../Tools/Blender/One%20handed%20locomotion%20authoring.txt). Other grip families, dedicated armed sneak/traversal, additional weapon shapes and target-PC profiling remain; visual review is open.
- Forward starts/stops: six body templates are connected over the distance-driven gait, with increasing push-off, knee compression and braking from walk to sprint. Native start/stop cases passed on Vampire Slayer, Forest Girl and the 30Hz dungeon path at another heading. They cover all six selections, restarting during braking, jumping out of a transition, continuing after landing without replaying a start, floor clearance and joint continuity. The 17-case gait/turn/turnaround/wall/mantle regression run passed; the final four start/stop and sneak-handoff checks also passed (20 distinct cases across the runs). Debug/Release builds passed, and all 209 source clips match deployment. [Native walk, run and sprint start/stop preview](../.tools/life-sim-blender/starts-stops/Walk%20run%20sprint%20starts%20and%20stops.mp4). [Authoring and runtime mask notes](../Tools/Blender/Starts%20and%20stops%20authoring.txt). Lateral/backward and armed variants, uneven terrain and target-PC profiling remain; visual review is open.
- Jumping and landing: 41 jump/controller/locomotion checks passed on 2026-11-18. Native cases cover Vampire Slayer and Forest Girl at 60Hz, plus the dungeon's public movement path at 30Hz and another heading. Checked supported takeoff, repeated requests, ceiling hits, ledge falls, shallow water, interrupted preparation, standing/running jumps, heavier drops, joint continuity and return to ground. Normal jump height remains about 36–37 map units with the existing launch speed/gravity. Debug/Release builds passed; all 203 source clips match deployment. [Native standing jump, running jump and higher-drop preview](../.tools/life-sim-blender/jumping/Jumping%20and%20landing.mp4). Armed/style/directional air variants, uneven-ground review and target-PC profiling remain. Visual review remains open.
- Jump handoffs: all six swimming and five dungeon combat playback checks passed. Traversal checks exposed a brief false falling pose while the collision body settled through its clearance after a high climb; a bounded grounded-contact grace fixes that handoff without delaying explicit takeoff. All 14 jump/traversal cases then passed, including both mantle heights and both rigs. Across the final runs, 58 distinct targeted cases passed; the original continuity limits were retained.
- Airborne directional lean: measured travel relative to facing adds up to 12 degrees forward or 9 degrees backward around the pelvis, with eased onset and a 0.12-second landing fade. All ten jump cases passed, including new backward-jump cases on Vampire Slayer and Forest Girl, 30/60Hz and a rotated dungeon heading. Native checks compare the posed torso angle with the neutral imported rise pose and retain joint-continuity/ground-contact limits. Debug/Release builds passed. [Forward/backward side-view preview](../.tools/life-sim-blender/jump-lean/Forward%20and%20backward%20air%20lean.mp4).
- Air control: replaced the input-call-based physics nudge and dungeon ground acceleration with shared horizontal acceleration capped at 3.5 times base speed per second. Released input coasts with light drag; countersteering brakes before reversing, and gait changes adjust the target speed. Physics applies control once per simulation step. All 42 targeted jump, air-control, movement and swimming checks passed; this includes repeated input calls, diagonal speed bounds, wall collision, 30/60/120Hz kinematic response, and native midair reversal/lean/landing at two headings and update rates. Debug/Release builds passed. [Native release-and-reverse preview](../.tools/life-sim-blender/air-control/Air%20control%20reversal.mp4). Jump velocity and gravity remain unchanged; target-PC performance is not covered by these tests.
- The latest sand pass passed four animation/contact cases after the final pose adjustment. Earlier in that pass, nine body-contact/sole cases passed. Debug and Release builds passed. These results do not validate unrelated sets.
- Most later interaction/emote/combat sets have authoring notes and dedicated test sources. Test existence alone is not a fresh passing result.
- Two-handed area casting: both native playback/render cases passed on 2026-11-18 (two headings/body scales); Debug and Release builds passed. Checked handoffs, loop wrap, feet, joint limits, hand clearance and downward release. [Front/side preview](../.tools/life-sim-blender/cast-two-handed-area/Two-handed%20area%20casting.mp4).
- Self healing: all four native cases passed on 2026-11-18 (complete at two headings/body scales, cancel and interrupted). Debug/Release builds passed. Checked handoffs, loop wrap, feet, joint limits, hand clearance and palm direction. [Front/side preview](../.tools/life-sim-blender/heal-self/Self%20healing.mp4).
- Ally healing: all four native cases passed on 2026-11-18 (complete at two headings/body scales, cancel and interrupted), with Forest Girl as recipient. Debug/Release builds passed. Checked palm aim toward the recipient, non-contact spacing, release reach, handoffs, loop wrap, feet and joint limits. [Two-angle preview](../.tools/life-sim-blender/heal-ally/Ally%20healing.mp4).
- Locomotion: six focused checks passed on 2026-11-18: keyboard gait priorities, physical movement, kinematic diagonal movement, wall blocking, 30Hz updates and Forest Girl at another heading. Also passed all 16 controller/path-following checks and seven native sneaking checks after fixing the standing handoff. Debug/Release builds passed; all 185 source clips match deployment. [Native walk/run/sprint/stop preview with cape physics](../.tools/life-sim-blender/locomotion/Walk%20run%20sprint.mp4). Steady planted-foot drift was below 0.001 map units per update on flat ground; Forest Girl's initial settling step reached 0.242 units. This does not validate sharp pivots, uneven terrain or full-game performance on the target PC.
- Directional locomotion: all 37 targeted checks passed on 2026-11-18, covering directional and forward playback, camera controls, path following and the sneak-to-stand handoff. Three directional cases cover Vampire Slayer, Forest Girl, physical movement and a 30Hz kinematic path at a 90-degree heading. Checks include facing, diagonal blends, reversals, stopping, planted-foot drift and lateral ankle separation. The final forward sprint limit and camera controls also passed 12 focused checks. Debug/Release builds passed. [Native strafe/backward preview](../.tools/life-sim-blender/locomotion/Strafing%20and%20backward%20movement.mp4). That pass did not cover turns, sharp pivots, uneven terrain or target-PC performance.
- Turning and pivots: four templates and adaptive foot placement are connected in overworld, tiled-map and dungeon pose paths. The final four native checks passed on 2026-11-18: physical Vampire Slayer, a 30Hz kinematic path at another heading, Forest Girl, and the sneak-to-stand handoff. Also passed 44 controller/gait/dungeon regression checks during this pass. Checked heading rate, root stability, support position/orientation, joint continuity, starting during a turn, running reversals, speed recovery and return to idle. Stationary support drift stayed below 0.001 map units for Vampire Slayer and 0.018 for Forest Girl. Debug/Release builds passed; all 195 clips match deployment. [Native turn/pivot preview with cape physics](../.tools/life-sim-blender/turning/Turning%20and%20pivots.mp4). [Authoring notes](../Tools/Blender/Turning%20authoring.txt). Uneven terrain, armed variants and target-PC frame times remain unverified.
- Standing turnaround: left/right 1.4-second half-turn templates are connected for settled heading requests beyond 150 degrees. The head/chest anticipate before the smooth heading change; adaptive planted steps support the motion. Moving input and releasing camera facing interrupt it. Three native cases passed on 2026-11-18 (60Hz physics, 30Hz kinematic at another heading, Forest Girl), covering both directions, root stability, support drift, joint continuity, walk-out, camera release and airborne reset. The existing turn/pivot, camera and dungeon-facing checks also passed: 18 targeted cases across the final runs. Support drift stayed below 0.001 map units for Vampire Slayer and 0.010 for Forest Girl. Debug/Release builds passed; all 197 source clips match deployment. [Native turnaround preview](../.tools/life-sim-blender/turnaround/Turn%20around.mp4). [Authoring notes](../Tools/Blender/Turnaround%20authoring.txt). Visual review remains open.
- **Woodcutting remains a quality revisit** despite its files existing: the last review stopped after problems with arms, wrist rotation and the strength/continuity of the swing.
- Character texture cleanup was abandoned; do not mark the experimental skin/eye edits as accepted or deployed.

## Requirements

All **85 original requirement rows** are preserved below. Current progress replaces the PDF's stale status counts; no aggregate completion percentage is inferred.

### Shared movement and traversal

| Requirement | Base motion | Gameplay | Coverage and remaining work |
| --- | --- | --- | --- |
| Relaxed idle | Existing | Existing selection | Idle.fbx is in source and both builds; Forest Girl also embeds 01 Idle. Check clearance across supported rigs. Additional authored idles are listed below; automatic selection is separate. |
| Forward walk | Base ready | Connected | Locomotion Walk follows actual distance with planted support feet. Walk Start/Stop add authored weight transfer and recovery over the gait. Default keyboard walk. Right-hand one- and two-handed melee carries are connected. Broader terrain/rig review and other equipment/style variants remain. |
| Forward run and sprint | Base ready | Connected | Run/Sprint Start and Stop add drive and braking over shared stride phase and adaptive support feet. Shift runs; Shift+Alt sprints. New movement interrupts recovery; jumps take pose ownership. One- and two-handed arm carries follow the gait and transitions; other equipment/style variants remain. |
| Directional movement and turns | Partial | Strafe/backward and turns connected | Six directional walk/run clips, four turn/pivot templates and two dedicated half-turn templates. Forward starts/stops are connected; separate lateral/backward start/stop templates, armed/style variants and uneven-terrain review remain. |
| Jump and landing | Base ready | Connected | Jump Takeoff, Rise, Air, Fall, Land and Hard Land, Free Fall, and Running Jump Rise and Fall Left/Right follow support, vertical speed and pace. Standing/running takeoff, ceiling contact, ledge falls and heavy landing tested on physical and dungeon paths. One- and two-handed air carries are connected. Other equipment/style and directional air variants remain. |
| Stair movement | Base ready | Shared adaptive locomotion connected | Walk/run/sprint adapt to physical treads, terrain mesh normals and virtual building/dungeon ramps. Added support-foot weight transfer, forefoot push-off and earlier walking swing placement using the Flora footage as a visual reference. Swing clearance, pelvis height, knee guidance and restart handoffs are handled at runtime. The older Running Up Stairs clip remains in source but is no longer forced in the dungeon. Wider stair dimensions, side/backward approaches, equipped rigs and target-PC profiling remain to review. |
| Ladder and rope travel | Existing | Needs review | Climbing Ladder and Climbing A Rope are in source and both builds. Review entry, exit and hand contacts. |
| Fence jump | Base ready | Connected as hand-supported vault | Thin fences use a planted hand and sideways leg sweep. Left/right variants select by approach direction and available space, with rail-relative hand anchors and diagonal landings up to about 45 degrees off normal. Standing/walking and running paces share supported landing; equipped characters stow and retrieve gear. Open-rail probes, side clearance and loss of rail/landing support are checked. |
| Low vault | Base ready | Unarmed and three armed carries connected | Walking step-over keeps the sword, axe or sword/shield held. Arm entry/exit eases between the current carry and traversal; foot support and two-handed grip correction remain active. Other equipment/obstacle fits remain. |
| Side vault | Base ready | Unarmed and armed handling connected | Running vault frees the right support hand through a short stow, retains the approved body/contact motion, and retrieves equipment after landing. Sword, axe and sword/shield references are connected. Other equipment/obstacle fits remain. |
| Ledge mantle | Base ready | Unarmed and armed handling connected | High climb stows equipment to free both hands, retains the approved ledge-hand and foot corrections, and retrieves gear at the top. All three references tested on Vampire Slayer and Forest Girl. Other equipment/obstacle fits remain. |
| Long leap, slide and roll | Base ready | Connected in encounters and on paths | Leap, Slide and Roll Forward have three equipment versions. Leap lasts as long as the jump, the roll follows the ground covered (Tumble Through), and the slide stays down as long as a runner enters a low passage. No key rolls or slides yet. |
| Wall movement | Partial | Grounded brace, airborne wall runs, kick-offs and overworld ledge catches connected | Run and jump beside a wall for sideways travel, or toward a tall face for upward steps. Keep running toward a reachable platform to catch and mantle, or press jump during the run to kick away. A jumper that holds onto a wall in an encounter plays Wall Hold Idle with empty hands. Ledge hang, shimmy, corners, climb over, lower down and hold-to-hold climbing have clips that nothing plays yet. Shield and two-handed grounded brace poses remain open. |
| Stealth and cover | Partial | Unarmed and armed sneaking connected | Sneak Enter, Idle, Walk and Exit plus directional runtime foot placement exist. One-handed, two-handed and sword/shield arm sets cover all four phases, with grip correction and moving-exit foot handoff. Cover High and Cover Low (Enter, Idle, Exit, Walk, Look) and the crawl on the belly have three equipment versions; Take Cover beside a wall and prone or low-ceiling crawling play them. Walking and looking out in cover, and attacks from it, are not connected. Collision-hull changes are separate. |
| Swim stroke | Base ready | Connected | Swimming.fbx is wired into swimming. Transitions and variants are separate requirements. |
| Tread water | Base ready | Connected | Treading Water.fbx is wired into swimming. Transitions and variants are separate requirements. |
| Water transitions and variants | Planned | Pending / conditional | Water entry and exit, fast swim presentation and swim turns. Diving and underwater movement depend on scope. |
| Bicycle | Existing fallback | Placeholder | Sitting Idle stands in for cycling. Mount, pedal, coast, lean, brake and dismount remain. |

### Combat and reactions

| Requirement | Base motion | Gameplay | Coverage and remaining work |
| --- | --- | --- | --- |
| Combat ready and equipment | Partial | Standing, sneaking and traversal carries connected for all three grips | Five standing carry templates per grip cover idle, walk, run, sprint and air; four crouched templates cover sneak idle, walk, enter and exit. Two-handed support-hand contact survives retargeting. Sword facing and shield strap contact are corrected. Attacks and reactions retain ownership. Walking traversal carries and automatic traversal stow/retrieve are connected. Other off-hand, left-hand attachment, weapon-family fits, general draw/stow controls and weapon swap remain. |
| Sword | Partial | Connected | Standing Melee Attack Horizontal is the one-handed swing, in encounters and dungeons; piercing swords use One Handed Thrust and two-handed ones Two Handed Swing, in encounters. Standing Melee Attack 360 High is not used. Combinations and criticals remain. |
| Dual swords | Planned | Pending / conditional | Paired ready, staggered cuts, combinations, Twin Feint and defensive motions. |
| Morning star | Planned | Pending / conditional | Weighty windup, swing arcs, recoil and recovery with the equipped model. |
| War hammer | Base ready | Connected in encounters | One and Two Handed Overhead serve hammers, axes, picks and clubs. Previewed with the arming sword and the battle axe; the equipped hammer model, heavy swings and recoil remain. |
| Spear | Partial | Connected in encounters | One and Two Handed Thrust serve spears and other piercing weapons. Sweeps, bracing and reach recovery remain. |
| Unarmed martial arts | Partial | Connected in encounters | Unarmed Strike is a rear-hand punch for fists, gauntlets and agile attacks; heavier ones kick. Flurry of Blows has its own clip. In an action fight, bare hands chain Left Jab, Right Cross, Left Hook and High Kick, with raised fists between them (2026-12-26). |
| Guard and defense | Partial | Raise a Shield and Shield Block connected | Shield Raised blends over the shield arm; Shield Block recoils. Body Block is available but unused. Parry, sword guard and counter remain. |
| Dodge and acrobatics | Partial | Tumble Through connected in encounters | Tumble Through rolls past the foe. Dodging Back is available. Reactive counter remains. |
| Tactical attacks | Base ready | Lunge, leaping strike and attack from behind connected in encounters | Lunge, Leaping Strike and Ambush have three equipment versions, and Caught From Behind shows the foe held. Attacks from a slide, a roll or cover remain. |
| Feint and contact maneuvers | Base ready | Connected in encounters | Trip, Shove, Disarm, Feint and Escape have unarmed, one-handed and two-handed clips; Grapple and Reposition need a free hand and have two. The target falls, slides back, flinches or struggles, and the holding hand stays on its collar until the grappler lets go and steps back. |
| Hits and staggers | Partial | Connected in encounters | Pain Flinch plays on damage, a successful Feint, Disarm or Escape; Heavy Stagger on a Shove, Reposition or critical Disarm; Prone Flinch on the ground. Each has its three equipment versions. Directional and glancing variants remain. |
| Knockback and ground recovery | Base ready | Connected in encounters | Fall Prone, Prone and Stand Up have three equipment versions, with Strikes, a bow shot and a spell from the ground. Forced movement slides the drawn body to the place the rules chose. A prone body turns over and crawls on its forearms, then turns back to its guard. Knockdown Get Up is no longer needed. |
| Incapacitation and death | Partial | Pending | Death Collapse has all three equipment versions; Injured Idle and Injured Walk exist. Corpse/dying/final-defeat state selection, weapon-drop handoff and transitions remain. |
| Revive and rescue | Partial | Pending | Revive Helper and Revive Recipient paired clips exist. Gameplay revival, alignment/cancellation and any carry or escort presentation remain. |
| Conditions and criticals | Partial | Conditions connected in encounters | Stunned, Frightened, Sickened and Fatigued Stance loop on a creature that stands still. The older Stunned, Fear, Sick and Exhausted Idle were too faint at the distance of a fight and stay unused there. Character-specific criticals/ultimates remain. |

### Magic equipment and perspectives

| Requirement | Base motion | Gameplay | Coverage and remaining work |
| --- | --- | --- | --- |
| One-handed cast preparation | Base ready | Connected in encounters | Spell Prepare and Spell Hold play while a reaction to the spell waits. The older Cast One Handed Prepare is not played. |
| One-handed spell release | Base ready | New set pending | Cast One Handed Release and Recover exist. Intended release cue is 0.35s into Release; runtime event hookup and spell/VFX synchronization remain. |
| Two-handed cast preparation | Base ready | Connected in encounters | Spell Prepare and Spell Hold Two Handed hold the weapon upright as a staff. The older Cast Two Handed Prepare is not played. |
| Two-handed targeted release | Base ready | Pending | Cast Two Handed Release and Recover exist. Intended release cue is 0.40s into Release; runtime event hookup and spell/VFX synchronization remain. |
| Two-handed area release | Base ready | Pending | Cast Two Handed Area Release (1.00s) and Recover (1.20s) reuse the shared Prepare/Channel/Cancel/Interrupted clips. Palms turn down with a planted-foot body settle. Cue: 0.50s into Release. Ground targeting, gameplay selection and effect timing remain. Legacy area clips are retained. |
| Channel and interruption | Base ready | Connected in encounters | Spell Hold loops for as long as the others choose, and Spell Interrupted plays when the spell is wasted, disrupted or counteracted. An action fight waits for nobody and plays neither. |
| Healing and buffs | Partial | Connected | Heal Ally and Heal Self play for a healing spell without an area, whose spell leaves the hands at .75 s. Healing around its user opens the arms (Standing 2H Magic Area Attack 02). A creature on the ground and additional buff gestures remain. |
| Defensive magic and counterspell | Partial | Connected in encounters | Counterspell plays for the three effects that counteract a spell as it is cast, and Sustain Spell when an action Sustains one. Shield or spell parry reactions remain. |
| Summoning and transformations | Planned | Pending / conditional | Summon, Ki Form enter and exit, eidolon fusion and separation. |
| Signature spell and ultimate | Planned | Pending / conditional | Character-specific casting performance, with release events for gameplay and effects. |
| First-person viewmodel | Planned | Pending / conditional | Arms and weapon clips for idle, movement, draw, stow, attacks, guard, abilities, casts, throws, repair, placement and interactions. |
| Firearm handling | Partial | Connected in encounters | Aimed Shot and Reload, one- and two-handed, standing and prone, with a model and a muzzle flash for each base firearm. Equip and first-person handling remain. RPG names a Gunslinger. |

### Life activities and story

| Requirement | Base motion | Gameplay | Coverage and remaining work |
| --- | --- | --- | --- |
| Sit and rest | Base ready | Chair path connected | SeatMotion supplies procedural chair sit/stand transitions around the sitting pose. Furniture fit and cape collision work exist; further bench/couch variations need review. Sand contact diagnostics are separate below. |
| Sleep and wake | Base ready | Bed path connected | BedMotion supplies bed entry, rest and waking with mattress/pillow alignment. SleepInBedAction calls it. Retain fit checks for other furniture dimensions and rigs. |
| Item handling | Partial | Needs verification | Ground Pickup, Table Pickup, Table Put Down, Give Item and Receive Item exist; receiving uses the other hand. Verify gameplay ownership transfer, alignment and selection. Distinct loot/gift presentation remains if needed. |
| Consumables | Base ready | Needs verification | Drink Potion, Read Scroll and Throw Consumable exist; alchemy tools have their own set. Consumption, effect cues, item attachment and gameplay triggers must be verified separately. |
| Tools and tasks | Partial; woodcutting review | Pending / verify per task | Harvest Herbs, Investigate, Alchemy Start/Mix/Grind/Finish, Smithing Start/Strike/Finish, Building and Repair Start/Loop/Finish, Mining Start/Strike/Finish and Woodcutting Start/Chop/Finish exist. Woodcutting was left unsatisfactory: revisit swing, wrists and commitment. Training and remaining workstation variants are still open. |
| Doors and containers | Base ready | Pending | Open Door, Pull Door, Close Door, Unlock Door, Force Door (kick), Open Chest and Close Chest exist with reference prop work. Gameplay alignment, ownership/locks, collision state and inventory timing remain. |
| Dialogue and expression | Base ready | Pending / limited existing selection | Greeting, Speaking, Listening, Agree, Refuse, Point, Threat Fist and Threat Warning exist. Dialogue/emote selection, blending, voice, eyes and facial expressions remain separate. |
| NPC alert and search | Base ready | Pending | Suspicious Look, Investigate, Search, Discovery Reaction and Call Reinforcements exist. AI triggers, alert propagation, target alignment and blending remain. |
| Party and followers | Partial | Pending | Wait Here, Follow Me, Recruit and Dismiss exist. Party state changes, recipient reactions and combat transfer animations remain. |
| Bathing and recreation | Partial | Pending | Bath Entry, Bathing Idle and Bath Exit exist. Navigation, interaction triggers, interruption and furniture-aware handoff remain; final minigame-specific motions are separate. |
| Affection and support scenes | Partial | Pending | Hug Initiator/Responder and Comfort Shoulder/Receive Comfort exist. Pair alignment, cancellation and contact adaptation remain. Character-specific scenes and adult relationship choreography remain separate requirements. |
| Cosmetics and secondary motion | Partial | Mixed | Many authored emotes and idle variations are listed below. Cape physics/colliders and Forest Girl rig normalization exist. Photo/premium packs, automatic idle triggers and cross-character hair/cloth/attachment fit remain. |

### Shooter class actions

| Requirement | Base motion | Gameplay | Coverage and remaining work |
| --- | --- | --- | --- |
| Fairy Angel and Devil | Planned | Pending / conditional | Wings open and fold, takeoff, hover or short flight, steer and land. |
| Bunny and Casino Bunny | Planned | Pending / conditional | Second airborne kick or jump and fall transition. |
| Swimsuit and Maid | Partial | Class review pending | Shared swimming and running exist. Confirm class speed variants and their presentation. |
| Race Queen | Planned | Pending / conditional | Use the wall set once the class behavior is fixed. Add class variation only if it changes the presentation. |
| Jester Clown and Pierrot | Planned | Pending / conditional | Teleport activation, exit and arrival pose. Coordinate wall or ceiling traversal with effects. |
| Magical Girl | Planned | Pending / conditional | Ground dash, air dash and recovery. |
| Beast Tamer and Nurse | Planned | Pending / conditional | Heal creature and heal player. Add reach or tool use if the action makes contact. |
| Dryad and Witch | Planned | Pending / conditional | Summon the healing tree and cast a fire wall. Coordinate with the spawned effects. |
| Mechanic and Construction | Partial | Class hookup pending | Shared Building and Repair start/loop/finish sets exist. Confirm class actions, progress/completion and cancellation behavior. |
| Bard and Dancer | Planned | Pending / conditional | Performance start, loop and finish if the buff is performed. Passive aura only needs feedback. |
| Roller Derby Girl | Planned | Pending / conditional | Set speed strip and perform knockback. Skating set is conditional on actual skates. |
| Alchemist and Phantom Thief | Partial | Class hookup pending | Shared Throw Consumable exists. Check potion/smoke-bomb prepare, aim, throw and recovery against each prop and effect cue. |
| Shrine Maiden and Saboteur | Planned | Pending / conditional | Dispel object, plant proximity mine and activate radar jammer. |
| Rescue Ranger and Cheerleader | Partial | Class hookup pending | Force Door kick exists. Disable turret and deploy jump pad remain, together with class interaction wiring. |
| Ninja and Dreamer | Planned | Pending / conditional | Create double and summon dream turret. Doubles can reuse player clips. Animate the sheep operator separately. |
| Visor and Pirate | Planned | Pending / conditional | Scan gesture and point-steal action only if actively triggered. |

### Creatures deployables and objects

| Requirement | Base motion | Gameplay | Coverage and remaining work |
| --- | --- | --- | --- |
| Creature spawn and hatching | Planned | Pending / conditional | Egg placement and incubation, crack and hatch, emerging defender and egg destruction. |
| Creature locomotion and idle | Planned | Pending / conditional | Idle, alert, turn and move per body type. Stationary defenders only need supported states. |
| Creature combat and defeat | Partial | Connected in encounters | Every body of the bestiary has its own blows and gestures since 2026-12-27. Three flyers (Mistwing, Phoenix, Dust Mephit) and the long arm of the Otyugh go a little under the ground as they move, as in their own models. Outpost loss feedback remains. |
| Taming and creature support | Planned | Pending / conditional | Tame, follow, wait, receive healing or buffs and upgrade or transform if visible. |
| Player objective interactions | Planned | Pending / conditional | Spawn or respawn presentation if shown, egg placement, deploy, upgrade, resupply, repair and remove. |
| Turret and dream turret | Planned | Pending / conditional | Deploy, track, fire and recoil, disabled and destruction. Dream turret adds operator motions. |
| Spike trap and mine | Planned | Pending / conditional | Arm, trigger, spike extend and retract, detonation or destruction. |
| Wall and settlement structures | Planned | Pending / conditional | Deployment or construction stages, upgrade, damage, repair and destruction if visible. |
| Radar and supply depot | Planned | Pending / conditional | Deploy, scan, jam, supply state change, disable and destruction. |
| Healing tree speed strip and pad | Planned | Pending / conditional | Tree growth and active state, strip placement and activation, pad deploy and launch response. |
| Dungeon doors chests and urns | Partial | Pending / verify object state | Reference door and chest prop work accompanies character clips. Connect door open/shut/forced and chest lid states to gameplay; preserve urn intact/broken requirements. |
| Ambient props and feedback | Planned | Pending / conditional | Animated facility props, weather-driven motion and destruction transitions where visible. Smoke, fire, cloaking and UI cues belong to effects. |

## Sand contact and rig support

- [x] Forest Girl rig axes normalized for shared Mixamo clips; original backed up. Mesh/weights/materials were retained, with bind data and embedded animation transforms rebased.
- [x] Shared Sand Sit Enter / Sand Sitting Contact / Sand Sit Exit.
- [x] Shared Sand Prone Enter / Sand Lying Contact / Sand Prone Exit.
- [x] Deeper prone chest settle, softened pressure edges and reduced raised rim; capture once per resting contact.
- [x] Native renderer preview and contact checks on Forest Girl and Vampire Slayer.
- [x] Player-facing ground sit/lie command: T since 2026-12-28 (Sitting and lying on the ground, above).
- [ ] Broader character/furniture/terrain fit checks. Sand impressions include actual clothing/mesh contact; they are not isolated anatomical decals.

[Sand authoring notes](../Tools/Blender/Sand%20contact%20authoring.txt) · [Rig normalization notes](../Tools/Blender/Forest%20Girl%20rig%20normalization.txt) · [Latest sand preview](../.tools/life-sim-blender/sand-contact/Sand%20contact%20softened.mp4)

## Authoring and integration references

- [One-handed casting](../Tools/Blender/One%20Handed%20Casting%20authoring.txt)
- [Two-handed casting](../Tools/Blender/Two%20Handed%20Casting%20authoring.txt)
- [Two-handed area casting](../Tools/Blender/Two%20Handed%20Area%20Casting%20authoring.txt)
- [Self healing](../Tools/Blender/Self%20Healing%20authoring.txt)
- [Ally healing](../Tools/Blender/Ally%20Healing%20authoring.txt)
- [Sneaking](../Tools/Blender/Sneaking%20authoring.txt)
- [Walk, run and sprint](../Tools/Blender/Locomotion%20authoring.txt)
- [One-handed movement](../Tools/Blender/One%20handed%20locomotion%20authoring.txt)
- [Two-handed movement](../Tools/Blender/Two%20handed%20locomotion%20authoring.txt)
- [Sword and shield movement](../Tools/Blender/Sword%20and%20shield%20locomotion%20authoring.txt)
- [Armed sneaking](../Tools/Blender/Armed%20sneaking%20authoring.txt)
- [Armed traversal](../Tools/Blender/Armed%20traversal%20authoring.txt)
- [Melee Strikes](../Tools/Blender/Melee%20Strikes%20authoring.txt)
- [Combat maneuvers, holds and the ground](../Tools/Blender/Combat%20maneuvers%20authoring.txt)
- [Leaps, shots, creature attacks and conditions](../Tools/Blender/Leaps%2C%20shots%2C%20creature%20attacks%20and%20conditions%20authoring.txt)
- [Walk/run/sprint starts and stops](../Tools/Blender/Starts%20and%20stops%20authoring.txt)
- [Jumping and landing](../Tools/Blender/Jumping%20authoring.txt)
- [Fence jump](../Tools/Blender/Fence%20jump%20authoring.txt)
- [Fence leaps — superseded for fence traversal](../Tools/Blender/Fence%20leap%20authoring.txt)
- [Hand-supported fence vaults](../Tools/Blender/Fence%20vault%20integration.txt)
- [Left/right fence vaults](../Tools/Blender/Fence%20vault%20sides%20authoring.txt)
- [Parkour and cape contact](../Tools/Blender/Parkour%20authoring.txt)
- [Chair transition implementation](../Mods/Project%20Eternity%20Life%20Sim/Character/Animation/Seat%20Motion.cs)
- [Bed transition implementation](../Mods/Project%20Eternity%20Life%20Sim/Character/Animation/Bed%20Motion.cs)
- [Current casting selection](../Mods/Project%20Eternity%20Life%20Sim/Character/Animation/Player%20Character%20Animation.cs)
- [Woodcutting authoring](../Tools/Blender/Woodcutting%20authoring.txt)
- [Authoring scripts and per-set notes](../Tools/Blender)
- [Editable animation sources](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animation%20Sources)
- [Animation and rendering test sources](../Project%20Eternity%20Unit%20Tests)

## Source clip inventory

File availability as of 2026-11-18. Root clips and Magic Spell Pack are existing assets; their presence does not establish a newly reviewed motion. The other groups contain the authored sets discussed above.

### Existing root clips

- [x] [Body Block](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Body%20Block.fbx)
- [x] [Climbing A Rope](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Climbing%20A%20Rope.fbx)
- [x] [Climbing Ladder](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Climbing%20Ladder.fbx)
- [x] [Dodging Back](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Dodging%20Back.fbx)
- [x] [Falling to ground](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Falling%20to%20ground.fbx)
- [x] [Female Laying Pose](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Female%20Laying%20Pose.fbx)
- [x] [Idle](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Idle.fbx)
- [x] [Jump In Place](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Jump%20In%20Place.fbx)
- [x] [Jumping Down](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Jumping%20Down.fbx)
- [x] [Jumping](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Jumping.fbx)
- [x] [Laying Sleeping](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Laying%20Sleeping.fbx)
- [x] [Running Up Stairs](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Running%20Up%20Stairs.fbx)
- [x] [Running](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Running.fbx)
- [x] [Sitting Idle](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Sitting%20Idle.fbx)
- [x] [Standing Melee Attack 360 High](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Standing%20Melee%20Attack%20360%20High.fbx)
- [x] [Standing Melee Attack Horizontal](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Standing%20Melee%20Attack%20Horizontal.fbx)
- [x] [Walking](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Walking.fbx)

### Combat

- [x] [Aimed Shot One Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Aimed%20Shot%20One%20Handed.fbx)
- [x] [Aimed Shot Two Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Aimed%20Shot%20Two%20Handed.fbx)
- [x] [Bite](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Bite.fbx)
- [x] [Catch One Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Catch%20One%20Handed.fbx)
- [x] [Claw Swipe](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Claw%20Swipe.fbx)
- [x] [Disarm One Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Disarm%20One%20Handed.fbx)
- [x] [Disarm Two Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Disarm%20Two%20Handed.fbx)
- [x] [Disarm Unarmed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Disarm%20Unarmed.fbx)
- [x] [Escape One Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Escape%20One%20Handed.fbx)
- [x] [Escape Two Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Escape%20Two%20Handed.fbx)
- [x] [Escape Unarmed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Escape%20Unarmed.fbx)
- [x] [Fall Prone One Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Fall%20Prone%20One%20Handed.fbx)
- [x] [Fall Prone Two Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Fall%20Prone%20Two%20Handed.fbx)
- [x] [Fall Prone Unarmed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Fall%20Prone%20Unarmed.fbx)
- [x] [Fatigued Stance One Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Fatigued%20Stance%20One%20Handed.fbx)
- [x] [Fatigued Stance Two Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Fatigued%20Stance%20Two%20Handed.fbx)
- [x] [Fatigued Stance Unarmed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Fatigued%20Stance%20Unarmed.fbx)
- [x] [Feint One Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Feint%20One%20Handed.fbx)
- [x] [Feint Two Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Feint%20Two%20Handed.fbx)
- [x] [Feint Unarmed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Feint%20Unarmed.fbx)
- [x] [Fly Forward](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Fly%20Forward.fbx)
- [x] [Fly Hover](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Fly%20Hover.fbx)
- [x] [Frightened Stance One Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Frightened%20Stance%20One%20Handed.fbx)
- [x] [Frightened Stance Two Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Frightened%20Stance%20Two%20Handed.fbx)
- [x] [Frightened Stance Unarmed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Frightened%20Stance%20Unarmed.fbx)
- [x] [Grabbed One Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Grabbed%20One%20Handed.fbx)
- [x] [Grabbed Two Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Grabbed%20Two%20Handed.fbx)
- [x] [Grabbed Unarmed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Grabbed%20Unarmed.fbx)
- [x] [Grapple Hold One Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Grapple%20Hold%20One%20Handed.fbx)
- [x] [Grapple Hold Unarmed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Grapple%20Hold%20Unarmed.fbx)
- [x] [Grapple One Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Grapple%20One%20Handed.fbx)
- [x] [Grapple Unarmed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Grapple%20Unarmed.fbx)
- [x] [Heavy Slam](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Heavy%20Slam.fbx)
- [x] [Leap One Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Leap%20One%20Handed.fbx)
- [x] [Leap Two Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Leap%20Two%20Handed.fbx)
- [x] [Leap Unarmed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Leap%20Unarmed.fbx)
- [x] [One Handed Overhead](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/One%20Handed%20Overhead.fbx)
- [x] [One Handed Thrust](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/One%20Handed%20Thrust.fbx)
- [x] [Prone Aimed Shot One Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Prone%20Aimed%20Shot%20One%20Handed.fbx)
- [x] [Prone Aimed Shot Two Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Prone%20Aimed%20Shot%20Two%20Handed.fbx)
- [x] [Prone Cast Unarmed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Prone%20Cast%20Unarmed.fbx)
- [x] [Prone Draw Arrow](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Prone%20Draw%20Arrow.fbx)
- [x] [Prone Flinch One Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Prone%20Flinch%20One%20Handed.fbx)
- [x] [Prone Flinch Two Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Prone%20Flinch%20Two%20Handed.fbx)
- [x] [Prone Flinch Unarmed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Prone%20Flinch%20Unarmed.fbx)
- [x] [Prone One Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Prone%20One%20Handed.fbx)
- [x] [Prone Reload One Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Prone%20Reload%20One%20Handed.fbx)
- [x] [Prone Reload Two Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Prone%20Reload%20Two%20Handed.fbx)
- [x] [Prone Strike One Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Prone%20Strike%20One%20Handed.fbx)
- [x] [Prone Strike Two Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Prone%20Strike%20Two%20Handed.fbx)
- [x] [Prone Strike Unarmed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Prone%20Strike%20Unarmed.fbx)
- [x] [Prone Two Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Prone%20Two%20Handed.fbx)
- [x] [Prone Unarmed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Prone%20Unarmed.fbx)
- [x] [Reload One Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Reload%20One%20Handed.fbx)
- [x] [Reload Two Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Reload%20Two%20Handed.fbx)
- [x] [Reposition One Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Reposition%20One%20Handed.fbx)
- [x] [Reposition Unarmed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Reposition%20Unarmed.fbx)
- [x] [Shield Block One Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Shield%20Block%20One%20Handed.fbx)
- [x] [Shield Block Unarmed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Shield%20Block%20Unarmed.fbx)
- [x] [Shove One Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Shove%20One%20Handed.fbx)
- [x] [Shove Two Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Shove%20Two%20Handed.fbx)
- [x] [Shove Unarmed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Shove%20Unarmed.fbx)
- [x] [Sickened Stance One Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Sickened%20Stance%20One%20Handed.fbx)
- [x] [Sickened Stance Two Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Sickened%20Stance%20Two%20Handed.fbx)
- [x] [Sickened Stance Unarmed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Sickened%20Stance%20Unarmed.fbx)
- [x] [Sling Shot](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Sling%20Shot.fbx)
- [x] [Stand Up One Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Stand%20Up%20One%20Handed.fbx)
- [x] [Stand Up Two Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Stand%20Up%20Two%20Handed.fbx)
- [x] [Stand Up Unarmed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Stand%20Up%20Unarmed.fbx)
- [x] [Strike Down One Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Strike%20Down%20One%20Handed.fbx)
- [x] [Strike Down Two Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Strike%20Down%20Two%20Handed.fbx)
- [x] [Strike Down Unarmed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Strike%20Down%20Unarmed.fbx)
- [x] [Stunned Stance One Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Stunned%20Stance%20One%20Handed.fbx)
- [x] [Stunned Stance Two Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Stunned%20Stance%20Two%20Handed.fbx)
- [x] [Stunned Stance Unarmed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Stunned%20Stance%20Unarmed.fbx)
- [x] [Throw One Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Throw%20One%20Handed.fbx)
- [x] [Throw Unarmed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Throw%20Unarmed.fbx)
- [x] [Trip One Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Trip%20One%20Handed.fbx)
- [x] [Trip Two Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Trip%20Two%20Handed.fbx)
- [x] [Trip Unarmed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Trip%20Unarmed.fbx)
- [x] [Two Handed Overhead](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Two%20Handed%20Overhead.fbx)
- [x] [Two Handed Swing](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Two%20Handed%20Swing.fbx)
- [x] [Two Handed Thrust](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Two%20Handed%20Thrust.fbx)
- [x] [Unarmed Kick](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Unarmed%20Kick.fbx)
- [x] [Unarmed Strike](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Unarmed%20Strike.fbx)
- [x] [Ambush One Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Ambush%20One%20Handed.fbx)
- [x] [Ambush Two Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Ambush%20Two%20Handed.fbx)
- [x] [Ambush Unarmed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Ambush%20Unarmed.fbx)
- [x] [Belly Idle One Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Belly%20Idle%20One%20Handed.fbx)
- [x] [Belly Idle Two Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Belly%20Idle%20Two%20Handed.fbx)
- [x] [Belly Idle Unarmed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Belly%20Idle%20Unarmed.fbx)
- [x] [Belly Roll Left One Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Belly%20Roll%20Left%20One%20Handed.fbx)
- [x] [Belly Roll Left Two Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Belly%20Roll%20Left%20Two%20Handed.fbx)
- [x] [Belly Roll Left Unarmed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Belly%20Roll%20Left%20Unarmed.fbx)
- [x] [Belly Roll Right One Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Belly%20Roll%20Right%20One%20Handed.fbx)
- [x] [Belly Roll Right Two Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Belly%20Roll%20Right%20Two%20Handed.fbx)
- [x] [Belly Roll Right Unarmed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Belly%20Roll%20Right%20Unarmed.fbx)
- [x] [Caught From Behind One Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Caught%20From%20Behind%20One%20Handed.fbx)
- [x] [Caught From Behind Two Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Caught%20From%20Behind%20Two%20Handed.fbx)
- [x] [Caught From Behind Unarmed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Caught%20From%20Behind%20Unarmed.fbx)
- [x] [Crawl One Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Crawl%20One%20Handed.fbx)
- [x] [Crawl Two Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Crawl%20Two%20Handed.fbx)
- [x] [Crawl Unarmed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Crawl%20Unarmed.fbx)
- [x] [Get Up From Belly One Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Get%20Up%20From%20Belly%20One%20Handed.fbx)
- [x] [Get Up From Belly Two Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Get%20Up%20From%20Belly%20Two%20Handed.fbx)
- [x] [Get Up From Belly Unarmed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Get%20Up%20From%20Belly%20Unarmed.fbx)
- [x] [Leaping Strike One Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Leaping%20Strike%20One%20Handed.fbx)
- [x] [Leaping Strike Two Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Leaping%20Strike%20Two%20Handed.fbx)
- [x] [Leaping Strike Unarmed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Leaping%20Strike%20Unarmed.fbx)
- [x] [Lie Down One Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Lie%20Down%20One%20Handed.fbx)
- [x] [Lie Down Two Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Lie%20Down%20Two%20Handed.fbx)
- [x] [Lie Down Unarmed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Lie%20Down%20Unarmed.fbx)
- [x] [Lunge One Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Lunge%20One%20Handed.fbx)
- [x] [Lunge Two Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Lunge%20Two%20Handed.fbx)
- [x] [Lunge Unarmed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Lunge%20Unarmed.fbx)
- [x] [Roll Forward One Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Roll%20Forward%20One%20Handed.fbx)
- [x] [Roll Forward Two Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Roll%20Forward%20Two%20Handed.fbx)
- [x] [Roll Forward Unarmed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Roll%20Forward%20Unarmed.fbx)
- [x] [Slide One Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Slide%20One%20Handed.fbx)
- [x] [Slide Two Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Slide%20Two%20Handed.fbx)
- [x] [Slide Unarmed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Slide%20Unarmed.fbx)
- [x] [Turn Back One Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Turn%20Back%20One%20Handed.fbx)
- [x] [Turn Back Two Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Turn%20Back%20Two%20Handed.fbx)
- [x] [Turn Back Unarmed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Turn%20Back%20Unarmed.fbx)
- [x] [Turn Over One Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Turn%20Over%20One%20Handed.fbx)
- [x] [Turn Over Two Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Turn%20Over%20Two%20Handed.fbx)
- [x] [Turn Over Unarmed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Combat/Turn%20Over%20Unarmed.fbx)

### Cover

- [x] [Cover High Enter One Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Cover/Cover%20High%20Enter%20One%20Handed.fbx)
- [x] [Cover High Enter Two Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Cover/Cover%20High%20Enter%20Two%20Handed.fbx)
- [x] [Cover High Enter Unarmed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Cover/Cover%20High%20Enter%20Unarmed.fbx)
- [x] [Cover High Exit One Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Cover/Cover%20High%20Exit%20One%20Handed.fbx)
- [x] [Cover High Exit Two Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Cover/Cover%20High%20Exit%20Two%20Handed.fbx)
- [x] [Cover High Exit Unarmed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Cover/Cover%20High%20Exit%20Unarmed.fbx)
- [x] [Cover High Idle One Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Cover/Cover%20High%20Idle%20One%20Handed.fbx)
- [x] [Cover High Idle Two Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Cover/Cover%20High%20Idle%20Two%20Handed.fbx)
- [x] [Cover High Idle Unarmed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Cover/Cover%20High%20Idle%20Unarmed.fbx)
- [x] [Cover High Look Left One Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Cover/Cover%20High%20Look%20Left%20One%20Handed.fbx)
- [x] [Cover High Look Left Two Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Cover/Cover%20High%20Look%20Left%20Two%20Handed.fbx)
- [x] [Cover High Look Left Unarmed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Cover/Cover%20High%20Look%20Left%20Unarmed.fbx)
- [x] [Cover High Look Right One Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Cover/Cover%20High%20Look%20Right%20One%20Handed.fbx)
- [x] [Cover High Look Right Two Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Cover/Cover%20High%20Look%20Right%20Two%20Handed.fbx)
- [x] [Cover High Look Right Unarmed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Cover/Cover%20High%20Look%20Right%20Unarmed.fbx)
- [x] [Cover High Walk Left One Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Cover/Cover%20High%20Walk%20Left%20One%20Handed.fbx)
- [x] [Cover High Walk Left Two Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Cover/Cover%20High%20Walk%20Left%20Two%20Handed.fbx)
- [x] [Cover High Walk Left Unarmed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Cover/Cover%20High%20Walk%20Left%20Unarmed.fbx)
- [x] [Cover High Walk Right One Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Cover/Cover%20High%20Walk%20Right%20One%20Handed.fbx)
- [x] [Cover High Walk Right Two Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Cover/Cover%20High%20Walk%20Right%20Two%20Handed.fbx)
- [x] [Cover High Walk Right Unarmed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Cover/Cover%20High%20Walk%20Right%20Unarmed.fbx)
- [x] [Cover Low Enter One Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Cover/Cover%20Low%20Enter%20One%20Handed.fbx)
- [x] [Cover Low Enter Two Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Cover/Cover%20Low%20Enter%20Two%20Handed.fbx)
- [x] [Cover Low Enter Unarmed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Cover/Cover%20Low%20Enter%20Unarmed.fbx)
- [x] [Cover Low Exit One Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Cover/Cover%20Low%20Exit%20One%20Handed.fbx)
- [x] [Cover Low Exit Two Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Cover/Cover%20Low%20Exit%20Two%20Handed.fbx)
- [x] [Cover Low Exit Unarmed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Cover/Cover%20Low%20Exit%20Unarmed.fbx)
- [x] [Cover Low Idle One Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Cover/Cover%20Low%20Idle%20One%20Handed.fbx)
- [x] [Cover Low Idle Two Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Cover/Cover%20Low%20Idle%20Two%20Handed.fbx)
- [x] [Cover Low Idle Unarmed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Cover/Cover%20Low%20Idle%20Unarmed.fbx)
- [x] [Cover Low Look Left One Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Cover/Cover%20Low%20Look%20Left%20One%20Handed.fbx)
- [x] [Cover Low Look Left Two Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Cover/Cover%20Low%20Look%20Left%20Two%20Handed.fbx)
- [x] [Cover Low Look Left Unarmed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Cover/Cover%20Low%20Look%20Left%20Unarmed.fbx)
- [x] [Cover Low Look Over One Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Cover/Cover%20Low%20Look%20Over%20One%20Handed.fbx)
- [x] [Cover Low Look Over Two Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Cover/Cover%20Low%20Look%20Over%20Two%20Handed.fbx)
- [x] [Cover Low Look Over Unarmed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Cover/Cover%20Low%20Look%20Over%20Unarmed.fbx)
- [x] [Cover Low Look Right One Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Cover/Cover%20Low%20Look%20Right%20One%20Handed.fbx)
- [x] [Cover Low Look Right Two Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Cover/Cover%20Low%20Look%20Right%20Two%20Handed.fbx)
- [x] [Cover Low Look Right Unarmed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Cover/Cover%20Low%20Look%20Right%20Unarmed.fbx)
- [x] [Cover Low Walk Left One Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Cover/Cover%20Low%20Walk%20Left%20One%20Handed.fbx)
- [x] [Cover Low Walk Left Two Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Cover/Cover%20Low%20Walk%20Left%20Two%20Handed.fbx)
- [x] [Cover Low Walk Left Unarmed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Cover/Cover%20Low%20Walk%20Left%20Unarmed.fbx)
- [x] [Cover Low Walk Right One Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Cover/Cover%20Low%20Walk%20Right%20One%20Handed.fbx)
- [x] [Cover Low Walk Right Two Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Cover/Cover%20Low%20Walk%20Right%20Two%20Handed.fbx)
- [x] [Cover Low Walk Right Unarmed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Cover/Cover%20Low%20Walk%20Right%20Unarmed.fbx)

### Locomotion

- [x] [One Handed Sneak Idle](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Locomotion/One%20Handed%20Sneak%20Idle.fbx)
- [x] [One Handed Sneak Walk](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Locomotion/One%20Handed%20Sneak%20Walk.fbx)
- [x] [One Handed Sneak Enter](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Locomotion/One%20Handed%20Sneak%20Enter.fbx)
- [x] [One Handed Sneak Exit](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Locomotion/One%20Handed%20Sneak%20Exit.fbx)
- [x] [Two Handed Sneak Idle](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Locomotion/Two%20Handed%20Sneak%20Idle.fbx)
- [x] [Two Handed Sneak Walk](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Locomotion/Two%20Handed%20Sneak%20Walk.fbx)
- [x] [Two Handed Sneak Enter](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Locomotion/Two%20Handed%20Sneak%20Enter.fbx)
- [x] [Two Handed Sneak Exit](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Locomotion/Two%20Handed%20Sneak%20Exit.fbx)
- [x] [Shield Sneak Idle](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Locomotion/Shield%20Sneak%20Idle.fbx)
- [x] [Shield Sneak Walk](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Locomotion/Shield%20Sneak%20Walk.fbx)
- [x] [Shield Sneak Enter](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Locomotion/Shield%20Sneak%20Enter.fbx)
- [x] [Shield Sneak Exit](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Locomotion/Shield%20Sneak%20Exit.fbx)
- [x] [Shield Idle](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Locomotion/Shield%20Idle.fbx)
- [x] [Shield Walk](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Locomotion/Shield%20Walk.fbx)
- [x] [Shield Run](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Locomotion/Shield%20Run.fbx)
- [x] [Shield Sprint](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Locomotion/Shield%20Sprint.fbx)
- [x] [Shield Air](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Locomotion/Shield%20Air.fbx)
- [x] [Two Handed Idle](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Locomotion/Two%20Handed%20Idle.fbx)
- [x] [Two Handed Walk](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Locomotion/Two%20Handed%20Walk.fbx)
- [x] [Two Handed Run](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Locomotion/Two%20Handed%20Run.fbx)
- [x] [Two Handed Sprint](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Locomotion/Two%20Handed%20Sprint.fbx)
- [x] [Two Handed Air](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Locomotion/Two%20Handed%20Air.fbx)
- [x] [One Handed Idle](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Locomotion/One%20Handed%20Idle.fbx)
- [x] [One Handed Walk](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Locomotion/One%20Handed%20Walk.fbx)
- [x] [One Handed Run](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Locomotion/One%20Handed%20Run.fbx)
- [x] [One Handed Sprint](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Locomotion/One%20Handed%20Sprint.fbx)
- [x] [One Handed Air](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Locomotion/One%20Handed%20Air.fbx)
- [x] [Jump Takeoff](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Locomotion/Jump%20Takeoff.fbx)
- [x] [Jump Rise](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Locomotion/Jump%20Rise.fbx)
- [x] [Jump Air](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Locomotion/Jump%20Air.fbx)
- [x] [Jump Fall](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Locomotion/Jump%20Fall.fbx)
- [x] [Jump Land](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Locomotion/Jump%20Land.fbx)
- [x] [Jump Hard Land](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Locomotion/Jump%20Hard%20Land.fbx)
- [x] [Locomotion Walk](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Locomotion/Locomotion%20Walk.fbx)
- [x] [Locomotion Run](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Locomotion/Locomotion%20Run.fbx)
- [x] [Locomotion Sprint](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Locomotion/Locomotion%20Sprint.fbx)
- [x] [Locomotion Walk Start](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Locomotion/Locomotion%20Walk%20Start.fbx)
- [x] [Locomotion Walk Stop](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Locomotion/Locomotion%20Walk%20Stop.fbx)
- [x] [Locomotion Run Start](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Locomotion/Locomotion%20Run%20Start.fbx)
- [x] [Locomotion Run Stop](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Locomotion/Locomotion%20Run%20Stop.fbx)
- [x] [Locomotion Sprint Start](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Locomotion/Locomotion%20Sprint%20Start.fbx)
- [x] [Locomotion Sprint Stop](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Locomotion/Locomotion%20Sprint%20Stop.fbx)
- [x] [Locomotion Turn Left](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Locomotion/Locomotion%20Turn%20Left.fbx)
- [x] [Locomotion Turn Right](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Locomotion/Locomotion%20Turn%20Right.fbx)
- [x] [Locomotion Turn Around Left](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Locomotion/Locomotion%20Turn%20Around%20Left.fbx)
- [x] [Locomotion Turn Around Right](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Locomotion/Locomotion%20Turn%20Around%20Right.fbx)
- [x] [Locomotion Pivot Left](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Locomotion/Locomotion%20Pivot%20Left.fbx)
- [x] [Locomotion Pivot Right](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Locomotion/Locomotion%20Pivot%20Right.fbx)
- [x] [Locomotion Walk Left](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Locomotion/Locomotion%20Walk%20Left.fbx)
- [x] [Locomotion Walk Right](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Locomotion/Locomotion%20Walk%20Right.fbx)
- [x] [Locomotion Walk Backward](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Locomotion/Locomotion%20Walk%20Backward.fbx)
- [x] [Locomotion Run Left](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Locomotion/Locomotion%20Run%20Left.fbx)
- [x] [Locomotion Run Right](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Locomotion/Locomotion%20Run%20Right.fbx)
- [x] [Locomotion Run Backward](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Locomotion/Locomotion%20Run%20Backward.fbx)

### Interactions

- [x] [Agree](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Agree.fbx)
- [x] [Alchemy Finish](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Alchemy%20Finish.fbx)
- [x] [Alchemy Grind](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Alchemy%20Grind.fbx)
- [x] [Alchemy Mix](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Alchemy%20Mix.fbx)
- [x] [Alchemy Start](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Alchemy%20Start.fbx)
- [x] [Applaud](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Applaud.fbx)
- [x] [Arms Crossed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Arms%20Crossed.fbx)
- [x] [Bath Entry](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Bath%20Entry.fbx)
- [x] [Bath Exit](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Bath%20Exit.fbx)
- [x] [Bathing Idle](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Bathing%20Idle.fbx)
- [x] [Bow](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Bow.fbx)
- [x] [Building Finish](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Building%20Finish.fbx)
- [x] [Building Loop](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Building%20Loop.fbx)
- [x] [Building Start](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Building%20Start.fbx)
- [x] [Call Reinforcements](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Call%20Reinforcements.fbx)
- [x] [Cast One Handed Cancel](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Cast%20One%20Handed%20Cancel.fbx)
- [x] [Cast One Handed Channel](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Cast%20One%20Handed%20Channel.fbx)
- [x] [Cast One Handed Interrupted](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Cast%20One%20Handed%20Interrupted.fbx)
- [x] [Cast One Handed Prepare](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Cast%20One%20Handed%20Prepare.fbx)
- [x] [Cast One Handed Recover](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Cast%20One%20Handed%20Recover.fbx)
- [x] [Cast One Handed Release](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Cast%20One%20Handed%20Release.fbx)
- [x] [Cast Two Handed Area Recover](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Cast%20Two%20Handed%20Area%20Recover.fbx)
- [x] [Cast Two Handed Area Release](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Cast%20Two%20Handed%20Area%20Release.fbx)
- [x] [Cast Two Handed Cancel](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Cast%20Two%20Handed%20Cancel.fbx)
- [x] [Cast Two Handed Channel](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Cast%20Two%20Handed%20Channel.fbx)
- [x] [Cast Two Handed Interrupted](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Cast%20Two%20Handed%20Interrupted.fbx)
- [x] [Cast Two Handed Prepare](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Cast%20Two%20Handed%20Prepare.fbx)
- [x] [Cast Two Handed Recover](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Cast%20Two%20Handed%20Recover.fbx)
- [x] [Cast Two Handed Release](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Cast%20Two%20Handed%20Release.fbx)
- [x] [Casual Look Around](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Casual%20Look%20Around.fbx)
- [x] [Celebrate](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Celebrate.fbx)
- [x] [Close Chest](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Close%20Chest.fbx)
- [x] [Close Door](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Close%20Door.fbx)
- [x] [Cold Shiver](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Cold%20Shiver.fbx)
- [x] [Comfort Shoulder](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Comfort%20Shoulder.fbx)
- [x] [Cough](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Cough.fbx)
- [x] [Death Collapse One Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Death%20Collapse%20One%20Handed.fbx)
- [x] [Death Collapse Two Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Death%20Collapse%20Two%20Handed.fbx)
- [x] [Death Collapse Unarmed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Death%20Collapse%20Unarmed.fbx)
- [x] [Disappointed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Disappointed.fbx)
- [x] [Discovery Reaction](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Discovery%20Reaction.fbx)
- [x] [Dismiss](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Dismiss.fbx)
- [x] [Downed Idle](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Downed%20Idle.fbx)
- [x] [Drink Potion](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Drink%20Potion.fbx)
- [x] [Dust Off](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Dust%20Off.fbx)
- [x] [Exhausted Idle One Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Exhausted%20Idle%20One%20Handed.fbx)
- [x] [Exhausted Idle Two Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Exhausted%20Idle%20Two%20Handed.fbx)
- [x] [Exhausted Idle Unarmed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Exhausted%20Idle%20Unarmed.fbx)
- [x] [Eye Rub](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Eye%20Rub.fbx)
- [x] [Fear Idle One Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Fear%20Idle%20One%20Handed.fbx)
- [x] [Fear Idle Two Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Fear%20Idle%20Two%20Handed.fbx)
- [x] [Fear Idle Unarmed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Fear%20Idle%20Unarmed.fbx)
- [x] [Follow Me](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Follow%20Me.fbx)
- [x] [Force Door](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Force%20Door.fbx)
- [x] [Give Item](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Give%20Item.fbx)
- [x] [Greeting](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Greeting.fbx)
- [x] [Ground Pickup](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Ground%20Pickup.fbx)
- [x] [Hands On Hips](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Hands%20On%20Hips.fbx)
- [x] [Harvest Herbs](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Harvest%20Herbs.fbx)
- [x] [Heal Ally Cancel](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Heal%20Ally%20Cancel.fbx)
- [x] [Heal Ally Channel](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Heal%20Ally%20Channel.fbx)
- [x] [Heal Ally Interrupted](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Heal%20Ally%20Interrupted.fbx)
- [x] [Heal Ally Prepare](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Heal%20Ally%20Prepare.fbx)
- [x] [Heal Ally Recover](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Heal%20Ally%20Recover.fbx)
- [x] [Heal Ally Release](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Heal%20Ally%20Release.fbx)
- [x] [Heal Self Cancel](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Heal%20Self%20Cancel.fbx)
- [x] [Heal Self Channel](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Heal%20Self%20Channel.fbx)
- [x] [Heal Self Interrupted](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Heal%20Self%20Interrupted.fbx)
- [x] [Heal Self Prepare](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Heal%20Self%20Prepare.fbx)
- [x] [Heal Self Recover](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Heal%20Self%20Recover.fbx)
- [x] [Heal Self Release](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Heal%20Self%20Release.fbx)
- [x] [Heavy Stagger One Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Heavy%20Stagger%20One%20Handed.fbx)
- [x] [Heavy Stagger Two Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Heavy%20Stagger%20Two%20Handed.fbx)
- [x] [Heavy Stagger Unarmed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Heavy%20Stagger%20Unarmed.fbx)
- [x] [Hug Initiator](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Hug%20Initiator.fbx)
- [x] [Hug Responder](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Hug%20Responder.fbx)
- [x] [Injured Idle](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Injured%20Idle.fbx)
- [x] [Investigate](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Investigate.fbx)
- [x] [Knockdown Get Up One Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Knockdown%20Get%20Up%20One%20Handed.fbx)
- [x] [Knockdown Get Up Two Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Knockdown%20Get%20Up%20Two%20Handed.fbx)
- [x] [Knockdown Get Up Unarmed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Knockdown%20Get%20Up%20Unarmed.fbx)
- [x] [Laugh](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Laugh.fbx)
- [x] [Listening](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Listening.fbx)
- [x] [Mining Finish](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Mining%20Finish.fbx)
- [x] [Mining Start](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Mining%20Start.fbx)
- [x] [Mining Strike](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Mining%20Strike.fbx)
- [x] [Neck Shoulder Stretch](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Neck%20Shoulder%20Stretch.fbx)
- [x] [Open Chest](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Open%20Chest.fbx)
- [x] [Open Door](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Open%20Door.fbx)
- [x] [Pain Flinch One Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Pain%20Flinch%20One%20Handed.fbx)
- [x] [Pain Flinch Two Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Pain%20Flinch%20Two%20Handed.fbx)
- [x] [Pain Flinch](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Pain%20Flinch.fbx)
- [x] [Point](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Point.fbx)
- [x] [Pull Door](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Pull%20Door.fbx)
- [x] [Read Scroll](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Read%20Scroll.fbx)
- [x] [Receive Comfort](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Receive%20Comfort.fbx)
- [x] [Receive Item](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Receive%20Item.fbx)
- [x] [Recruit](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Recruit.fbx)
- [x] [Refuse](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Refuse.fbx)
- [x] [Repair Finish](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Repair%20Finish.fbx)
- [x] [Repair Loop](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Repair%20Loop.fbx)
- [x] [Repair Start](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Repair%20Start.fbx)
- [x] [Revive Helper](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Revive%20Helper.fbx)
- [x] [Revive Recipient](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Revive%20Recipient.fbx)
- [x] [Salute](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Salute.fbx)
- [x] [Sand Lying Contact](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Sand%20Lying%20Contact.fbx)
- [x] [Sand Prone Enter](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Sand%20Prone%20Enter.fbx)
- [x] [Sand Prone Exit](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Sand%20Prone%20Exit.fbx)
- [x] [Sand Sit Enter](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Sand%20Sit%20Enter.fbx)
- [x] [Sand Sit Exit](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Sand%20Sit%20Exit.fbx)
- [x] [Sand Sitting Contact](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Sand%20Sitting%20Contact.fbx)
- [x] [Scratch Forearm](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Scratch%20Forearm.fbx)
- [x] [Search](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Search.fbx)
- [x] [Shrug](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Shrug.fbx)
- [x] [Sick Idle One Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Sick%20Idle%20One%20Handed.fbx)
- [x] [Sick Idle Two Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Sick%20Idle%20Two%20Handed.fbx)
- [x] [Sick Idle Unarmed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Sick%20Idle%20Unarmed.fbx)
- [x] [Smithing Finish](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Smithing%20Finish.fbx)
- [x] [Smithing Start](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Smithing%20Start.fbx)
- [x] [Smithing Strike](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Smithing%20Strike.fbx)
- [x] [Sneeze](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Sneeze.fbx)
- [x] [Speaking](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Speaking.fbx)
- [x] [Standing Stretch](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Standing%20Stretch.fbx)
- [x] [Standing Weight Shift](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Standing%20Weight%20Shift.fbx)
- [x] [Stunned Idle One Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Stunned%20Idle%20One%20Handed.fbx)
- [x] [Stunned Idle Two Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Stunned%20Idle%20Two%20Handed.fbx)
- [x] [Stunned Idle Unarmed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Stunned%20Idle%20Unarmed.fbx)
- [x] [Suspicious Look](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Suspicious%20Look.fbx)
- [x] [Table Pickup](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Table%20Pickup.fbx)
- [x] [Table Put Down](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Table%20Put%20Down.fbx)
- [x] [Thinking Idle](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Thinking%20Idle.fbx)
- [x] [Threat Fist](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Threat%20Fist.fbx)
- [x] [Threat Warning](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Threat%20Warning.fbx)
- [x] [Throw Consumable](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Throw%20Consumable.fbx)
- [x] [Tired Breathing](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Tired%20Breathing.fbx)
- [x] [Unlock Door](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Unlock%20Door.fbx)
- [x] [Wait Here](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Wait%20Here.fbx)
- [x] [Warming Hands](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Warming%20Hands.fbx)
- [x] [Wipe Brow](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Wipe%20Brow.fbx)
- [x] [Woodcutting Chop](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Woodcutting%20Chop.fbx)
- [x] [Woodcutting Finish](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Woodcutting%20Finish.fbx)
- [x] [Woodcutting Start](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Woodcutting%20Start.fbx)
- [x] [Yawn](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Interactions/Yawn.fbx)

### Locomotion

- [x] [Injured Walk](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Locomotion/Injured%20Walk.fbx)
- [x] [Sneak Enter](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Locomotion/Sneak%20Enter.fbx)
- [x] [Sneak Exit](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Locomotion/Sneak%20Exit.fbx)
- [x] [Sneak Idle](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Locomotion/Sneak%20Idle.fbx)
- [x] [Sneak Walk](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Locomotion/Sneak%20Walk.fbx)

### Magic Spell Pack

- [x] [standing 1H cast spell 01](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Magic%20Spell%20Pack/standing%201H%20cast%20spell%2001.fbx)
- [x] [Standing 1H Magic Attack 01](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Magic%20Spell%20Pack/Standing%201H%20Magic%20Attack%2001.fbx)
- [x] [Standing 1H Magic Attack 02](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Magic%20Spell%20Pack/Standing%201H%20Magic%20Attack%2002.fbx)
- [x] [Standing 1H Magic Attack 03](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Magic%20Spell%20Pack/Standing%201H%20Magic%20Attack%2003.fbx)
- [x] [Standing 2H Cast Spell 01](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Magic%20Spell%20Pack/Standing%202H%20Cast%20Spell%2001.fbx)
- [x] [Standing 2H Magic Area Attack 01](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Magic%20Spell%20Pack/Standing%202H%20Magic%20Area%20Attack%2001.fbx)
- [x] [Standing 2H Magic Area Attack 02](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Magic%20Spell%20Pack/Standing%202H%20Magic%20Area%20Attack%2002.fbx)
- [x] [Standing 2H Magic Attack 01](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Magic%20Spell%20Pack/Standing%202H%20Magic%20Attack%2001.fbx)
- [x] [Standing 2H Magic Attack 02](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Magic%20Spell%20Pack/Standing%202H%20Magic%20Attack%2002.fbx)
- [x] [Standing 2H Magic Attack 03](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Magic%20Spell%20Pack/Standing%202H%20Magic%20Attack%2003.fbx)
- [x] [Standing 2H Magic Attack 04](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Magic%20Spell%20Pack/Standing%202H%20Magic%20Attack%2004.fbx)
- [x] [Standing 2H Magic Attack 05](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Magic%20Spell%20Pack/Standing%202H%20Magic%20Attack%2005.fbx)

### Parkour

- [x] [Fence Jump](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Parkour/Fence%20Jump.fbx)
- [x] [Fence Leap](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Parkour/Fence%20Leap.fbx)
- [x] [Running Fence Leap](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Parkour/Running%20Fence%20Leap.fbx)

- [x] [One Handed Low Vault](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Parkour/One%20Handed%20Low%20Vault.fbx)
- [x] [One Handed Traversal Stow](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Parkour/One%20Handed%20Traversal%20Stow.fbx)
- [x] [One Handed Traversal Draw](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Parkour/One%20Handed%20Traversal%20Draw.fbx)
- [x] [Two Handed Low Vault](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Parkour/Two%20Handed%20Low%20Vault.fbx)
- [x] [Two Handed Traversal Stow](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Parkour/Two%20Handed%20Traversal%20Stow.fbx)
- [x] [Two Handed Traversal Draw](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Parkour/Two%20Handed%20Traversal%20Draw.fbx)
- [x] [Shield Low Vault](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Parkour/Shield%20Low%20Vault.fbx)
- [x] [Shield Traversal Stow](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Parkour/Shield%20Traversal%20Stow.fbx)
- [x] [Shield Traversal Draw](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Parkour/Shield%20Traversal%20Draw.fbx)

- [x] [Ledge Mantle](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Parkour/Ledge%20Mantle.fbx)
- [x] [Low Vault](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Parkour/Low%20Vault.fbx)
- [x] [Side Vault](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Parkour/Side%20Vault.fbx)
- [x] [Side Vault Left Hand](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Parkour/Side%20Vault%20Left%20Hand.fbx)
- [x] [Beam Idle Left One Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Parkour/Beam%20Idle%20Left%20One%20Handed.fbx)
- [x] [Beam Idle Left Two Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Parkour/Beam%20Idle%20Left%20Two%20Handed.fbx)
- [x] [Beam Idle Left Unarmed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Parkour/Beam%20Idle%20Left%20Unarmed.fbx)
- [x] [Beam Idle Right One Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Parkour/Beam%20Idle%20Right%20One%20Handed.fbx)
- [x] [Beam Idle Right Two Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Parkour/Beam%20Idle%20Right%20Two%20Handed.fbx)
- [x] [Beam Idle Right Unarmed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Parkour/Beam%20Idle%20Right%20Unarmed.fbx)
- [x] [Beam Trot One Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Parkour/Beam%20Trot%20One%20Handed.fbx)
- [x] [Beam Trot Two Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Parkour/Beam%20Trot%20Two%20Handed.fbx)
- [x] [Beam Trot Unarmed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Parkour/Beam%20Trot%20Unarmed.fbx)
- [x] [Beam Turn Left One Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Parkour/Beam%20Turn%20Left%20One%20Handed.fbx)
- [x] [Beam Turn Left Two Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Parkour/Beam%20Turn%20Left%20Two%20Handed.fbx)
- [x] [Beam Turn Left Unarmed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Parkour/Beam%20Turn%20Left%20Unarmed.fbx)
- [x] [Beam Turn Right One Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Parkour/Beam%20Turn%20Right%20One%20Handed.fbx)
- [x] [Beam Turn Right Two Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Parkour/Beam%20Turn%20Right%20Two%20Handed.fbx)
- [x] [Beam Turn Right Unarmed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Parkour/Beam%20Turn%20Right%20Unarmed.fbx)
- [x] [Beam Walk One Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Parkour/Beam%20Walk%20One%20Handed.fbx)
- [x] [Beam Walk Two Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Parkour/Beam%20Walk%20Two%20Handed.fbx)
- [x] [Beam Walk Unarmed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Parkour/Beam%20Walk%20Unarmed.fbx)
- [x] [Beam Wobble One Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Parkour/Beam%20Wobble%20One%20Handed.fbx)
- [x] [Beam Wobble Two Handed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Parkour/Beam%20Wobble%20Two%20Handed.fbx)
- [x] [Beam Wobble Unarmed](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Parkour/Beam%20Wobble%20Unarmed.fbx)
- [x] [Ledge Catch](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Parkour/Ledge%20Catch.fbx)
- [x] [Ledge Climb Up](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Parkour/Ledge%20Climb%20Up.fbx)
- [x] [Ledge Drop Down](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Parkour/Ledge%20Drop%20Down.fbx)
- [x] [Ledge Hang Free Idle](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Parkour/Ledge%20Hang%20Free%20Idle.fbx)
- [x] [Ledge Hang Idle](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Parkour/Ledge%20Hang%20Idle.fbx)
- [x] [Ledge Inner Corner Left](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Parkour/Ledge%20Inner%20Corner%20Left.fbx)
- [x] [Ledge Inner Corner Right](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Parkour/Ledge%20Inner%20Corner%20Right.fbx)
- [x] [Ledge Let Go](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Parkour/Ledge%20Let%20Go.fbx)
- [x] [Ledge Lower Down](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Parkour/Ledge%20Lower%20Down.fbx)
- [x] [Ledge Outer Corner Left](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Parkour/Ledge%20Outer%20Corner%20Left.fbx)
- [x] [Ledge Outer Corner Right](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Parkour/Ledge%20Outer%20Corner%20Right.fbx)
- [x] [Ledge Shimmy Free Left](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Parkour/Ledge%20Shimmy%20Free%20Left.fbx)
- [x] [Ledge Shimmy Free Right](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Parkour/Ledge%20Shimmy%20Free%20Right.fbx)
- [x] [Ledge Shimmy Left](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Parkour/Ledge%20Shimmy%20Left.fbx)
- [x] [Ledge Shimmy Right](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Parkour/Ledge%20Shimmy%20Right.fbx)
- [x] [Ledge Step Up](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Parkour/Ledge%20Step%20Up.fbx)
- [x] [Wall Climb Down](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Parkour/Wall%20Climb%20Down.fbx)
- [x] [Wall Climb Leap](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Parkour/Wall%20Climb%20Leap.fbx)
- [x] [Wall Climb Left](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Parkour/Wall%20Climb%20Left.fbx)
- [x] [Wall Climb Right](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Parkour/Wall%20Climb%20Right.fbx)
- [x] [Wall Climb Up](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Parkour/Wall%20Climb%20Up.fbx)
- [x] [Wall Hold Idle](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Parkour/Wall%20Hold%20Idle.fbx)

### Swimming

- [x] [Swimming](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Swimming/Swimming.fbx)
- [x] [Treading Water](../Project%20Eternity/Project%20EternityContent/Life%20Sim/Characters/Animations/Swimming/Treading%20Water.fbx)

## Source and update history

- [Original animation checklist PDF](Life%20Sim%20Animation%20Checklist.pdf): 2026-11-16 audit; preserved unchanged.
- Original design sources: [RPG Game Design.pdf](../RPG%20Game%20Design.pdf) (pages 1-11) and [Game Stuff.txt](../Game%20Stuff.txt). No new design scope was inferred during conversion.
- 2026-11-18: migrated all 85 requirements to Markdown; reconciled authored assets and selected integration paths; added the full source FBX inventory, sand/rig follow-up, current magic queue and unresolved quality notes.
- 2026-11-18: authored two-handed area Release and Recover, sharing the existing two-handed handoff poses. Added source scenes, authoring notes and native continuity/contact checks; gameplay integration remains open.
- 2026-11-18: authored the six-clip self-healing set with a breathing channel and matched completion/cancel/interruption branches. Added editable scenes and authoring notes. Ally/creature healing and gameplay integration remain open.
- 2026-11-18: authored the six-clip ally-healing set and added a native preview with Forest Girl as the standing recipient. Recipient uses her existing idle; no recipient reaction or health effect was added. Creature/low-target variants and gameplay integration remain open.
- 2026-11-18: prioritized base locomotion. Added synchronized walk/run/sprint clips and actual-distance playback in overworld, tiled-map and dungeon pose paths; normalized diagonal input; added Shift+Alt sprint, stance anchors and stopping steps. Fixed elbow-plane flips, hip reach, crouch-exit handoff and target-rig idle/leg scaling. Updated the combat stride test fixture to explicitly install its required behavior. Directional/armed movement and terrain review remain open.
- 2026-11-18: revised walking arms after user review: shoulder-driven pendulum swing with a steady relaxed elbow bend, replacing the constant-height hand targets that flexed the elbows. Previous walk FBX/Blender source saved in `.tools/backups/walk-pendulum-20261118`. Both native playback cases (Vampire Slayer and Forest Girl) and Debug/Release builds passed. [Updated preview](../.tools/life-sim-blender/locomotion/Walk%20pendulum%20arms.mp4).
- 2026-11-18: added left/right/backward walk and run cycles, diagonal direction blending, camera-facing RMB controls in overworld and dungeon, directional speed limits and free-foot clearance during reversals. Preserved approved forward clips. Updated control hints and verified the new clips in both deployments.
- 2026-11-18: added left/right turn and pivot templates, adaptive stationary stepping, moving reversal braking, stable knee guides and toe-off transitions. Unified dungeon camera heading with normal steering and separated a braking pause from standing-turn ownership.
- 2026-11-18: added dedicated left/right standing turnaround templates with a shoulder glance, smooth half-turn heading profile and longer planted steps. Movement, camera release and pose changes cancel the sequence. Preserved the earlier moving pivot path and added native interruption/retargeted-rig coverage.
- 2026-11-18: added six jump/air/landing templates and shared support-driven jump presentation. Added a short grounded takeoff, restored grounded pose on contact, rejected unsupported jump requests, preserved the standing render offset in flight, and prevented shallow-water buoyancy from cancelling takeoff. Existing jump velocity/gravity remain unchanged. Added native two-rig and 30Hz dungeon coverage, editable scenes and authoring notes.
- 2026-11-18: added six forward walk/run/sprint start/stop body templates over the distance-driven gait and adaptive foot support. Retained gait arm swing; new movement and jumping interrupt the transitions. Continued running after landing or a pivot does not replay a standing start. Separate lateral/backward and armed variants remain.
- 2026-11-18: added five one-handed melee carry clips and editable scenes. Masked only the right shoulder/arm/hand, retaining shared body motion and free-arm swing. Connected overworld, tiled-map and dungeon pose paths, including built-in Forest Girl idle names; attacks and reactions retain ownership even while airborne. Added native grip, finger, wrist/elbow, clearance and ownership checks.
- 2026-11-18: corrected the one-handed sword carry to point forward and lowered the grip to preserve wrist alignment; previous source clips/scenes are backed up. Added five two-handed carry clips, shared equipment-layer selection and supporting-arm contact correction. Existing body movement and combat pose ownership remain.
- 2026-11-18: corrected the sword cutting plane with a quarter-turn in its grip configuration, added a persistent Sword item using that configuration and verified actual equipment loading. Added blade-face checks and refreshed the native previews; the approved animation poses remain unchanged.
- 2026-11-18: added five shield-side carry clips and editable scenes over the approved sword movement. Connected the heater-shield profile/model to HasShield and the shared renderer; added front-facing/contact/clearance checks and equipment-removal coverage. Shield combat rules and active-defense animations remain separate.
- 2026-11-18: added twelve armed-sneak clips and editable scenes for one-handed, two-handed and sword/shield idle, walk, enter and exit. Connected phase-driven arm carries and corrected the moving-exit foot handoff. Six armed cases and ten regression cases passed; both builds and all 236 deployed clip hashes verified. Native three-version preview is ready for visual review.
- Costume swaps and passive perks generally share sets. Defense auras, life steal, disguise, stationary invisibility and point bonuses primarily need presentation feedback. Undecided shooter costumes/bonuses have no assigned clip count.

- 2026-11-18: added nine armed traversal clips and editable scenes. Walking vaults retain gear; running vaults and high mantles free support hands through stow/retrieve phases. Added body sockets, carry transition blending, interruption recovery and native previews. Twelve native traversal cases and 28 regression/refit cases passed (36 distinct cases). Both builds and all 245 deployed clip hashes verified; native preview ready for visual review.

- 2026-11-18: added Fence Jump and its editable source, thin-fence/open-rail detection, full-cylinder ballistic clearance, supported landing and planted foot correction for retargeted rigs. Existing equipped air carries keep gear held. All 30 targeted cases passed; both builds and all 246 deployed clip hashes verified. Native preview ready for visual review.

- 2026-11-18: added Fence Leap and Running Fence Leap, selected by approach speed. Added forward stride cycling, quicker running push/recovery and longer low-fence reach. Corrected running entry by blending from the preceding pose and anchoring its support foot. All 41 distinct targeted cases pass, including six running entry rechecks; Debug/Release builds and all 248 deployed clip hashes verified. Standing/walking/running native preview is ready for visual review.

- 2026-11-18: corrected fence traversal after the user clarified they wanted hand-supported parkour. Reused the approved Side Vault body clip with standing/walking and running pacing, fixed right-hand support and existing equipment stow/retrieve. Removed airborne fence selection. Added rail-loss and side-clearance cancellation, retargeted foot clearance and a full .40s landing to avoid rushing the knee transition. All 44 distinct targeted cases pass; both builds and 248 deployed clip hashes verified. Native standing/walking/running preview ready for visual review.

- 2026-12-22: audited every encounter attack, action and movement against the clips, and added the six melee Strikes with Melee Strike Motion.cs. All 18 targeted checks and four existing dungeon and walk animation checks passed, and all 783 weapon files play the clip and contact they should. Debug build and clips deployed; the clips are also in Release, whose code was not rebuilt.
- 2026-12-22: connected encounter spells to six casting motions; rebuilt the locomotion set from capture data at the game's body scale; new carry holds in `Tools/Blender/carry_poses.py`; re-seated the five armed Strikes on them; eased foot placement on treads and risers (`Foot Plant.cs`); kept the shield on guard in combat motions (`Weapon Locomotion.cs`, `Shield Leg Clearance.cs`).
- 2026-12-22: added Leap, the shots and reloads, throws and their catch, creature attacks, Fly Hover and Fly Forward, the condition Stances and the models of what flies, with Leap Motion.cs, Ranged Strike Motion.cs, Character Projectiles.cs, Flying Pose Motion.cs and Condition Idle Motion.cs. Every Strike of an encounter now goes through a swing. Jump Motion.cs no longer folds the legs for the frame before a landing. The shield now shows with any one-handed weapon, model or not, since only a two-handed weapon or a bow takes the shield arm.
- 2026-12-27: added 113 whole-body clips (rolls, slide, crawling, high and low cover, ledges and wall climbing, beams, lunges, ambushes, leaping strikes), written by `Tools/Blender/body_motion.py` and its six `create_*` scripts; see `Tools/Blender/Whole body moves authoring.txt`. The game now plays crawling when prone or under a low ceiling, the slide of a runner into a low passage, the roll of Tumble Through, Take Cover beside a wall, the hold on a wall, the lunge, the ambush and its victim, and the leap made to Strike, with Crawl, Slide, Roll, Cover and Wall Hold Motion.cs. Checked with 66 cases in Life Sim Whole Body Motion Tests.cs, in the game's rendering, and in a live encounter for the crawl, the roll and the lunge; the leap made to Strike and cover were not seen in a live encounter. Nothing plays the ledge, climbing, beam, cover walk and look, and belly roll clips yet, nor a roll or slide by key (done the same day, below).
- 2026-12-27: a player rolls (X), slides (Ctrl while running), lies down, crawls, rolls aside and gets up (Z, X with a side) and cuts any of these with a jump (Space), outside of fights, with Ground Moves.cs; a key pressed .2 second early counts. On a pad: B rolls, the right stick pushed in crouches or slides, both lie down, the left stick runs. The physics body is as low as its pose, so a crouched body goes under .88 m and a crawling one under .38 m, and neither rises without room. Each motion has its own blend time (Motion Ease.cs). The 24 ground clips were made again: straight legs at rest, and no limb that flips in one frame. Checked with 33 cases in Life Sim Ground Moves Tests.cs, in the game's rendering and in the live game with real keys.
- 2026-12-27: a player hides behind a wall with F (the left shoulder of a pad), outside of fights, with Cover Moves.cs: the character goes to a wall up to 2.4 m ahead or 1.1 m around, leans its back on it, goes along it and on to a wall that meets it, looks past its end when it is steered there and over its top when it is steered to it, and leaves it when it is steered away, rolls or jumps over it. Its posture follows the measured height of the wall, from .72 m (Cover Pose.cs blends the two nearest of Tucked, Low and High), and so does Take Cover in a fight. The camera goes along with the look, and the first person sees from the head. A fight in turns that starts there starts with the cover taken. 27 new clips and the 45 others made again. Checked with 23 cases in Life Sim Cover Moves Tests.cs, in the game's rendering, and against a building in the live game.
