# Power-ups

Power-ups are **stored** on the profile (`PlayerProfile.powerups`), so they carry over from level to level and system to system. Storage holds one power-up per owned sphere whose recipe circles are all filled (see *Recipe circles*). Void starts complete, so a new player stores 1. Fire starts with its one gold circle (Spark + Oil) empty, so finding that recipe adds a second slot. A power-up earned with storage full is lost. Each copy fills its own storage slot: two stored Lasers take two. A level has **slots** to the left of the cannon, level with the ammo chamber row. In setup, the player assigns stored power-ups to those slots for that level.

## Slots

- **How many:** players start with **one** slot (`PowerupCatalog.startingSlots`). Each owned slot upgrade adds one, up to **three** (`maximumSlots`). `ProfileService.PowerupSlots` is the one rule for how many slots a player has. Setup and gameplay both use it.
- **Slot upgrades:** two upgrades (see *Upgrades* below) each add a slot, in any order:
  - **Tools + Tools** (`Data/Upgrades/powerup-slot-tools.asset`);
  - **Technology + Technology** (`powerup-slot-technology.asset`).
- **Frames:** an empty slot shows the red-light frame (`Art/Cannon/powerup-slot-v1.png`). A slot with a power-up shows the green-light frame (`powerup-slot-green-v1.png`) with the power-up's sphere inside, or its icon when it has no sphere of its own (the Mirror Shot). Both frames share one 256×256 canvas, so the frame never shifts when it changes.

## Setup

Setup's **Chosen Spheres** panel has a **Power-ups** row along its bottom, with one frame per owned slot (`LevelPrepPowerups`). On wide screens the heading sits beside the frames on one line; on narrow ones it sits above them. The chosen-sphere slots fill the rest of the panel, in whichever grid makes them largest.
- **Choosing, the way spheres are chosen:** the collection panel's **View Powerups** button (upper left) switches its list to the stored power-ups. The heading becomes **Powerups** and the button **View Spheres**, which switches back. The category tabs become **All, Ammo, Gear, Events** (`PowerupCategory`), each view opening on All.
  - One tile per stored power-up type, alphabetical, showing its sphere (Ammo) or icon (`PowerupDefinition.icon`, for the Mirror Shot, Gear and Events) and how many are stored. With nothing stored the list says so.
  - A level may hold several copies of one power-up, up to how many are stored. Clicking a tile puts another copy in the first empty slot and shows its check, with the chosen count (**×2**) beside it once there's more than one. When no more can go in (every stored copy is chosen, or no slot is free), the next click takes all its copies out.
  - Clicking a filled slot empties it, and later slots move up, like the chosen spheres. Clicking an empty slot opens the power-up list.
  - The two lists share one panel, one set of tabs and one filter (`LevelPrepCategories`: `SetupCollectionView`, `ShowCollection`).
- **New power-up dots:** each power-up stored by an award is marked new (`PlayerProfile.newPowerups`, added in `ProfileService.GrantPowerup`; DEV's starting stock isn't). It need not be a type never seen before: a second Bomb is new too. While any is marked, **View Powerups** has a small red dot in its upper-right corner, and so does each marked power-up's tile. Opening the power-up list counts as looking, so the marks are cleared from the profile then and leaving setup keeps them cleared; leaving without opening it keeps them. On screen the dots stay until a marked tile is clicked or the list is switched back to the spheres, which hides every dot. A Time Warp that undoes an award unmarks a power-up no longer stored. The dot is `NoticeDot` (one runtime 64 px circle); its colour, size and inset are `PowerupCatalog.newMarkerColor`, `newMarkerSize` and `newMarkerInset`.
- **Begin:** hands the assignment to the level (`GameSession.PrepareLoadout`). A retry keeps the same assignment.
- **Nothing is spent by assigning.**

## Using them

- **Firing:** clicking or tapping a slot loads its power-up's sphere (`PowerupDefinition.ammo`) into the cannon, without firing. That power-up is **spent from storage** (`ProfileService.SpendPowerup`), and the slot empties. The sphere it displaced slides into the first ammo chamber and every chamber's sphere moves one place back (`AmmoRing.Push`); the last chamber's sphere waits, unseen, behind the line and comes forward as it advances. So the displaced sphere is the next shot. With no chambers it still loads next. A sphere in the line whose type has left the board is replaced, as in any chamber.
- **Power-ups never enter the chambers:** choosing another power-up while one is loaded sends the loaded one back to its own slot and to storage (`ProfileService.ReturnPowerup`); the new one takes the cannon, and the line, already holding the displaced ammo, doesn't move. The chamber won't swap a loaded power-up out (Space or a chamber click does nothing).
- **Putting one back:** clicking an empty slot while a power-up is loaded puts it back in that slot and in storage, and the ammo it displaced returns to the cannon (`AmmoRing.TakeFront`, the reverse of `Push`): each chamber's sphere moves forward one place and the one waiting behind the last chamber comes back into sight.
- **One a round** (`EcoSphereRoundActivation`): only one power-up can be used each round. Loading one (Ammo, or a rider such as the Mirror Shot), using an Event or Gear, or a Time Warp is the round's activation; every other slot is dimmed (`PowerupCatalog.unavailableTint`) and clicking it does nothing until the round passes (a shot, or Orbit's passed round). A loaded power-up not yet fired can still be put back or swapped for another loaded one: it returns to storage, which frees the round. Lasting ones (Stasis, Wormhole, Illuminate, Scope, Needle Shot) carry on into later rounds, where another power-up can be used alongside them. A Time Warp counts as the activation of the round it goes back to.
- **Unused:** an assigned power-up that isn't fired simply stays in storage.
- **Slot clicks:** a power-up slot takes the click instead of the cannon, the same way the ammo chamber does.
- **Retries after firing:** if a retry's assignment names more of a power-up than storage still holds, the extra slots start empty.
- **Events** don't load: clicking one makes it happen (after its `confirmPrompt`, when it has one), and it is spent from its slot and storage (`EcoSphereTimeWarp`). An Event that can't happen yet is dimmed in its slot (`PowerupCatalog.unavailableTint`), and clicking it does nothing.

## The Bomb

The **Bomb** (`bomb.asset`, Ammo) loads the Bomb sphere (`SphereRole.Bomb`), a flat badge drawn from `Art/Powerups/bomb-ammo-v1.png`.
- **Explodes on attaching:** the moment it attaches it destroys itself and every sphere within its blast range (`SphereDefinition.blastRange`, 1 = the six touching it). Nothing it touches reacts first: no match, smog clearing or crystal strike.
- **What it destroys:** everything in range except the core, including infested spheres (their aliens are knocked off), Lasers and other power-up spheres, snowballs and natural spheres.
- **No reward:** blasted spheres are lost the way broken or eroded ones are (`LoseSphere`): no points, no elements, no voice. Whatever the blast cuts off from the core then falls away as an ordinary breakaway, with its usual points and elements.
- **The rest of the turn:** it counts as a shot with no match, except that a blast that destroys smog-covered spheres keeps the smog from spreading. Like the Laser, it never uses a shot on Depletion worlds.
- **The explosion** (`BlastEffect`, `Data/Effects/explosion.asset`): nine 84 px frames from `Art/Effects/explosion-sheet-v1.png`, played once in front of the board at 18 frames a second, with `Audio/explosion.mp3`. The sound may run on after the last frame. `BombTools` sizes each frame (`diameters`) so the first frame's fireball is about nine-tenths of a sphere wide. Any Bomb-role sphere can use its own `BlastEffect`.
- **Earned from:** Volcano and Meteor (their `powerup`), per the catalog blueprint.

## The Landmine

The **Landmine** (`landmine.asset`, Ammo) loads the Landmine sphere: a Bomb-role sphere whose `blastTrigger` is `WhenTouched` (the Bomb's is `OnAttach`). It is a flat badge drawn from `Art/Powerups/landmine-ammo-v1.png`.
- **Waits where it lands:** it attaches like any sphere that can't match and stays put.
- **Set off by** a later shot that lands touching it, or an alien from the hive landing on it. A Brick shot lands beside it rather than smashing it (`resistsSmash`), so that sets it off too.
- **The fuse:** `fuseSound` (`Audio/landmine.mp3`) plays and its gold face flashes `fuseFlashes` (4) times, evenly across the sound, drawn from `fuseFlash` (`Art/Powerups/landmine-flash-v1.png`, the face lit pale gold in the badge's own framing). When the sound ends it explodes.
- **The explosion follows the Bomb's rules,** with the same explosion, sound and range: it destroys itself and everything touching it but the core, the shot that set it off included, for no points or elements. What that cuts off falls away as a normal breakaway, and the shot's own match never happens.
- **Several at once:** a shot touching two Landmines sets off both; their fuses play together.
- **Not chained:** a Landmine caught in another blast is destroyed without exploding.
- **Earned from:** Swamp and Reptile (their `powerup`), per the catalog blueprint.

## The Time Bomb

The **Time Bomb** (`time-bomb.asset`, Ammo) loads the Time Bomb sphere: a Bomb-role sphere whose `blastTrigger` is `AfterTurns`. It is a flat badge drawn from `Art/Powerups/timebomb-ammo-v1.png`.
- **Counts down:** it attaches and waits, showing the turns left in orange digits on its dark face (`countdownTurns` 3, `countdownSize`, `countdownColor`), drawn upright like the Laser's. Its countdown is the Laser's `TurnCountdown`: the turn it attaches on doesn't count, and each later turn's end takes one off, lost shots included.
- **Explodes after the third turn,** at that turn's end (`ResolveCountdowns`, where the Laser fires), by the Bomb's rules and with its explosion and sound, but **two rings wide** (`blastRange` 2): everything within two steps but the core is lost for no points or elements, and what that cuts off falls away as a normal breakaway. The explosion is drawn at twice the Bomb's width (`PlayBlast` scales with the range), and it doesn't make the smog spread again, as the shot already had its turn.
- **Late-game reach** makes up for the wait.
- **Earned from:** Oil and Coal (their `powerup`), per the catalog blueprint.

## The Prismatic Shot

The **Prismatic Shot** (`prismatic-shot.asset`, Ammo) loads the Prismatic sphere (`SphereRole.Wildcard`). It is drawn as a flat badge from `Art/Powerups/prismatic-shot-ammo-v1.png`, its gem turning clockwise (`SphereDefinition.badgeSpin`, 45° a second; any badge can turn), and its aiming line shows the spectrum.
- **A wild card:** every sphere treats it as its own type (`SphereDefinition.MatchesAnyType`, `SphereCatalog.SameType`). In `BoardRules.MatchFrom` it joins any type's group and links groups through itself; landing, it matches with every type it touches (each group of three or more, e.g. Fire + Prismatic + Fire). Deflectors such as Crystal let it attach as their own type.
- **Its own traits stay its own:** it never takes on a neighbour's infestation or snowball, it can't be frosted or frozen itself, and it has no field (a Magnet group doesn't count it), no power-up award and no voice. Infested spheres and snowballs never match through it, and only spheres that can match (element spheres) count: a Laser never joins.
- **Wild cards alone never match**, but they count toward a type's three (Fire + two wild cards is a match).
- **No match:** it stays where it landed as a wild card, until a later match takes it along.
- **Gives nothing itself:** it counts toward the match size, so the real spheres score at the bigger match's rate, but it adds no points, elements or voice points of its own (`SphereDefinition.Scores`, `Contributes`), matched or falling.
- **Never ammo:** it isn't an ammo sphere, so the cannon and chamber never load it from the board.
- **Earned from:** Rainbow and Crystal (their `powerup`), per the catalog blueprint.

## The Morph

The **Morph** (`morph.asset`, Ammo) loads the Morph sphere (`SphereRole.Morph`, `SphereDefinition.TakesTargetType`). It is drawn as a flat badge from `Art/Powerups/morph-ammo-v1.png`, turning clockwise like the Prismatic Shot's gem.
- **Becomes what it hits:** the moment it attaches it becomes the type of a sphere it touches, with that sphere's surface and icon, and plays its `morphSound` (`Audio/morph.mp3`). From then on the shot is that sphere: it matches, erodes, strikes deflectors and scores exactly as a shot of that type would (`EcoSpherePrototype.ResolveMorph`).
- **Which sphere:** `MorphRules.Choose` tries the spheres it touches in the order it was heading at them, most directly ahead first, and takes the first with a type to take. Infested and smog-covered spheres count (it takes the type underneath, not the alien or the cloud).
- **Passed over:** the core, power-up spheres (anything that can't match, Prismatic Shots included) and snowballs, which have lost their type. If that's all it touches, it crumbles away with its `morphFailSound` (`Audio/sandfall.mp3`), giving nothing, and the turn goes on like a lost shot.
- **Deflectors** such as Crystal let it attach, as it takes their type.
- **Gives nothing as itself** and is **never ammo**.
- **Earned from:** Mud and Spirit (their `powerup`), per the catalog blueprint.

## The Plasma Beam

The **Plasma Beam** (`plasma-beam.asset`, Ammo) loads the Plasma Beam sphere (`SphereRole.Beam`, `SphereDefinition.FiresBeam`). It is drawn as two copies of `Art/Powerups/plasma-beam-ammo-v1.png` on top of each other (`twinBadge`): one turns clockwise, the other counterclockwise at the same speed (`badgeSpin` 120° a second, `TwinBadgeRotation`), in the cannon, the slots and the setup previews.
- **Fires a beam, not itself:** the sphere stays in the cannon. A straight line runs from the muzzle along the aim, with no ricochet, and stops at the core, a wall or the ceiling (`LaserDistance`, with drones not stopping it). The aim guide shows that one line.
- **Grows, then fades:** the line starts thin, grows to its widest (`beamWidth`, 0.35 of a sphere's width) over `beamGrowSeconds` (0.5 s), then shrinks away for the rest of `beamSound` (`Audio/plasma-beam.mp3`), so the whole lasts as long as the sound. Then the sphere is spent and the turn goes on.
- **Destroys its line:** every sphere the beam's sphere-wide path touches is lost for no points or elements (`LoseWithoutReward`, as a blast is). What that cuts off falls away as a normal breakaway, scoring and giving elements (`ResolveAfterLoss`).
- **Drones:** a Defense Grid drone in its path is knocked to the side, out of the beam, to the drone hit sound; it doesn't stop the beam (see Modifiers.md, Defense Grid).
- **Gives nothing itself** and is **never ammo**.
- **Earned from:** Plasma (its `powerup`). Technology and Robot awarded it before Plasma existed; they award nothing now.

## The Arc Beam

The **Arc Beam** (`arc-beam.asset`, Ammo) loads the Arc Beam sphere (`SphereRole.Arc`, `SphereDefinition.StrikesIsolated`).
- **Flickers:** its flat badge cycles at random through its three spark pictures, `Art/Powerups/arc-beam-ammo-frame-{1,2,3}-v1.png`. Each shows for 0.08 to 0.18 s and appears at a random angle, never the same picture twice running (`badgeFrames`, `badgeFrameSeconds`, `badgeFrameRandomAngle`, shared by the level and setup through `BadgeFlicker`). The pictures are listed in `SphereCatalogTools.BadgeFrameArt`, and the first is its icon.
- **Crackles once as it loads:** `Audio/electricity.mp3` plays once when it is loaded into the cannon (`loadSound`, played by `PlayLoadSound` for any power-up that has one). The flickering itself is silent.
- **Matches one type, then goes:** when the shot hits, it settles into the cell beside it and takes the type of the one touching sphere it was heading at most directly (`MorphRules`, the Morph's choice). Unlike the Prismatic Shot, which matches every type it touches, it matches only that type: hitting two Air it counts as Air and matches with them, scoring as an Air sphere. Once its match has resolved, the shot is destroyed, matched or not.
- **Then arcs:** erratic blue-and-white arcs (`arcColor`, `arcCoreColor`) leap from the sphere it hit (or from where the shot was, if its match took that sphere) to every **isolated** sphere of that type left on the board: one with no neighbour of its own type (`ArcRules`). The electricity sound (`arcSound`) plays once as the shot hits; then the nearest is struck first, `arcStagger` apart, each strike playing it again. A sphere in a group of two or more is spared, the hit one included; an isolated hit sphere is struck too.
- **Destroyed for nothing:** each struck sphere is lost when its arc ends (`arcSeconds`), giving no points or elements (`LoseWithoutReward`, as blasts and beams). What the match and the arcs cut off falls away as one normal breakaway and scores (`ResolveAfterLoss`, which keeps the match's points).
- **What counts:** aliens and smog don't hide the type underneath. Snowballs have lost their type, so they are never struck and never keep a sphere company. With no type to take (only the core, power-ups or snowballs touching where it settles), or with no match and nothing isolated, it fizzles with a single spark and the hit's sound, destroying nothing. A snowball in its path shatters and it flies on, as any shot does.
- **Gives nothing itself** and is **never ammo**.
- **Earned from:** Lightning and Storm (their `powerup`), per the catalog blueprint, and Spark.

## The Mirror Shot

The **Mirror Shot** (`mirror-shot.asset`, Gear: it doesn't change the ammo's type) has no sphere of its own: clicking it loads it onto the cannon's ammo like an Ammo power-up (`RidesAmmo`, so not `ActsWhenUsed`), and it copies that ammo (`PowerupDefinition.CopiesAmmo`, `EcoSphereShotCopies`). Its slot shows its icon, `Art/Powerups/mirror-shot-gear-v1.png`.
- **Loads beside the ammo:** clicking its slot loads it like any power-up (spent from storage, its slot emptying), but it displaces nothing. The ammo stays in the cannon, drawn as two smaller copies side by side across the aim, touching (`shotCopies` 2, `cannonCopyScale` 0.5), and the chambers don't move.
- **Back to its slot:** clicking an empty slot puts it back there and in storage, leaving the ammo single. Choosing another power-up does the same before that one loads as usual. Choosing the Mirror Shot while another power-up is loaded sends that one back, its displaced ammo returning to the cannon, then copies that ammo.
- **Chamber swaps still work:** with it loaded, Space or a chamber click swaps the ammo as usual; the Mirror Shot stays loaded and copies the new ammo.
- **Two in flight:** firing sends out two full-size copies, conjoined: side by side across the aim, touching, moving as one. Walls, drones and deflectors turn the pair together, and the copies keep their places, so the pair is wider than one sphere and meets walls sooner, changing its ricochet angles. Whichever copy touches something first is the shot from then on, and everything that happens to any shot happens to it. When it attaches as itself, the other attaches beside it in the same moment (the free cell beside it nearest the copy), so both touch things and match together: fired at a matching pair, all four clear. Otherwise (a Bomb exploding, falling out the bottom, or no free cell beside it) the other waits where it is until that resolves, then flies on in the same direction as the same type.
- **One shot:** on limited-ammo worlds the pair spends a single shot.
- **Ends with the level:** a copy still waiting to fly when the level ends is removed.
- **Earned from:** Glass and Water (their `powerup`), per the catalog blueprint.
- **Not yet:** the aim guide still traces a single sphere's path from the centre of the pair.

## Time Warp

**Time Warp** (`time-warp.asset`, Events, `rewindsShot`) undoes the last shot (`EcoSphereTimeWarp`).
- **Its slot:** a pocket watch (`Art/Powerups/time-warp-watch-v1.png`) with hour and minute hands (`time-warp-hour-hand-v1.png`, `time-warp-minute-hand-v1.png`) turning about the dial's centre (`handsCenter`, below the art's middle because of the crown). The hour hand moves forward an hour (`hourDegreesPerShot` 30) after each shot fired while it is in a slot. Setup's tile and slot show the watch with its hands at 12.
- **Asking first:** clicking it opens "Activate Time Warp?", centred on the screen, with Cancel and Confirm (`TutorialPopup.Confirm`, the level popup). The game pauses and the clock ticks (`promptLoop`, `Audio/clock-ticking.mp3`) until either is clicked. Cancel changes nothing.
- **Confirmed:** the time-warp sound plays (`useSound`). Every watch's minute hand makes one turn counterclockwise (`rewindMinuteTurns`) and its hour hand rolls back an hour, while the last shot plays out in reverse (`rewindSeconds`, 1.6 s): matched spheres reform, breakaways fall back, the cluster turns back and the shot flies back into the cannon. Then the Time Warp is spent.
- **What goes back:** the level returns to the moment the shot was fired:
  - the board and its marks (aliens, smog, frost, snowballs) and each sphere's damage, countdown and laser facing;
  - the score, elements and the counts behind them;
  - the cannon's sphere, the chambers' line, the slots and storage. A power-up the shot earned is taken back, and one loaded since goes back to its slot.
  - Depletion's count, the Hive's egg and waiting alien, Starfall's rows and countdown, and Bloom and Chaos's turn counts.
- **What carries on:** effects (blasts, beams, bursts) aren't reversed. Chance carries on: the next ammo drawn and the Chaos, Smog, Ice Age and Bloom dice can come out differently. Defense Grid drones keep moving in real time.
- **How:** while a slot holds a Time Warp, each shot is captured as it is fired. Each part of the level a shot can change contributes a capture that returns how to put itself back (`Capture…` in its own partial). The shot is also filmed (`ShotRecording`: every board sphere's and the shot's pose each frame until the next shot is ready). Undoing it rebuilds every sphere from the saved data, then plays the film backwards on them.
- **Cooldown:** with two or more, time can't be rewound twice in a row: after one is used, `cooldownShots` (1) shots must be taken before another can be, and then it undoes that shot. With no shot to undo (the level's start, or right after a Time Warp), it is dimmed.
- **Earned from:** Time and Fossil (their `powerup`), per the catalog blueprint.

## Stasis

**Stasis** (`stasis.asset`, Events, `freezesLevel`) holds the level still for three turns (`EcoSphereLasting`).
- **Asking first:** clicking it opens "Activate Stasis?", centred, with Cancel and Confirm. The game pauses, in silence (no `promptLoop`).
- **Confirmed:** the stasis sound plays (`useSound`, `Audio/stasis.mp3`) and it is spent from storage. It stays in its slot while it lasts (`activeTurns`, 3), its pause sign (`stasis-event-v1`) turned to the empty sphere (`activeIcon`, `stasis-event-v2`) with the turns left drawn over the sphere (`turnsCenter`), in the pause sign's color (`turnsColor`). Each resolved turn takes one off. When they run out it leaves the slot to the stasis-end sound (`endSound`, `Audio/stasis-end.mp3`) and the level carries on.
- **While it lasts:** the level's own turn is skipped: no rotation, no Starfall descent, no Frozen Cluster attempt, no Ice Age frost or snowballs, no Chaos shuffle, no Bloom, no hatching aliens, and countdown spheres (the Laser, the Time Bomb) don't count. A shot's knock-on effects on the level are skipped too: smog doesn't spread and nothing erodes. The eclipse stays as it is (dark stays dark): shots fired in Stasis don't move its cycle on. Defense Grid drones stop where they are (a beam still knocks one aside).
- **What works as usual:** shots, matches and breakaways, with their scores, elements and power-ups. A Starfall screen cleared in Stasis still brings its waiting rows down.
- **One at a time:** while a Stasis lasts, another can't be used (it is dimmed); a different lasting Event (the Wormhole) can last alongside it and counts down as usual. Time Warp puts lasting Events back as they were when the shot was fired (their turns left, or unused).
- **How:** a lasting Event (`PowerupDefinition.Lasts`: `activeTurns` above 0) is general: its slot look, countdown and end sound don't depend on Stasis. `freezesLevel` is its effect, checked through `LevelFrozen` where each part of the level moves (`FinishTurn`'s `LevelTurn`, smog, erosion, the eclipse, drones).
- **Earned from:** Ice, Glacier and Blizzard (their `powerup`), per the catalog blueprint.

## Resupply

**Resupply** (`resupply.asset`, Events, `rerollsAmmo`, `restoresShots`) brings new ammo, and shots where they are limited (`EcoSphereResupply`).
- **At once:** clicking it asks nothing (no `confirmPrompt`). The resupply sound plays (`useSound`, `Audio/resupply.mp3`) and it is spent from its slot and storage.
- **New ammo:** the cannon and every chamber are drawn again, the way the line draws ammo (from the types on the board), and the new spheres grow into place. Since only one power-up can be used a round, the cannon never holds a power-up when Resupply is used (`RerollAmmo` would leave one there, redrawing only the line).
- **Shots:** on a Depletion level the counter gains `restoresShots` (5), with the same rising "+N" as breakaways (`GiveShots`), but no reload sound (its own has played). Elsewhere it only brings new ammo.
- **How:** an Event that neither rewinds nor lasts happens at once (`UseAtOnce`), so any later one-off Event shares the spending and sound.
- **Earned from:** Farm and Livestock (their `powerup`), per the catalog blueprint.

## Orbit

**Orbit** (`orbit.asset`, Events, `passesRound`) passes a round without a shot (`EcoSphereOrbit`).
- **Its icon:** a planet (`orbit-planet-v1`) with the sun and moon (`orbiter`, `orbit-sun-moon-v1`) behind it. The sun-moon art lies on its side, so it starts a quarter turn clockwise (`orbiterStartDegrees`, 90): the sun above the planet, the moon hidden behind it. Each round it turns half a turn clockwise (`orbiterDegreesPerRound`, 180), so the sun and moon take turns on top. It turns about `orbiterCenter`, above the planet's centre by the bodies' reach, at `orbiterScale` (0.7), so the lower body is hidden and the upper one clears the planet. Setup's tile shows it too, as before a round.
- **At once:** clicking it asks nothing. The orbit sound plays (`useSound`, `Audio/orbit.mp3`), it is spent from storage, and a round passes as if a shot had been taken, without one and with no match: the cluster turns (or Starfall counts toward its descent), countdown spheres tick, the Hive hatches, smog spreads, Ice Age frosts, Chaos and Bloom count on, the eclipse moves on its cycle, and a lasting Event (Stasis) counts down (during Stasis the round is held, as a shot's would be). The cannon keeps its sphere and no shot is spent. Its slot shows it, its sun and moon turning with the round, until the round has passed; then it leaves.
- **Rounds:** a round follows every shot and every Orbit (`PassRound`, the same path). `Rounds` counts both, and what goes by rounds reads it: the eclipse's cycle, the Time Warp's hour hand and orbiting bodies. Erosion is a missed shot's effect, not a round's, so an Orbit erodes nothing.
- **Earned from:** Gravity and Moon (their `powerup`), per the catalog blueprint.

## The Seed

The **Seed** (`seed.asset`, Gear like the Mirror Shot, `rootConversions`) has no sphere of its own: like the Mirror Shot it rides on the cannon's ammo (`RidesAmmo`), and its roots turn nearby spheres into the shot's type (`EcoSphereSeed`, `RootRules`). Its slot shows its icon, `Art/Powerups/seed-event-v1.png`.
- **Loaded:** clicking it spends it from storage and wraps the loaded sphere in the roots overlay (`rootsOverlay`, `Art/Effects/sphere-roots-overlay-v1.png`, `rootsOverlayDiameters` 2 spheres wide). It displaces nothing; an empty slot takes it back, chamber swaps still work and the roots follow the ammo. The roots leave with the shot.
- **Roots:** when the seeded shot attaches beside another sphere, roots grow from it one sphere per `rootSecondsPerStep` (1 s), converting up to `rootConversions` (3). Each step goes to a touching sphere the roots haven't reached: by default the one nearest the core; but when a sphere of the shot's type lies within `rootAttraction` (2) cells and isn't yet joined to the roots, toward it instead. A sphere of the shot's type is crossed without converting (it and its group join the roots) and the roots carry on. They never go back over a cell: with no touching sphere left to reach, they stop.
- **Converting:** the shot's type grows over the sphere from the side the roots come in, the roots overlay fading in over it. Smog over it is released, revealing the sphere; frost stays. The core, infested spheres, snowballs, natural spheres and power-up spheres are never converted (the roots can't pass them either).
- **Sound:** `rootsLoop` (`Audio/seed-roots.mp3`, added by hand; silent until it is there) loops while the roots grow and stops the moment they stop. Then the roots overlays go and the shot's matches resolve as usual, the converted spheres matching with it.
- **Earned from:** Flower, Forest and Algae (their `powerup`), per the catalog blueprint.

## The Wormhole

The **Wormhole** (`wormhole.asset`, Events, `portal`) opens two linked portals for three rounds (`EcoSphereWormhole`, `ShotPortal`).
- **At once:** clicking it asks nothing. The wormhole sound plays (`useSound`, `Audio/wormhole.mp3`) and it is spent from storage. It stays in its slot while it lasts (`activeTurns`, 3), the rounds left drawn over its throat (`turnsCenter`, `turnsColor`). Each round (a shot, or an Orbit) takes one off; when they run out the portals close and it leaves its slot.
- **The portals:** one a little above the cannon (`lowerPortalLift`, 2.8 spheres above the cannon's sphere), one at the top of the play area above the cluster (`upperPortalDrop`, 0.7 spheres below the top, nearly at the top and still below the ceiling shots bounce off). Each is drawn from `Art/Effects/wormhole-circular-v2.png` (`portal`), 4 spheres wide (`portalDiameters`), tilted away 70° about its width (`portalTiltDegrees`) so it is seen at a slant facing down, and spinning on its own face (`portalSpinDegrees`), the lower one the other way (`lowerPortalCounterSpins`). As it starts each grows out of its centre point over a second (`portalFormSeconds`), overshooting a little before it settles, swirling in (`portalFormSwirlDegrees`, 540°) as it slows into its usual spin; they shrink away as it ends.
- **Through them:** a shot whose centre crosses either portal heading up, within its opening (`portalOpening`, 70% of its width), leaves the other from below at the same offset, heading down, to the pass-through sound (`passSound`, `Audio/pass-through-wormhole.mp3`). The lower portal is wide enough to aim a little left or right into, and shots aimed wider go around it. It works both ways: a shot that reaches the upper portal from below comes out under the lower one, heading for the bottom. A shot coming down onto a portal, or beside its opening, flies on. Conjoined copies (the Mirror Shot) go through together, mirrored with the shot. The aim line follows a shot through: it stops at the portal and goes on as a second line from the other.
- **Not on Starfall worlds:** its `unsuitedModifiers` list `starfall`. On such a world its slot is dimmed and clicking it does nothing. Any power-up can list world modifiers it doesn't suit (`PowerupDefinition.SuitsWorld`); setup still lets it be chosen.
- **Earned from:** Portal (its `powerup`), per the catalog blueprint.

## Illuminate

**Illuminate** (`illuminate.asset`, Events) lights the level for three rounds (`EcoSphereLasting`).
- **At once:** clicking it asks nothing. The illuminate sound plays (`useSound`, `Audio/illuminate.mp3`) and it is spent from storage. Its bulb (`illuminate-off-v1`) lights (`activeIcon`, `illuminate-on-v1`) with the rounds left drawn on its metal base (`turnsCenter`, `turnsColor`). Each round takes one off; when they run out the deluminate sound plays (`endSound`, `Audio/deluminate.mp3`) and it leaves its slot.
- **Dark Matter lifted** (`restoresTargeting`): the world's targeting penalty is cancelled, so the normal targeting line is back. It never goes past normal: it removes the penalty, it doesn't extend the line.
- **No eclipse** (`holdsOffEclipse`): the screen never darkens. The eclipse's cycle still counts on underneath, so when Illuminate ends the eclipse carries on where its cycle is.
- **Smog revealed** (`revealsSmog`): every sphere under smog shows through a haze (`SmogCover.Lit`, over the smog's `revealSeconds`): its clouds move behind it, grown to `revealedScale` (1.3) and sorted under the sphere's own parts so they billow out around it, and it is hazed by `revealedDensity` (35%): its own colours are drawn that far toward the smog's, with the dense smog over it at that share of its opacity. The tint does most of the work, because the spheres render brighter than white and a thin sprite over them barely shows. Smog that spreads meanwhile arrives revealed. When Illuminate ends the clouds move back in front, the dense smog thickens again and the sphere's own colours return underneath.
- **How:** the three effects are separate flags on any lasting Event, read where each system decides (`Targeting`, `UpdateEclipse`, `SyncSmogLight`). It can last alongside Stasis or a Wormhole.
- **Earned from:** Firefly and Starlight (their `powerup`), per the catalog blueprint.

## Scope

**Scope** (`scope.asset`, **Gear**, seeded by `PowerupTools.SeedScope`) raises the level's targeting a step for three rounds (`EcoSphereLasting`; see Modifiers.md, *Targeting level*).
- **At once:** Gear happens when clicked (`ActsWhenUsed`), like an Event. Clicking it asks nothing: the scope sound plays (`useSound`, `Audio/scope.mp3`) and it is spent from storage. Its gear icon (`scope-gear-v1`) stays in the slot with the rounds left drawn in the lens's lower-right quarter; when they run out it leaves its slot.
- **Steps:** each lasting Scope adds `targetingSteps` (1) to the level's targeting (`Targeting`: the world's level, lifted to normal by Illuminate, plus every lasting Scope, at most Full). On a Dark Matter world the first brings the normal line back; another used in a later round while it lasts (`stacks`; it lasts its own three rounds) gives the full line. A Scope can't be used once the line is already full (its slot is dimmed).
- **The full line** (`EcoSphereAimLanding`): the aim line follows the shot its whole way, through wall and drone bounces, deflecting spheres, snowballs and portals, to where it settles or leaves the bottom of the screen. A faint circle in the shot's colour (`AmmoChamberStyle.landingOutlineAlpha`, `landingOutlineWidth`) outlines the cell it will settle in: none when it would leave, crumble (Dust) or strike without attaching (Arc Beam), and none with the Mirror Shot loaded, where either copy may lead. The line and the live shot share one rule for what a sphere does to a shot (`ResolveHit`: attach, stay for a match, deflect, break, smash, pass through a snowball, crumble, strike) and the same attach-cell choice (`TryChooseAttachCell`, `TryCeilingCell` for Starfall), so the outline is where the shot lands. Defense Grid drones that move while the shot flies can still change its path.
- **Earned from:** Bird and Navigation (their `powerup`).

## Needle Shot

**Needle Shot** (`needle-shot.asset`, **Gear**, seeded by `PowerupTools.SeedNeedleShot`) shrinks the shot for three rounds (`EcoSphereLasting`, `EcoSphereShotSize`).
- **At once:** clicking it asks nothing; it is spent from storage and stays in its slot (`needle-shot-gear-v1`) with the rounds left drawn in the disc's lower right. It doesn't stack: another can't be used while one lasts.
- **Smaller shots** (`shotScale` 0.5): while it lasts the shot is half a sphere across. The sphere in the cannon eases down to that size as it is used (and every sphere loaded after it is shown at it), and the shot flies at it: walls, drones and spheres meet its smaller body (`ShotRadius`, `ShotReach`), so it slips past the rim of an opening a full-size shot would catch on and settles deeper inside. The slide into its cell is checked at the shot's own size too (`TryChooseAttachCell` sweeps with `ShotReach`), since it meets spheres closer in: checked at full size, every path from there looks blocked and the shot would bounce off instead of settling. It takes its cell at full size. A Mirror Shot used in a later round while it lasts fires two copies side by side at that size, each wearing the needle. The aim line and Scope's full line trace the same smaller body, so they still show where it goes.
- **Its sound:** each shot while it lasts fires to `needle-shoot` (`shootSound`) instead of the cannon's sound. It has no sound of its own when clicked.
- **The needle** (`shotOverlay`, `Art/Effects/sphere-needle-overlay-v1.png`): while it lasts the loaded sphere wears a needle on a ring (`shotOverlayDiameters` 1.26, so the ring's hole fits the sphere; the sprite's pivot is the ring's centre), pointing along the aim. The shot in flight keeps it, the needle facing the way it moves; after a bounce it turns to the new heading (`overlayTurnDegrees` 1080 a second). The overlay follows its sphere rather than being part of it, and a shot taking its cell leaves it behind.
- **Earned from:** Cactus and Insect (their `powerup`).

## Earning them

Earned power-ups always go to **storage**, never into the current level's slots. When storage is full they're lost.
- **Voiced matches and breakaways:** after a shot resolves, the voiced sphere type that scored most (`LevelAudio.TopVoicedSphere`, the same rule as the voice) awards its power-up, `SphereDefinition.powerup`. When several types qualify (the Ecosphere voice), the top-scoring one decides. A sphere with no power-up assigned awards nothing.
- **Alien breakaways:** when enough aliens break away to play "Xenosphere", the infestation's `breakawayPowerup` is awarded: the **Laser**.
- **DEV:** every session begins with at least one of each power-up in storage (`ProfileService`, when the profile loads).
- **Recorded:** every award goes through the level's one award path (`GrantPowerup` in `EcoSpherePowerups`), which records it in order with whether storage took it (`PowerupAward`: lost when storage was full). A Time Warp takes a rewound shot's award off the record as well as out of storage. On completion the record goes to Results (`WorldResult.powerupAwards`), which drops each into its power-up bin (see Results.md).
- **Kept when a level fails:** a power-up goes into storage (and is saved) the moment it's earned, so failing the level doesn't take it back, and nothing rolls storage back on a retry. A hard world can be played and failed a few times to build up power-ups for it. Everything else a level gives (natural spheres broken free, recipes, pair unlocks, slot upgrades) is granted only on completion (`PlanetProgressService.Complete`), so a failed level gives none of it.

## Recipe circles

Every sphere shows a column of small **gold** circles down its left side, one per recipe that makes it, and one **green** circle below them. They line up with the sphere itself, not the box around it: the first gold circle is level with the top of the sphere and the green circle with its bottom (`SpherePreview.SphereFraction` gives the globe's share of its preview). A circle that fills while shown (on Results) flares: white and 1.4× its size for half a second, then easing back to size and fading to gold or green.

- **Gold:** a recipe fills its circle once it's found (`PlayerProfile.foundRecipes`).
  - Discovering a sphere by recipe fills one.
  - Finding another recipe for a sphere already owned fills another. Results announces it as **New Recipe Found** (`DiscoveryKind.NewRecipe`) with the element-combination reveal and the `new-recipe` voice (`GameAudioSettings.newRecipe`), and the circle fills beside the sphere.
  - A natural discovery gives the sphere but fills nothing.
  - A starting sphere with no recipes (Fire, Void) shows one circle, already filled.
- **Green:** fills once every recipe and pair unlock (anomaly, upgrade) that uses the sphere's own element as an ingredient is found, so the sphere has nothing left to give. Boosters with no element of their own (Blizzard, Algae, Obsidian) start with it filled.
- **Storage:** one slot per owned sphere with all its gold circles filled (`RecipeProgress.StorageSlots`).
- **Award tables:** `PowerupTools`' tables are the one list of which spheres award which power-up. Seeding gives a listed sphere its award, and takes the award from any sphere no longer listed (Technology and Robot lost the Plasma Beam this way).
- **DEV** fills every circle, so it has one storage slot per sphere.

`RecipeProgress` is the one rule. `RecipeCircles` draws the column beside the sphere on setup tiles and beside the revealed sphere on Results; the Collection scene will use it too.

## Upgrades

An `UpgradeDefinition` is a **pair unlock**, like an anomaly (`PairUnlockDefinition`).
- **Discovery:** two elements must lead a completed world, by the same rule as sphere recipes. A self-pair such as Tools + Tools needs that element to hold a clear majority.
- **Results:** it's announced on Results after any sphere discoveries, in the shared discovery panel (anomalies say **Anomaly Detected**). A slot upgrade is headed **Upgrade**, shows the power-up chamber (`Art/Anomalies/powerup-chamber-discovery-v1.png`) and reads **Additional Powerup Slot Added** beneath it, with the `upgrade` voice (`GameAudioSettings.upgrade`). Upgrades have no name line (`PairUnlockDefinition.DiscoveryName` is null), so the text sits directly under the image.
- **The new slot:** from then on `ProfileService.PowerupSlots` counts it, so setup shows another power-up frame and gameplay another slot beside the cannon.
- **Saving:** owned upgrades are saved in `PlayerProfile.unlockedUpgrades`. DEV owns every upgrade, so DEV players have three slots.
- **Ammo Chamber upgrades:** an upgrade can add ammo chambers instead of (or as well as) slots (`UpgradeDefinition.ammoChambers`). **Civilization + Civilization** and **Industry + Tools** each add one chamber (see Ammo-chamber.md). On Results they are headed **Upgrade**, show the chamber's own frame (`AmmoChamberStyle.frame`, `Art/Cannon/ammo-chamber.png`) and read **Additional Ammo Chamber Added**.
- **One list:** `PairUnlocks` lists every pair unlock (anomalies on `WorldCatalog`, upgrades on `PowerupCatalog.upgrades`, formerly `slotUpgrades`). Its validation keeps ids unique and keeps each pair unique across all pair unlocks and sphere recipes.

## Data

- **Power-up definitions:** `PowerupDefinition` assets in `Data/Powerups/`, each with an id, display name, description (`Description`: its own, or, for one that loads a sphere, that sphere's, so the text lives in one place; 1 to 160 characters), category (Ammo, Gear or Events) and an ammo sphere (Ammo) or icon (the others, 256 px at most). The ammo power-ups are seeded from one table in `PowerupTools` (id, name, sphere loaded, spheres that award it): the **Laser** (`laser.asset`), the **Bomb** (`bomb.asset`), the **Prismatic Shot** (`prismatic-shot.asset`), the **Morph** (`morph.asset`), the **Landmine** (`landmine.asset`), the **Time Bomb** (`time-bomb.asset`), the **Plasma Beam** (`plasma-beam.asset`) and the **Arc Beam** (`arc-beam.asset`). The Gear power-ups that copy the cannon's ammo are seeded from a second table (id, name, icon, copies fired, spheres that award it): the **Mirror Shot** (`mirror-shot.asset`), carrying `shotCopies` and `cannonCopyScale`. An Ammo power-up needs a sphere; a power-up without a sphere needs an icon. **Time Warp** (`time-warp.asset`) is seeded on its own (`PowerupTools.SeedTimeWarp`): an Event that rewinds a shot, with its watch, hands, prompt, sound and ticking loop. **Stasis** (`stasis.asset`) likewise (`PowerupTools.SeedStasis`): an Event lasting three turns that freezes the level, with its two icons, prompt and sounds. So is **Resupply** (`resupply.asset`, `PowerupTools.SeedResupply`): an Event that rerolls the ammo and gives 5 shots, with its icon and sound; and **Orbit** (`orbit.asset`, `PowerupTools.SeedOrbit`): an Event that passes a round, with its planet, orbiting sun and moon, and sound. The **Seed** (`seed.asset`, `PowerupTools.SeedSeed`) is Gear that grows roots from the ammo, with its icon, roots overlay and loop. **Illuminate** (`illuminate.asset`, `PowerupTools.SeedIlluminate`) is a lasting Event that lights the level, with its two bulbs and sounds; only a lasting Event lights the level. The **Wormhole** (`wormhole.asset`, `PowerupTools.SeedWormhole`) is a lasting Event that opens portals, with its icon, portal art, sounds and the Starfall modifier it doesn't suit. Only a lasting Event opens portals, and portal art is 256 px at most. A power-up that rides on the cannon's ammo (`RidesAmmo`: copying it or growing roots, not both) is Gear and doesn't last. An Event needs an effect (`rewindsShot`, `freezesLevel`, `rerollsAmmo`, `restoresShots` or `passesRound`), only an Event rewinds, lasts, resupplies or passes a round, an orbiting body needs an icon and is 256 px at most, one that freezes must last, active icons are 256 px at most, and watch hands need an icon and are 256 px at most.
- **Catalog:** `Resources/PowerupCatalog.asset` holds:
  - the power-ups;
  - the starting and maximum slots and the upgrades (slots and ammo chambers);
  - the slot frames and in-level layout (offset from the cannon, frame width, gap between frames with 0 = flush, sphere scale).
- **Assigning one to a sphere:** set the sphere's **Powerup** field in the Inspector to make that sphere award it.

## Checks

- **`PowerupTools.Validate`** (from `WorldCatalogTools.Configure`) checks:
  - 1 starting slot and a maximum of 3;
  - Tools + Tools and Technology + Technology each add one slot, in any order, outside DEV, and DEV has three;
  - slot upgrades use the chamber image, the **Upgrade** heading, the **Additional Powerup Slot Added** text and the `upgrade` voice;
  - Civilization + Civilization and Industry + Tools each add one ammo chamber on a world with one (any order, outside DEV), none on a world with no chambers, with the chamber frame image and **Additional Ammo Chamber Added**; DEV has three;
  - the pair-unlock rules (`PairUnlocks.Validate`);
  - the red and green frames, each ammo power-up loading its sphere and awarded by its spheres (the Bomb by Volcano and Meteor, the Prismatic Shot by Rainbow and Crystal, the Morph by Mud and Spirit, the Landmine by Swamp and Reptile, the Time Bomb by Oil and Coal, the Plasma Beam by Plasma, the Arc Beam by Lightning, Storm and Spark), and the alien breakaway awarding the Laser;
  - the Mirror Shot: Gear with no sphere of its own, loading onto the cannon's ammo, its 256 px icon, two copies that fit the cannon, awarded by Glass and Water; and that only a power-up without a sphere copies shots (a power-up riding on the ammo must be Gear);
  - Time Warp: an Event that rewinds the last shot, a shot needed between two; its "Activate Time Warp?" prompt, ticking loop and time-warp sound; its watch and hands, 30° per shot and one backward turn; awarded by Time and Fossil;
  - the Seed: Gear riding on the cannon's ammo, its roots converting 3 spheres a second apart, drawn to its type 2 cells away; its seedling icon and 256 px roots overlay; the seed-roots loop once it is in Audio; awarded by Flower, Forest and Algae;
  - Illuminate: an Event lasting 3 rounds, with no prompt, that restores the targeting line, holds off the eclipse and reveals smog; its illuminate and deluminate sounds; the bulb off and lit; awarded by Firefly and Starlight;
  - Scope: Gear used on click, lasting 3 rounds, raising the targeting a step and stacking; its 256 px gear icon and scope sound; awarded by Bird and Navigation; the full targeting level is built;
  - the Needle Shot: Gear used on click, lasting 3 rounds, shrinking the shot to half size, not stacking; its 256 px gear icon and needle-shoot firing sound; awarded by Cactus and Insect;
  - the Wormhole: an Event that opens its portals for 3 rounds when clicked, with no prompt; its wormhole and pass-through-wormhole sounds; its icon and the 256 px wormhole-circular-v2 portals; unsuited to Starfall worlds; awarded by Portal;
  - Orbit: an Event that passes a round when clicked, with no prompt; its planet and sun-moon, the sun starting on top and swapping with the moon each round; its orbit sound; awarded by Gravity and Moon;
  - Resupply: an Event that happens when clicked, with no prompt, rerolling the ammo and giving 5 shots; its crate icon and resupply sound; awarded by Farm and Livestock;
  - Stasis: an Event lasting 3 turns that freezes the level; its "Activate Stasis?" prompt with no loop, its stasis and stasis-end sounds; its pause-sign icon and the empty sphere it shows while it lasts; awarded by Ice, Glacier and Blizzard;
  - every assigned power-up is in the catalog, and the top voiced sphere decides.
- **`PowerupTools.Validate`** also checks the circles: Void starts complete (1 storage) while Fire's Spark + Oil circle starts empty, a natural discovery fills nothing, finding all of Sunlight's recipes adds a slot, finding Fire's adds another, a booster's green circle is filled, and DEV fills everything.
- **`BombTools.Validate`** checks the Bomb sphere (a flat-badge Bomb-role sphere, range 1, set off on attaching) and its explosion (nine 84 px frames, the explosion sound, the first frame's fireball a little smaller than a sphere). It also checks the Landmine: the same explosion and range, set off when touched, the landmine fuse sound, four flashes of its 256 px face in the badge's framing, resisting a Brick's smash, and Swamp and Reptile awarding it; and the Time Bomb: the same explosion two rings wide, set off after 3 turns with an orange countdown, only it and the Laser counting down, a countdown skipping the turn it attached on and running out on the third after, and Oil and Coal awarding it.
- **`PowerupTools.Validate`** also checks the ammo line: a pushed sphere takes chamber 0 and the rest move back, it loads next without drawing new ammo, a ring turn keeps the waiting sphere behind the last chamber, and with no chambers the displaced sphere still loads next.
- **`PrismaticTools.Validate`** checks the Prismatic sphere (a wildcard flat badge turning clockwise, never ammo, giving nothing) and the match rules on small boards: Fire + Prismatic + Fire, a lone pair that stays, wild cards alone, two types at once, no other type let in, infested spheres, snowballs and Lasers never matching through it, and deflectors letting it attach.
- **`MorphTools.Validate`** checks the Morph sphere (a Morph-role flat badge turning clockwise, never ammo, giving nothing, with the morph and sandfall sounds), its power-up and awards, deflectors letting it attach, and `MorphRules.Choose` on small boards: the sphere straight ahead wins and turning the heading picks another; Lasers, Prismatic Shots and snowballs are passed over for the next; infested and smogged spheres still give their type; power-ups or the core alone give nothing.
- **`PlasmaBeamTools.Validate`** checks the Plasma Beam sphere (a Beam-role twin badge, its copies turning opposite ways at the same speed, never ammo, giving nothing), its sound and half-second growth, that no other sphere has a twin badge, its power-up, and Plasma alone awarding it.
- **`ArcBeamTools.Validate`** checks the Arc Beam sphere (an Arc-role flat badge flickering through its three 256 px pictures at random angles, never ammo, giving nothing), the electricity sound for loading, the hit and each strike, blue arcs with white cores, that no other sphere flickers or arcs, its power-up, Lightning, Storm and Spark awarding it, and `ArcRules` on small boards: a pair is spared while lone kin are struck, a lone hit sphere is struck with them, the core and power-ups give no type, snowballs neither count as company nor get struck, and aliens and smog don't hide the type.
- **`PowerupTools.Smoke -powerupSmoke`** uses real clicks throughout:
  - DEV begins with one of each power-up;
  - setup tiles show recipe circles (all filled in DEV);
  - outside DEV, storage takes exactly its slots and the next earned power-up is lost;
  - Mud + Lightning discovers Life (one circle), then Mud + Spirit shows **New Recipe Found** on Results with Life's second circle filled (`Logs/Recipe-circles-results.png`);
  - with nothing stored, clicking an empty slot opens the power-up list, which says so, and View Spheres goes back with the slot still empty;
  - a real Fire match frees two infested spheres, and Xenosphere stores a Laser while the level's slots stay empty;
  - storage holds any number in DEV; two stored Lasers then take two storage slots;
  - in the next setup, View Powerups switches the list, heading and button; the Laser tile shows ×2; Gear hides it and Ammo shows it; its tile fills the first slot, a second click adds a second copy (counted **×2**), and a third, with both stored copies chosen and a slot still free, takes them both out; a click on a slot empties it; View Spheres switches back to All spheres; switching views back and forth past 350 sphere previews, no two live previews ever share a render stage (`SpherePreview` gives each its own until it's destroyed; `Logs/Powerup-spheres-again.png`);
  - new power-up dots, by real clicks: a stored Bomb (with a Laser already held, unmarked) puts a dot on View Powerups (`Logs/Powerup-new-dot-button.png`) and on the Bomb's tile, not the Laser's (`Logs/Powerup-new-dot-tiles.png`); opening the list clears the profile's marks; clicking the Laser keeps the dots, clicking the Bomb hides them all; a second Bomb marks it again, and View Spheres hides every dot, which stay hidden on looking again; a stored Morph's dot survives leaving setup without looking, and is gone after leaving having looked;
  - in the level, both slots show the Laser; clicking the first loads it and spends one from storage while the second stays in its slot; the cannon's sphere slides into the first chamber, each chamber's sphere moves back one place and the last waits behind the line; clicking the second slot returns the loaded Laser to the first slot and storage, its replacement loading with the line unchanged, a chamber click doesn't swap it out; clicking the empty third slot puts it back there, the displaced sphere returning to the cannon and the chambers as they were (`Logs/Powerup-put-back.png`); loaded again from the third slot, it goes back into the empty second slot; then clicking the first slot loads it again; after the Laser shot the displaced sphere is the next shot and the waiting one comes forward;
  - the Laser not fired stays stored;
  - a stored Bomb is chosen in setup (`Logs/Bomb-setup.png`) and loaded from its slot; a real shot lands it between a Laser and an infested Water below the core, and the blast destroys exactly the Bomb and the spheres touching it (alien knocked off) for no points or elements, while the Fire hanging from the infested Water falls away as a normal breakaway and everything else stays; the explosion sound plays, each frame is drawn at its set width (`Logs/Bomb-blast.png`), the animation ends and the turn goes on;
  - a stored Landmine is chosen in setup and loaded from its slot; fired below the core it waits, unexploded (`Logs/Landmine-placed.png`); a Water shot landing beside it plays the landmine sound, its gold face lights up over the badge (`Logs/Landmine-flash.png`) and flashes four times, then the explosion sound plays and it destroys itself and everything touching it, the shot included, for no points or elements (`Logs/Landmine-blast.png`), and the turn goes on;
  - a stored Time Bomb is chosen in setup and loaded from its slot, showing its 3; fired below the core it waits with an orange, upright 3 on its face (`Logs/TimeBomb-placed.png`); after each of two more shots it shows 2, then 1; after the third it explodes with the explosion sound, destroying itself and everything within two rings but the core, drawn twice the Bomb's width (`Logs/TimeBomb-blast.png`), and the turn goes on;
  - a stored Arc Beam is chosen in setup (`Logs/ArcBeam-setup.png`); in its slot it flickers silently; loading it plays the electricity sound once, then it cycles through all three pictures at random angles, at least six in 1.2 s, without another sound (`Logs/ArcBeam-loaded.png`); fired at a Fire pair below the core, the shot settles as Fire and matches the pair (and any lone Fire it also touches), scoring as Fire, while the Waters it touches stay; the shot is then gone, and blue arcs with white cores leap from where it was to the remaining lone Fires (`Logs/ArcBeam-strike.png`), the electricity sounding once for the hit and once for each struck Fire; struck Fires give no points or elements, and the Ice that hung from a lone Fire falls away and scores; a second Arc Beam at the bare core, with no type to take, fizzles to the hit's sound alone and destroys nothing;
  - two stored Mirror Shots (listed under Gear) and a Plasma Beam (under Ammo) go into setup's three slots (`Logs/MirrorShot-setup.png`); in the level the Mirror Shot slot shows its icon; clicking it loads the Mirror Shot and spends it, displacing nothing, the cannon's ammo showing as two half-size copies side by side and touching, the sphere itself hidden (`Logs/MirrorShot-loaded.png`); its empty slot takes it back (stored again, the ammo single); loaded again, a chamber swap swaps the ammo, the new ammo copied and the swapped-out one single; choosing the Plasma Beam sends the Mirror Shot back to its slot and storage, the beam displacing the ammo as usual; choosing the second Mirror Shot sends the beam back, its displaced ammo returning to the cannon, copied (`Logs/MirrorShot-replaced-beam.png`); with Depletion at 20, a Water fired at a ring of Fire leaves as two full-size copies touching across the aim (`Logs/MirrorShot-flight.png`), the Mirror Shot spent and one shot spent (19 left); the first lands, the second flies on and both Waters end up side by side (`Logs/MirrorShot-landed.png`); fired again with the other Mirror Shot at that Water pair, both copies match with it, all four clearing (`Logs/MirrorShot-matched.png`);
  - two stored Time Warps and a Laser go into setup's slots, the Events tab listing the Time Warp (with its hands) and not the Laser (`Logs/TimeWarp-setup.png`). In the level:
    - the slots show the watch with both hands, the hour hand at the shots fired so far; with nothing to undo it is dimmed and a click asks nothing;
    - with Depletion at 20 and the cluster turning, a Fire matches two Fires and cuts an Ice loose (a shot back); the shot was filmed, each hour hand moves on an hour, the watch brightens, and the Laser is then loaded (`Logs/TimeWarp-before.png`); that is the round's power-up, so the watches dim and clicking one asks nothing; put back, the Laser returns to storage and the watch brightens;
    - clicking the Time Warp asks "Activate Time Warp?", centred, with Cancel and Confirm, the clock ticking and the game paused (`Logs/TimeWarp-confirm.png`); Cancel closes it, stops the ticking and changes nothing;
    - confirmed, the time-warp sound plays, the minute hand spins counterclockwise and the hour hand rolls back while the shot flies back toward the cannon (`Logs/TimeWarp-rewinding.png`);
    - afterwards every sphere is back in its cell, with nothing else on the board; the score, elements, shots, Depletion's count and the cluster's turn are as they were; the fired Fire is back in the cannon with the chambers unchanged; the Laser is in its slot; storage is as it was less the Time Warp, whose slot is empty; the other watch's hour hand is back an hour (`Logs/TimeWarp-after.png`);
    - the other Time Warp is dimmed right after, a click asking nothing (no rewinding twice in a row); after the next shot it brightens, and confirmed it undoes that shot, the board back as before it;
  - a stored Stasis is listed under Events and chosen in setup (`Logs/Stasis-setup.png`), on a world with a Defense Grid and an Eclipse. In the level (`StasisSmoke.cs`):
    - the slot shows the pause sign; a first shot brings the eclipse's dark;
    - clicking it asks "Activate Stasis?", centred, with Cancel and Confirm, no sound and the game paused (`Logs/Stasis-confirm.png`);
    - Confirm plays the stasis sound, spends it from storage and turns the slot to the empty sphere with a 3 over it in the pause sign's color; clicking it again asks nothing; the drone, let go, stays where it is (`Logs/Stasis-active.png`);
    - three real shots, the first a match that scores and cuts a sphere loose: the cluster doesn't turn, a Time Bomb on the board doesn't count down, the dark stays and the drone stays put, while the number counts down; after the third the Stasis leaves its slot to the stasis-end sound (`Logs/Stasis-ended.png`);
    - the next shot turns the cluster, the Time Bomb counts down, the light returns and the drone patrols again;
  - a stored Resupply (listed under Events, not the Laser) and a Laser are chosen in setup (`Logs/Resupply-setup.png`), on a world with Depletion. In the level (`ResupplySmoke.cs`), on a board of only Fire with Water in the cannon and chambers:
    - the Laser is loaded, its Water waiting in chamber 0 (`Logs/Resupply-before.png`);
    - with the Laser loaded that round the Resupply is dimmed and clicking it does nothing; put back, the Laser frees the round and the Water returns to the cannon;
    - clicking the Resupply asks nothing: the resupply sound plays (not the reload sound), it is spent from its slot and storage, the counter goes from 10 to 15, and the cannon and every chamber are drawn again as Fire, growing into place (`Logs/Resupply-arriving.png`, `Logs/Resupply-after.png`);
    - then clicking the Laser does nothing: one power-up a round;
  - two stored Orbits are listed under Events, their tile showing the planet in front of the sun and moon, and both go in setup's slots (`Logs/Orbit-setup.png`), on a world with Ice Age, Smog and an Eclipse. In the level (`OrbitSmoke.cs`):
    - each slot shows the planet with the sun on top behind it, the moon hidden (`Logs/Orbit-slots.png`);
    - clicking one asks nothing: the orbit sound plays and a round passes without a shot (`Logs/Orbit-turning.png`): the cluster turns, a Time Bomb counts down, a sphere frosts, the smog spreads and the eclipse's dark comes, while the cannon keeps its sphere and no shot is used; the other Orbit's moon comes on top; then the used one leaves its slot and storage (`Logs/Orbit-after.png`);
    - a real shot is a round too: the other Orbit's sun is back on top;
  - a stored Illuminate is listed under Events and goes in setup's first slot (`Logs/Illuminate-setup.png`), on a world with Dark Matter, an Eclipse and Smog. In the level (`IlluminateSmoke.cs`):
    - its slot shows the bulb off; there is no targeting line and two spheres under smog are hidden (`Logs/Illuminate-before.png`);
    - clicking it asks nothing: the illuminate sound plays and the bulb lights with 3 rounds left; the targeting line is back (normal), and the spheres under smog show through a haze: their clouds behind them, their colours hazed 35% toward the smog's (`Logs/Illuminate-lit.png`);
    - shots go on: the eclipse's cycle counts on and its blind turn stays light (`Logs/Illuminate-eclipse.png`);
    - after the third round the deluminate sound plays and it leaves its slot; the targeting line goes and the smog covers its spheres again;
  - three stored Scopes are listed under Gear and fill setup's slots (`Logs/Scope-setup.png`), on a Dark Matter world. In the level (`ScopeSmoke.cs`), by real clicks and real shots:
    - no targeting line (`Logs/Scope-none.png`); the first Scope plays the scope sound and lasts 3 rounds: the normal line, at its normal length, no outline (`Logs/Scope-normal.png`);
    - in the same round the other Scopes are dimmed and clicking the second does nothing (one power-up a round); a shot passes the round;
    - the second, used the next round while the first lasts, gives the full line and the landing outline; the third is dimmed and clicking it does nothing;
    - three real shots (straight at a sphere, off the right wall, into a deflecting Crystal) each settle exactly in the cell the outline showed, with the line running all the way to it (`Logs/Scope-full.png`, `Scope-deflect.png`);
    - after the second shot the first Scope ends and the line is normal again; the third Scope, usable now, brings the full line back for the third shot; after it the second Scope ends too, and the third lasts on with the normal line;
  - a stored Needle Shot and Mirror Shot are listed under Gear and go in setup's first and second slots (`Logs/Needle-setup.png`). In the level (`NeedleShotSmoke.cs`), by real clicks and real shots, on a cluster full to its second ring but for one cell at the bottom (the notch), along an aim where tracing the cluster shows only a half-size shot reaches the notch:
    - a full-size shot fires to the cannon's sound and catches the notch's rim, settling outside it;
    - clicking the Needle Shot asks nothing and lasts 3 rounds; the sphere in the cannon shrinks to half size, and so does the next one loaded (`Logs/Needle-loaded.png`);
    - the loaded sphere wears the needle on its ring, centred on it and sized to it, pointing along the aim;
    - in the same round the Mirror Shot is dimmed and clicking it does nothing (one power-up a round);
    - traced along 400 aims across the cluster, every needle-sized shot that meets a sphere finds a cell to settle in;
    - along the same aim the shot fires to needle-shoot, flies at half size needle first (`Logs/Needle-flight.png`) and settles in the notch, deeper than the full-size shot, back at full size and without the needle (`Logs/Needle-landed.png`);
    - the next round the Mirror Shot can be used while the needle lasts: fired head-on at a solid face of the cluster, its two copies fire to needle-shoot side by side, half a sphere apart, each at half size wearing a needle facing their way (`Logs/Needle-mirror.png`), and both attach without bouncing off, without the needles;
    - a shot off the right wall: after the bounce the needle turns to face the new heading (`Logs/Needle-bounce.png`);
    - after that, its third round, it leaves its slot, and the sphere in the cannon grows back to full size, without the needle;
  - a stored Wormhole is listed under Events and goes in setup's first slot (`Logs/Wormhole-setup.png`). In the level (`WormholeSmoke.cs`):
    - the portal rules: a shot into the lower portal leaves the upper one at the same offset heading down, and the other way round; one beside the opening or coming down flies on; a traced path goes on from the far portal;
    - clicking the slot asks nothing: the wormhole sound plays, it shows 3, and two portals open, above the cannon and at the top, 4 spheres wide, tilted to face down, the upper one spinning clockwise and the lower one the other way;
    - aimed straight up, the aim line goes on from the upper portal (`Logs/Wormhole-aim.png`); the shot goes through to the pass-through sound and lands on top of the cluster, coming down; 2 rounds left (`Logs/Wormhole-after-shot.png`);
    - after two more shots the portals close and it leaves its slot;
  - on a Starfall world the Wormhole's slot is dimmed and clicking it does nothing;
  - a stored Seed is listed under Gear and goes in setup's first slot (`Logs/Seed-setup.png`), on a world with Smog and Ice Age. In the level (`SeedSmoke.cs`):
    - the path rules on small boards: toward the core by default, stopping after three conversions; drawn to a Fire sphere two cells away, crossed without converting; stopping with nothing left to reach;
    - clicking the slot puts the roots overlay, two spheres wide, on the loaded sphere and spends the Seed; the roots follow the cannon's sphere (`Logs/Seed-loaded.png`);
    - a Fire shot lands below the core beside an infested sphere, a snowball, a natural sphere, a Time Bomb and a smog-covered Water: roots grow about a second a sphere with the loop playing (`Logs/Seed-growing.png`), converting three Water spheres (the smog released) and none of the others; the loop stops the moment they stop, the overlays go, and the shot matches with its converted spheres (`Logs/Seed-after.png`);
  - two stored Prismatic Shots both go into setup's slots (`Logs/Prismatic-setup.png`); in the level its gem turns clockwise; fired between a Fire pair it matches them and goes, only the two Fires scoring at a three-match's rate; fired between a lone Fire and a lone Water it stays as a wild card, giving nothing, never offered as ammo, still turning (`Logs/Prismatic-wildcard.png`); and a Fire shot beside it matches the lone Fire through it, taking it along;
  - a stored Morph is chosen in setup (`Logs/Morph-setup.png`) and loaded from its slot, its badge turning clockwise (`Logs/Morph-loaded.png`); fired at a Fire beside another Fire it becomes Fire with the morph sound and the three Fires match, scoring and giving elements; fired at a lone Fire it stays as a Fire, drawn with Fire's icon (`Logs/Morph-changed.png`); fired among Prismatic Shots alone it crumbles away with sandfall, giving nothing; it is never offered as ammo;
  - a stored Plasma Beam is chosen in setup (`Logs/PlasmaBeam-setup.png`) and loaded from its slot, its two copies turning opposite ways (`Logs/PlasmaBeam-loaded.png`); the aim guide is one straight line; fired at a Fire below a Water cluster, no shot leaves the cannon, the plasma-beam sound plays, and the line grows, then shrinks away and is gone (`Logs/PlasmaBeam-fire.png`); it ends at the core, a wall or the ceiling; exactly the spheres in its path are destroyed, for nothing, while the Ice hanging below them falls away, scoring and giving its elements; the turn goes on and the Plasma Beam is spent;
  - outside DEV, a Tools-majority world discovers the slot upgrade once and adds a slot;
  - Results shows the upgrade headed **Upgrade** with the chamber image, **Additional Powerup Slot Added** and its voice (`Logs/Powerup-upgrade.png`), and a real click dismisses it.
  - in the level (DEV owns both chamber upgrades), three chambers in one row right of the cannon, each connected to the one before with its pipe tucked further in, its sphere in its frame at the row's scale, the row ending inside the right edge and as far right of the cannon as the full slot row ends left of it (`Logs/Chambers-three-phone.png`, `Chambers-three-wide.png`); the chamber clicks later in the smoke use these scaled chambers;
  - Renders: `Logs/Powerup-empty.png`, `Logs/Powerup-setup.png`, `Logs/Powerup-loaded.png`.

## Planned

More power-ups per sphere, and a **targeting** power-up that raises the targeting level by one (see Modifiers.md, Targeting level).
