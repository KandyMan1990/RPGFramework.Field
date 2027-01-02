# RPGFramework.Field

The field: the explorable places of an RPG Framework game. A field is a prefab, loaded from an asset bundle. Its
characters and objects are **entities**, and each runs **scripts**, authored in the Field Designer's block editor and
compiled to bytecode, for movement, dialogue, music, the menus, saving and starting battles. Fields can be 2D or 3D.

Requires Unity 6000.7 or newer, RPGFramework.Core and its shared types, the Field, Menu and Battle shared types,
RPGFramework.DI, RPGFramework.Audio, RPGFramework.Localisation, RPGFramework.Hashing, Unity.Mathematics, the Input
System and Cinemachine.

---

## Installation

Add these lines to the `dependencies` in your project's `Packages/manifest.json`: Field's own line, and one for every
framework package it uses, each at its release. Unity's Package Manager fetches a git package's dependencies only from a
registry, never from their repositories, so they must be listed too. If another package's list has already added a line,
it is the same line. The Input System, Unity.Mathematics, Burst and Cinemachine come with Unity and need no line.

```json
"com.rpgframework.audio": "https://github.com/KandyMan1990/RPGFramework.Audio.git#v8.2.0",
"com.rpgframework.battle.sharedtypes": "https://github.com/KandyMan1990/RPGFramework.Battle.SharedTypes.git#v0.3.1",
"com.rpgframework.core": "https://github.com/KandyMan1990/RPGFramework.Core.git#v0.12.0",
"com.rpgframework.core.sharedtypes": "https://github.com/KandyMan1990/RPGFramework.Core.SharedTypes.git#v0.4.0",
"com.rpgframework.di": "https://github.com/KandyMan1990/RPGFramework.DI.git#v7.1.0",
"com.rpgframework.field": "https://github.com/KandyMan1990/RPGFramework.Field.git#v0.7.0",
"com.rpgframework.field.sharedtypes": "https://github.com/KandyMan1990/RPGFramework.Field.SharedTypes.git#v0.4.1",
"com.rpgframework.hashing": "https://github.com/KandyMan1990/RPGFramework.Hashing.git#v3.0.0",
"com.rpgframework.localisation": "https://github.com/KandyMan1990/RPGFramework.Localisation.git#v4.2.1",
"com.rpgframework.menu.sharedtypes": "https://github.com/KandyMan1990/RPGFramework.Menu.SharedTypes.git#v0.7.0"
```

---

## Setting up

1. **A field scene** holding a `FieldModuleMonoBehaviour` (GameObject > RPG Framework > Field > Field Module makes one,
   with its camera) with:
   - the **Cinemachine Brain** on the scene's camera, set to cut: it takes its view from each field's own camera
     (Cameras, below);
   - the **Panel Renderer** its dialogue windows are drawn in, showing Core's `Runtime/Dialogue/UXML/Root.uxml`; the
     create menu sets it up, and a player build refuses the scene without one;
   - the scene's `InputAdapter`, on your gameplay map: the field reads its `Confirm` (talking, and a dialogue window's
     pages), `Cancel`, `Menu` (the party menu), `Pause` and `Run`, held, and moves with the action you name; a game whose player
     switches between parties with a button adds `SwitchParty`, which nothing else needs;
   - the **Pause Text**, the key of the word shown while the field is paused, such as `Pause/Pause`: its sheet loads
     with each field's. Left empty, the field pauses with nothing on screen;
   - the game's up direction, `0,1,0` for a 3D field and `0,0,1` for a 2D one;
   - how wide the player's interaction angle is, 180° by default, and how far above or below them someone can be
     talked to, 2 by default;
   - the sounds a footstep and a ladder's rung make until a script says otherwise, and how far from a perspective camera
     a step is at its quietest;
   - the **Encounter Config** random battles are counted by: how a field's rate brings checks, and how a roll divides
     among a table's four slots — how far each check raises the danger is your map's. Field's own is set as the module is made; to change
     them, make your own (Assets > Create > RPG Framework > Field > Encounter Config) and set it here.

   It also binds the field module, its list of fields (`Fields.bin`; see Export, below) and what loads a field from its
   bundle.
2. **A scene installer**, which the scene needs even while it binds nothing. Your own opcodes are bound there.
3. **In your global installer**, bind `IFieldArgsStore` to `FieldArgsStore`, `IGameOverFieldStore` to
   `GameOverFieldStore` and `IFieldResumeDataStore` to `FieldResumeDataStore`.
4. **Add the scene to your game's module and scene databases** under `FieldConstants.MODULE_ID`.
5. **Open your variable map.** Field's variables are added to it: the current field and spawn point, where each
   member of the party stood and which way it faced when the game was saved, and the game-over field and its spawn
   point. Pick the field and spawn point a new game
   starts at as their defaults, the field a game over sends the player to, and the battle music a new game starts with,
   Core's `BattleMusic`, by name.
6. **For a 2D game**, once the Fields tab lists a field, press its **Sort By Height**, so whoever is lower on the screen is drawn
   in front (*Who is in front, in a 2D field*, below).

Field's variables:

| Variable | Bank | What it holds |
| --- | --- | --- |
| `CurrentField`, `CurrentSpawn` | Persistent | where the player is, by field and spawn point; their defaults are where a new game begins |
| `PartyPoses` | Persistent | where each member of every party stood, and which way it faced, when the game was saved or the field left: a record a member (`X`, `Y`, `Z`, `Facing`), the leader first, `Party`'s count of them for each of Core's `Parties` in turn — set its count to the two multiplied, your party's size in a game with one party |
| `PartyPlaces` | Persistent | where each party waits while another is played, as many as `Parties` has: `Field`, zero for nowhere, `Spawn`, the spawn point it came in by, and `Arrived`, whether it has stood there yet |
| `GameOverField`, `GameOverSpawn` | Session | where a lost battle sends the player; only their defaults are used |
| `ScreenFade`, `ScreenFadeTransition`, `ScreenColour` | Persistent | how a script left the field's screen: faded, and by which transition, or tinted |
| `EncounterDanger`, `EncounterStepFraction`, `LastEncounter` | Session | how near the next random battle is, across fields and a scripted battle |
| `EncounterRate` | Persistent | multiplies every field's rate of random battles: 0.5 half as often, 0 none; its default is 1 |
| `DangerPerCheckWalking`, `DangerPerCheckRunning` | Session | how far each check raises the danger of a random battle, walking and running; only their defaults are used, 2 and 5 as added, each at least 1 |
| `RunsByDefault` | Session | whether the player runs unless `Run` is held, or walks unless it is; only its default is used, on as added |
| `RunSpeed` | Session | how fast the player runs, as a multiple of its own walking speed, the party's members following around it too; only its default is used, 2.94 as added, at least 1 |
| `RunTilt` | Session | how far a stick must be tilted to run, 1 being all the way, as a key or the d-pad always is; only its default is used, 0.9 as added |

---

## Fields

A field is a prefab whose root has **`FieldEntities`**: whether the field is 2D or 3D, and every entity in it. Under the
root sit the entities' bodies, spawn points, blockers, cameras and scenery. A field is loaded whole, from its own bundle and any
it shares with other fields (*Shared between fields*, below): large areas aren't streamed.

**A new field** starts from one of three shapes: **2D** (walked freely), **2D tiles** and **3D**. Make one with the Field
Designer's **New Field…** button, which also lists it, or with **Assets > Create > RPG Framework > Field > 2D Field**,
**2D Tile Field** or **3D Field**, which makes it in the selected folder. Every shape starts with a fixed camera and
spawn point 0.

- **2D:** an empty **Ground** and **Walls** tilemap to paint, the walls stopping the player, then **Props**, which characters
  walk behind and in front of, and **Above**, always over them (*Who is in front*, below).
- **2D tiles:** the same, but the ground is a Walkable Tilemap and the walls are only drawn. Paint the tile under spawn
  point 0 before exporting, since a spawn point needs a tile to stand on.
- **3D:** nothing else. Add colliders to walk among, or ground to walk on (below).

A field's name is its prefab's: scripts, saves and its bundle know it by that name, so no two fields may share one,
even in a different case.

**A tile field** is a 2D field with a **Walkable Tilemap** component on one of its tilemaps (GameObject > RPG Framework
> Field > Walkable Tilemap makes one): every character in it walks a tile at a time on that tilemap's tiles, in the four
directions of its grid, as the SNES-era games do. A 2D field without one is walked freely, sliding along what it meets.
A tile can be entered only where the tilemap has one, no blocker closes it and nothing solid stands on it — another
character, or a wall of colliders — and walking at one that cannot be entered turns the walker to face it; walking at a
character pushes it, as in a free field. Characters keep their rigidbodies, so triggers still notice them.

**A scripted move on a tile field** walks a tile at a time too: across the grid first, then up or down, to the tile its
point is in, so it always ends on a tile's centre. For another route, a script uses two moves. A tile it cannot enter is
waited at, the character facing it, until it clears or a script stops the move, and stopping finishes the step under
way. Walking up to an entity stops on the first tile within the stop distance, so a distance of 1 is the tile beside it.

**Ground for a 3D field.** Without any, characters in a 3D field walk level among its colliders and stop at them, which
suits a flat field. A kerb, a rock or the foot of a slope stops them as a wall does, as anything solid over a centimetre high
will, so a floor with colliders must be level to within that. For slopes, stairs and bridges, give it ground:

1. Install Unity's **AI Navigation** package, 2.0 or later, which bakes it. In **Window > AI > Navigation**, its Humanoid agent
   is as wide and as tall as the bodies made here; lower its *Step Height*, or characters walk up anything under 0.75.
2. With the field's prefab open, choose **GameObject > RPG Framework > Field > Walkable Surface**, which makes **Ground** under
   its root, set up.
3. Put everything solid of the floor and walls under Ground, with colliders. For stairs, lay a ramp's collider over the drawn
   steps, or a character's height jumps at each.
4. Press **Bake** on Ground's NavMesh Surface to see where characters can walk, in blue in the Scene view. A gap is where they
   cannot: a doorway too narrow, a slope over 45°, a step too high. **Export bakes it again**, saving it beside the prefab where it
   changed, so what you play is never older than the field.

Every character is then held to that surface: they follow its slopes at their own speed, slide along its edges and cannot
leave it. What is solid outside that object — a crate, a character, a blocker — stops them as in any field, so keep
anything that moves or opens there. A scripted walk goes to the ground nearest its point; `SLIDE_ENTITY` alone leaves the
ground, for a lift or a fall, and a jump, a ladder or `SET_ENTITY_POSITION` puts a character exactly where it says, until they
next walk. A closed blocker is also cut out of the ground, so nobody finding their way round is led to it.

Export refuses ground in a 2D field, a second ground, and one that bakes to nothing; an entity or a blocker under it; and a
spawn point, a character or a scripted walk's point that is off it, naming the nearest place on it.

**Ground of your own** is a component implementing `IWalkableSurface` on that object instead. An `IWalkableSurfaceBaker` in an
editor assembly has export bake and check it too.

### Cameras

**Each field is seen through its own Cinemachine camera**, placed in its prefab, whose view the field scene's camera
takes. **GameObject > RPG Framework > Field > Camera** makes one for each way a field is seen:

| Camera | For | What it is |
| --- | --- | --- |
| 2D Fixed | a 2D field that fits the screen | a camera at the centre of the field's tilemaps |
| 2D Follow | a 2D field larger than the screen | a camera locked onto the player, stopping where its view meets the edge of its bounds, which start out covering the tilemaps |
| 3D Fixed | a 3D field seen from one angle | a camera where the scene view looks from |
| 3D Follow | a 3D field the view slides across | a camera at a fixed angle, locked onto the player and moving only within its bounds |

A follow camera carries **Follow Player**, which keeps it on whoever is the player, and its bounds are a trigger
collider, so nothing walks into them. **A script can scroll a follow camera's view** to a point or onto another entity,
for a cutscene that shows something away from the player, then hand it back by scrolling onto the player; the bounds
still keep the view inside the field, and a field whose camera does not follow refuses a scroll at export. Everything
else is Cinemachine's: give a camera damping, a dead zone, or URP's Pixel Perfect Camera with Cinemachine's
pixel-perfect extension for pixel art. The field moves the camera from its own update, so it stops with the field under
the menu.

**A field can have several cameras**, one looked through at a time. Each carries a **Field Camera** naming it by an id
unique in the field, which every camera the menu makes is given; a field entered afresh starts on the lowest, and after
the menu or a battle it is on the one it was. `SET_CAMERA` changes it, cutting at once or blending over seconds. A
**camera zone** — an area whose enter script is a `SET_CAMERA` — changes it as the player walks in: give each part of
the field a zone of its own, overlapping where they meet, as the physics may report leaving one after entering the next.
A direction held through a cut follows the new camera at once.

**A camera shows at least the picture you framed, and more where the screen has room**, with nothing to set. A Field Camera's
**Shape** is the one you framed it in, 16 by 9 as it is added: a wider screen sees further to each side, and on a narrower
one, a 16:10 handheld's, the view is made taller so that none of the sides is lost. So a dialogue window stays over what you
placed it by. What is just outside your picture can therefore be seen: end the set further out, or tick **Keep Shape**.

- **Keep Shape** shows the picture exactly as framed, with black bars beside it. It is for a painted backdrop, or a set that
  ends where the picture does. A fade or a screen colour covers the bars too. Leave it off with URP's Pixel Perfect Camera, as
  both set the camera's viewport.
- **A follow camera whose field is smaller than the view** is centred on it that way and still follows the other way, the
  camera's background colour showing beyond the field. That is Cinemachine's **Oversize Window** on its Confiner 2D, which the
  create menu turns on: turn it on for one you add yourself, or the camera stops following altogether. Prefer a box for the
  bounds. Cinemachine works the bounds out again each time the screen's shape changes: a box takes a tenth of a
  millisecond, a shape drawn by hand with 40 corners took 138.

### Who is in front, in a 2D field

**Whoever is lower on the screen is drawn in front**, so a character can stand before a tree and walk round behind it. A 3D
field has this from its depth; a 2D one is given it by Unity's own sorting:

- **Your project's Renderer 2D asset sorts by height** once its *Transparency Sort Mode* is *Custom Axis*, up the screen.
  The Fields tab warns where it does not, with a **Sort By Height** button that sets it. A game seen from the side can leave it.
- **Each body has a Sorting Group**, which the presets add, so all its sprites are in front or behind as one. It is sorted by
  the body's own place, the feet, whatever a hop or `SET_ENTITY_DRAW_OFFSET` does to its visuals. Give a body you made
  yourself one, on the body and not on its visuals.

What the field is made of is drawn in this order, by each renderer's *Order in Layer*:

| Order | What is there |
| --- | --- |
| −20 | layers behind the field |
| −10, −9 | `Ground`, `Walls` |
| −1 | a bridge's deck |
| 0 | characters, `Props`, and everything a character walks round: these are the ones sorted by height |
| 10 | `Above`, over everybody |
| 20 | layers in front |

**GameObject > RPG Framework > Field > Scenery** makes what goes among them, in any 2D field:

| Item | For | How |
| --- | --- | --- |
| Prop | a tree, a table, a lamp | a sprite sorted by its pivot, which belongs at its foot, and a box round its foot to walk into |
| Building | a house, a gate | a tilemap sorted as one thing by its object's place: put that at the building's foot, paint upwards, and shape its box |
| Props Tilemap | the same, painted | each tile sorted by its own cell; a tall one's sprite has its pivot in the middle of its bottom cell |
| Above Tilemap | a roof's edge, a hanging sign | always over everybody |

In a tile field a character stands wherever the ground has a tile, whatever is drawn there, so leave `Ground` empty under a trunk
or a wall.

**A script can change it** with `SET_ENTITY_DRAW_ORDER`, for its own entity until it is set back to 0: 15 is over
everything in the field, −15 behind its ground. A 3D mesh used as a 2D character needs a transparent material, or it is not
sorted with the sprites.

### Bridges, in a 2D field

A bridge can be walked over and under. **GameObject > RPG Framework > Field > Bridge** makes one under the field's grid:

1. **Paint its `Deck`** from bank to bank, its first and last tiles on the banks themselves, so nobody steps off it into
   what it crosses.
2. **Move an `End` over each of those tiles**, a box you can size. Stepping into one, from any side, goes up onto the bridge;
   stepping off the deck comes down.
3. **Paint its railings on its `Walls`** where the field is walked freely, along the end tiles too where a wall of the ground's
   meets them, or people walk off its sides. In a tile field the deck is left only from its ends, and its railings are only drawn.
4. **Put whoever stands on the bridge under its object**, and any spawn point there.

**Which level somebody is on is their depth.** The bridge's object stands at a `z` of −1, one unit nearer the camera than the
ground, and so does whoever is on it. A script puts somebody on it by that alone, `SET_ENTITY_POSITION 4.5 2.5 -1`, as does a
jump's landing or a ladder's end, and a battle, the menu and a saved game bring everyone back to the level they were on.

- Walls, blockers and characters stop only those on their own level, and people talk, touch and are seen only on it. Somebody
  in an end can be met from both.
- An area, a gateway or an enemy's trigger is entered only from its own level, unless its trigger's **Every Level** is ticked, as a
  Camera Zone's is.
- Whoever is under the deck is drawn behind it. Give scenery under a bridge an order of −2 yourself.

For **a bridge in one painted picture**, paint the deck over it and switch the tilemap's renderer off. **A roof or a balcony**
reached by a ladder or a jump is a bridge with no ends. **A second bridge over the first** is one at −2.

### Layers, in a 2D field

A **layer** is part of the picture that moves at a speed of its own: mountains, clouds, fog. **GameObject > RPG Framework > Field >
Background Layer** and **Foreground Layer** make a sprite with a **Field Layer**, behind the field or in front of it; put the
component on a tilemap or an effect too.

| Setting | What it does |
| --- | --- |
| Follows Camera | how much of the camera's movement it follows, across and down: 0 stands in the field, 1 stays on the screen, 0.5 looks far away, −0.5 passes nearer than the ground |
| Drift | how far it moves by itself each second |
| Repeats Across, Repeats Down | repeats a sprite until it fills the screen, whatever its shape. The sprite's *Mesh Type* has to be *Full Rect* |
| Id | what a script calls it by |

A layer is where you put it while the camera is where the field's first camera, the one with the lowest id, stands in the prefab.
So distant mountains are 0.5 across and 1 down, repeating across, and clouds drift −0.5 and repeat both ways.
`SET_LAYER_DRIFT` changes how a layer drifts, a train setting off or a storm getting up, and `0 0` stops it where it is. A drift
stops with the field, under the menu or a pause, and goes on from there after a battle.

### Entities

An entity is an id, a name, its scripts and, if it is something in the world, a **body**. An entity with no body is
only its scripts, for one that plays music or sets a flag.

Bodies are built from **presets** named for what they are for:

| Preset | Built | Scripts it starts with |
| --- | --- | --- |
| Gateway | an unseen trigger area | a gateway script to write the jump in |
| Character | a kinematic rigidbody, a capsule — standing in 3D, in 2D a footprint at its feet a cell wide — and an interaction trigger | shows itself |
| Player character | the same, without the interaction trigger | names the character it plays, the first in your Character Databases until you pick |
| Enemy | the same, with a trigger reaching past its body | starts a battle as the player walks into it, then hides until the field is entered again |
| Interactable object | a solid box and an interaction trigger | — |
| Examine point | an interaction trigger only, so it doesn't block | — |
| Area | a trigger area | — |
| Camera zone | a trigger area | changes to the field's newest camera as the player walks in |
| Save point | a trigger area, with placeholder visuals | allows saving while the player stands in it |
| Plain | nothing: seen and moved by scripts, walked through and never talked to | — |

A body's visuals are your own prefab, placed as its visible object.

**The player is whoever leads the party.** An entity's init names the character it plays with
`SET_PARTY_CHARACTER`; once every init has run, the first entity still in the field playing the party's leader is the
one the player controls. The entities playing the party's other slots **follow** it (below); every other entity naming
a character is hidden — invisible and not solid — whatever its init did. A scene that needs someone shown shows them
from a script that runs after the load, such as their Default script: `VISIBILITY true`, then `SOLIDITY true`. Give a
character several entities, one per costume, and leave out the unwanted ones with `ENTITY_IN_FIELD false`. When the
party changes — a party opcode, or a menu over the field — the player is whichever entity plays the new leader,
wherever it stands, and a member following comes along. A field with no entity for the leader has no player.

**Who leads is your game's choice.** Name a character in Core's `Leader`, by its default in the Variable Map, and they lead
wherever in the party they are, so the player may reorder the party without changing who they walk as. Leave it at none, and
whoever is first leads. A script changes it with **`SET_LEADER`**, naming a character or nobody. The leader named leads only
while they are in the party being played, so a chapter without them needs nothing said.

**Whoever takes over as the leader is shown**, the old one hidden by a script or not. A scene that wants nobody seen hides the
new one on its next line. A game that hides the player while they walk about keeps them from changing who leads meanwhile, with
a Bool in the `when` of the party menu's Order entry.

**A `SET_PARTY` in a field's init puts the party back in its order** each time the field loads, undoing one the player has
chosen on the party menu. Set the party where the story changes it, in a script that runs once.

**Several parties.** Give Core's `Parties` a record for each party your game has, and a script can split the party, have
each part wait somewhere, and play one and then another:

```
SET_PARTY Knight
FORM_PARTY 1 Mage Ranger
PLACE_PARTY 1 Cave 2
SET_BOOL $PartySwitchEnabled true
```

- **`FORM_PARTY`** sets a whole party by its number, the leader first, taking each from any other. **`PLACE_PARTY`** says
  where it waits: a field, and the spawn point it comes in by. In the field being played, it is there at once.
- **A party that waits stands as it was left.** Its leader is seen, blocks the way and is talked to, by that character's own
  scripts; its followers stay as followers are. It sets off no trigger and leaves none, so a plate it stands on stays down.
- **`SWITCH_PARTY`** plays another, and the one left waits where it stands. In the same field everyone keeps their place, no
  init script runs, and the script goes on afterwards, as after a battle. In another field it is as loading a save made there,
  so the script ends, as with `JUMP_TO_MAP`. A party with no place, never given one by `PLACE_PARTY`, changes places with the
  one being played on the spot, neither seen waiting: a second group aboard a ship, or a party put aside for a dream.
- **A button for it** is your game's choice: map an action named `SwitchParty`, and the player goes to the next party while a
  script keeps `PartySwitchEnabled` on. It is refused wherever `Pause` is, and on a ladder or in a jump; pressed between two
  tiles, it waits for the step to end.
- **`REJOIN_PARTIES`** ends the split: whoever is being played is party 0, everyone else is out of any party, and the
  button is off. `SET_PARTY` then brings them back.
- **The player chooses who is in each** with `OPEN_MENU PartySelect 2`, for the first two parties. Opened with no number, it
  is the party being played. Ask for no more parties than there are people to lead them, as it cannot be left until each has a leader.
- **Guard an init that sets the whole party**, as a field's inits run again when a save is loaded there, or a party that waits
  there is played from another field: put its `SET_PARTY` inside `IF_BOOL $PartySwitchEnabled == false`, or a Bool of your own.

A new leader who waited in another party, as when party select exchanges two leaders, stands where the old one stood, and the
old one where that party waits.

**How the members follow is your choice**, **Followers** on the field module scene's Field Module component:

- **On the leader's path**, the default: each member a gap behind the one before (**Follower Gap**, in units; in a
  tile field, a tile's size, so they stand a tile apart), placed on the path the leader walked, so they pass through
  everything. They start on the leader's spot as a field is entered and spread out behind it. Following, a member is
  not solid and not talked to.
- **Inside the leader**: the members hidden with it, as in a game showing the leader alone. A new leader steps out
  where the old one stood.
- **Around the leader**: each member walks its own way, colliding as anything does, to a spot behind the leader,
  spread to either side (**Follower Distance**), standing once it is near, running at the `RunSpeed` when far behind,
  and getting round a wall between them by its own way on a 3D field's ground, or by the leader's path anywhere else. One left further behind than **Follower Catch Up**, as
  after a script has moved the leader, is put at its spot.

**Scripts direct them**, each from the member's own scripts, which a scene asks for by party slot
(`REQUEST_PARTY_MEMBER_SCRIPT`):

- **`SET_FOLLOWING false`** stops this entity following: it stands where it is, an ordinary entity again, seen, solid
  and talked to. Inside the leader, it first steps out behind it. **`SET_FOLLOWING true`** has it follow again: on the
  path it comes up behind as the leader goes; inside the leader it walks back up and goes in.
- **`JOIN_PARTY`** gathers the party at this entity: every other member walks up to it, the leader too if this is not
  the leader, the script waiting until all arrive, and then every member follows again from where it stands.
- **`RESET_FOLLOWERS`** puts every follower at once where it starts following from, as on entering the field, for a
  scene that has just moved the leader.

**A way of your own** is an `IFollowerDriver` bound in your field scene's installer or your global one, which replaces
the setting; it may wrap one of the framework's three, `InsideTheLeaderFollowerDriver`, `PathFollowerDriver` and
`AroundTheLeaderFollowerDriver`, for the following and add what is your game's. Each
frame it is handed an `IFollowerParty` — the leader's pose and each following member's — and places the members. In a 3D
field with ground, `StepFrom` gives where a walk from a point would end, held to the ground, and `TryFindWay` the first place to
walk to on a member's own way round.
The opcodes naming a **party slot**, counted from the leader, 0, and then the others in the party's order — `REQUEST_PARTY_MEMBER_SCRIPT`, `TURN_TO_PARTY_MEMBER_AND_WAIT`, `GET_PARTY_MEMBER_POSITION` and the
rest — act on whichever entity plays that slot's character, so one script serves whoever is in the party; a slot no one
fills, or no one in the field plays, does nothing.

The `HEAD_` opcodes turn a body's head on top of its animation, leaving the body as it is. A humanoid's head is found for
you; on a generic rig, pick its head bone in **Head** on the body's Field Entity. A model imported with *Optimize Game
Objects* must expose that bone. They are 3D only: a sprite has no head to turn apart from its body, so export refuses them
in a 2D field, where someone shows where they look by their facing (`SET_DIRECTION_TO_FACE_ENTITY`,
`TURN_TO_ENTITY_AND_WAIT`), and the block editor does not offer them there.

`HEAD_LOOK_AT_ANGLES yaw pitch roll seconds` turns it with nobody to look at, for a nod, a shake or a glance at the floor.
The angles are degrees from the way the body faces: a yaw above 0 is to the character's own right, a pitch above 0 is up,
and a roll above 0 tips the head to their own right shoulder. They are added to the animation, as every `HEAD_` opcode's
turn is, so `0 0 0` is the animation's own head, and `SET_HEAD_LIMITS` does not hold them back. A nod is
`HEAD_LOOK_AT_ANGLES_AND_WAIT 0 -20 0 0.2`, then `HEAD_LOOK_FORWARD_AND_WAIT 0.2`.

An **effect** is something an entity has that a script switches with `EFFECT_ACTIVATION`: a torch, steam, sparks. With an
entity selected, GameObject › RPG Framework › Field › Effect makes one under its body, with a Particle System to start
from; it moves with the entity, and export refuses one that is not under an entity. Put what it shows on it or under it:
Particle Systems, VFX Graphs (authored with the Visual Effect Graph package) and lights. It starts the way the prefab has
it. Switched off, its particles stop being made and those already out run their course, then all of it goes off. Any
script in the field can switch any of its effects.

### The Field Designer

The Field Designer is the **Fields** tab of **RPG Framework > Game Data** (Core's README, *The Game Data window*), and
lists your game's fields in a **Field Designer Data** asset, which the tab offers to create, in `Assets/RPG Framework/Editor`,
where the project has none. To start a field:

- **New Field…** makes a field of the shape picked beside it (Fields, above), asks for its name and folder, then lists
  it and saves the list.
- **Add New Field Entry** lists a prefab you made yourself, chosen on its Prefab tab.

For each field you set:

- **Prefab:** which prefab the field is, and its **exit and entry transitions** — what covers the screen as the player
  leaves for another field, and what reveals this one as they arrive — or the game's defaults.
- **Text:** the localisation sheets it loads, and its location name, chosen from any sheet's keys: the menus must load the
  sheet it is in.
- **Scripts:** every entity and its scripts, opened from the prefab.
  - Add and delete entities, scripts and blockers, and give an entity a body built from a preset.
  - Edit the selected script in the **block editor**, check it compiles, and save the field.

**What saves what:**

- **The list**, and each field's prefab, transitions and text, undo as any change in Unity does. **File > Save**, quitting the
  editor and an Export write them, and **Save Database** does at once.
- **A field's scripts and encounters** are written to its prefab only by **Save field**. Until then the window shows that it
  has something unsaved, and asks before it closes or another field is opened. A script reload, as after any change to
  your code, keeps what you have not saved.

Entities, blockers, spawn points, cameras and a 3D field's ground can also be made from **GameObject > RPG Framework > Field** while
editing a field's prefab, and effects with an entity selected.

In the block editor, the `SHAKE_SCREEN` and `SET_VIBRATION` blocks have a ▶ button that tries them with no play mode: a
shake moves the Scene view until you press it again, and a vibration runs a connected pad for its time.

### Shared between fields

A field's bundle holds its own copy of everything the field uses, so a character in twenty fields is on disk twenty times, and
is loaded again at every jump between them. **A shared bundle** holds it once. It is loaded with the first field that uses
it, stays in memory while the next field uses it too, and goes when one does not.

**Shared Between Fields**, below the list of fields, shows what is copied, the largest saving first, with how many fields use it
and what sharing it would save:

- **Choose For Me** shares the largest until little is copied, in bundles named for the largest asset in each. It
  leaves the bundles you already have alone, and does nothing until it is pressed, so press it again when an export says
  there is more to share.
- **Share…** beside a row puts it in a new bundle, or in one you have.
- **Shared bundles** lists them, each with how many fields use it: rename one, add or remove an asset, or delete it.

Every change undoes, and takes effect at the next Export.

**What to share:** what is large, such as a character's model and its animations, and what the fields a player walks between
have in common, such as a town's tileset. **What not to:** something small that two or three fields use, as each bundle is one
more file to open. Give things used in different fields bundles of their own, as what has been loaded from a bundle stays in
memory until the whole bundle goes. What Unity has built in, such as its placeholder sprites, can't be shared, and isn't listed.

**A shared shader draws as it did**: export keeps in its bundle every version of it your fields' materials use. A version
only your code turns on, by enabling a keyword as the game runs, needs a material using it in one of your fields, as it does
unshared.

### Export

**Export**, on the Game Data window's toolbar with the Fields tab shown, or **Export All**, writes the fields for a
player. It checks every field and writes nothing unless all of them pass. Among other things, it refuses:

- a script that doesn't compile;
- a request for an entity or script the field lacks;
- a body of the wrong dimension, or a dynamic rigidbody;
- an animation state the entity's Animator lacks;
- a music track or sound no music or SFX provider lists, or a stem state its track doesn't have;
- a dialogue key none of the field's sheets has, and one a line shows through a command of its own, such as
  `{Text Items/Potion}` or a character's name, naming the sheet to list on the field: these are read from the text last
  generated, so generate it before you export;
- a line asking for an item's own number, `{Amount}`, which only a description has, and a word a line shows whose own text
  holds a command, as a word's braces are shown as written;
- a jump to a spawn point its destination lacks;
- a Walkable Tilemap in a 3D field, or two in one field, and in a tile field a spawn point or character off a tile's
  centre, or a move to a written point off a tile's centre or where there is no tile;
- a field with no Cinemachine camera, a camera without a Field Camera or two sharing an id, a script naming a camera the
  field lacks, and a follow camera's bounds missing or not a trigger;
- a scroll in a field whose camera does not follow, or onto an entity with no body;
- a bridge with no deck, an end that is not over its deck, and an entity, a spawn point or a script's point off the ground's level
  with no deck there;
- two layers sharing an id, a script naming a layer the field lacks, and a layer that repeats without a sprite, or with one whose
  *Mesh Type* is not *Full Rect*;
- a bridge, a layer, `SET_ENTITY_DRAW_ORDER` or `SET_LAYER_DRIFT` in a 3D field, and `SET_ENTITY_DRAW_ORDER` for a body with no
  Sorting Group;
- a shared bundle with no name or another's, an asset in two of them or since deleted, and one that is a field, a scene, a
  script or a folder;
- a field that can be saved in, by `AUTOSAVE`, `SAVE_ACCESSIBILITY true` or `OPEN_MENU Save`, with no `PLAY_MUSIC`,
  `CROSSFADE_MUSIC` or `STOP_MUSIC` in an init script or a script one calls, and an `AUTOSAVE` in an init (*Autosaving*,
  below).

It only warns of what may be meant: a renderer that does not sort by height, a 2D body with no Sorting Group that has several sprites or a bridge to go under,
and a deck or a ground whose order would hide who is under a bridge.

It then builds the asset bundle of each field that changed since it was last built, or whose bundle is missing, and the shared
bundles, deletes those no longer needed, and writes **`Fields.bin`** into `StreamingAssets`: every field's name, sheets,
location name, transitions and shared bundles, which the field module reads as it enters. A message says what the bundles
still hold copies of, where it is worth sharing. **Nothing is compiled**, so adding, removing or renaming a
field takes an Export and no more. It records the variable map's layout and the table of opcodes, and the Game Data window
marks the fields stale when either changes, or the list.
**A player build builds again, before it starts and for its platform, the bundle of every field that changed** — its
prefab, anything the prefab uses, the code of its components, the variable map's layout or the opcodes — so compiled
scripts always address variables where the map puts them and hold the opcodes' values and arguments as they are. It writes
`Fields.bin` again too, and is refused while a field has a problem.

**From your own build steps or tests**, `IFieldBundleExport` builds the bundles and writes `Fields.bin` as Export does; it
returns the problems that stopped it, none when it built.

```csharp
IFieldBundleExport export   = new FieldBundleExport();
string[]           problems = export.BuildBundles();
```

**RPG Framework > Field > Draw Interaction and Trigger Debug** draws interaction ranges and which way each entity faces,
triggers, gateways and blockers in the Game view.

---

## Scripts

### When they run

| Type | Slot | Runs when |
| --- | --- | --- |
| `Init` | 0 Main | the field loads, before it is shown; every entity's first script |
| `Default` | 0 Main, in place of the init | once every entity's init has run, and may loop and wait |
| `OnEnter` / `OnLeave` | 2 Enter / 3 Leave | the player enters or leaves the entity's trigger; leaving interrupts an enter script still running |
| `Gateway` | 2 Enter | the player enters the entity's trigger, to leave the field; gateways can be switched off as a group |
| `OnInteraction` | 7 Interaction | the player faces the entity and presses confirm |
| `OnPush` | 6 Push | the player walks into the entity |
| `Requested` | its own choice, 1 if none | another script asks for it, by entity and script |

- **One script runs per entity at a time.** An entity has eight priority slots, 0 to 7, the most urgent 7, and a script
  runs in its type's slot however it starts. A more urgent script interrupts a less urgent one, which carries on where
  it left off once the urgent one returns. A requested script chooses its slot, as the slot decides what may interrupt
  it.
- **A change of leader runs `OnEnter` and `OnLeave` only where it makes a difference.** On the same spot nothing runs. A
  trigger the new leader is not in runs its `OnLeave`, and one they already stand in its `OnEnter`. A `Gateway` never runs for
  it: they walk out and back in.
- **Each entity runs 480 instructions a second**, so a loop can't stall the game and a script takes the same time at any
  frame rate. An entity saves up to 16 while it waits, so a stretch that long between two waits runs in one frame; a longer
  one simply carries on next frame.
- **A script carries on in the frame its wait ends**, and `WAIT_SECONDS` makes up for a frame that ends late: what one ran
  over by comes off the next, if the script reaches it in the same frame. So ten waits of 0.1 seconds in a row take a second
  at any frame rate, to within a frame. A wait for something else, a move or a window, ends on a whole frame.
- **Scratch values are Session or Temp variables.** A Temp variable is one script's own, zeroed as it starts. For a
  value two entities share — a roll one makes and another reads — declare a few Session variables as your game's shared
  scratch, and have each field set one before reading it: Session isn't saved, and nothing clears it as a field loads.

### Writing them

The block editor stacks blocks, and every argument that names something is picked from a list. Picked arguments include
entities and their scripts, fields and spawn points, music, sounds and stem states, animation states, dialogue keys and
variables. A new block starts on the first choice in each list, and changing a block's track or field moves its stem
state or spawn point to one the new choice has.

The script is kept as text, one instruction a line. A shopkeeper's interaction script might read:

```
IF_INT $story_progress >= 4
    SHOW_DIALOGUE_WINDOW 0 TestField/Welcome true
ELSE
    SHOW_DIALOGUE_WINDOW 0 TestField/Closed true
END_IF
RETURN
```

- **`$name` reads or writes a variable** from the variable map. `$items[3]` names an array's element, and
  `$leader.hp` a record's field. Any number, flag or id argument can be a variable.
- **`IF_` blocks** compare two values, with an optional `ELSE`, and close with `END_IF`. **`LABEL`s** mark where jumps
  go.
- **Names are hashed when compiled**, so reordering a list never repoints a script. A name with a space in it is
  written in double quotes, `PLAY_MUSIC "Town Theme" AllStems`, which the block editor does itself.
- **The palette only offers opcodes the field can run.** Those that act through an optional package, such as PS1 reverb,
  appear only once it is installed. Some opcodes are declared for what is still to come but don't run yet, and aren't
  offered. A game can add opcodes of its own (*A game's own opcodes*, below).

### The opcodes

What a script can do, by what it acts on. Each block in the palette says what it does.

| | |
| --- | --- |
| **Flow** | `RETURN` `REQUEST_SCRIPT` `REQUEST_SCRIPT_WAIT_START` `REQUEST_SCRIPT_WAIT_END`, each also as `REQUEST_PARTY_MEMBER_SCRIPT…`; `RETURN_TO_SCRIPT` `RETURN_TO_PRIORITY` `CALL_SCRIPT` `RETURN_FROM_CALL` `GOTO_JUMP` `GOTO_DIRECTLY` `IF_BOOL` to `IF_FLOAT` `YIELD` `WAIT_SECONDS` `NOP` |
| **The field, saving, battles and game over** | `JUMP_TO_MAP` `GATEWAY_TRIGGER_ACTIVATION` `SET_FIELD_EXIT_FADE` `SAVE_ACCESSIBILITY` `PARTY_SELECT_ACCESSIBILITY` `AUTOSAVE` `SET_BATTLE_MODE` `START_BATTLE` `GET_LAST_BATTLE_RESULT` `SET_RANDOM_ENCOUNTERS_ENABLED` `GAME_OVER` |
| **Variables** | `SET_` at each width from `BOOL` to `FLOAT`; `ADD_`, `SUB_`, `MUL_` and `DIV_` from `SBYTE` to `FLOAT`; `MOD_`, `INC_`, `DEC_`, `AND_`, `OR_`, `XOR_`, `NOT_`, `SET_BIT_` and `UNSET_BIT_` from `SBYTE` to `ULONG`; `_CLAMPED` forms of `ADD_`, `SUB_`, `INC_` and `DEC_`; `GET_RANDOM` `RANDOM_SEED` |
| **Dialogue and menus** | `CREATE_DIALOGUE_WINDOW` `SHOW_DIALOGUE_WINDOW` `SHOW_DIALOGUE_WINDOW_NO_WAIT` `SHOW_DIALOGUE_WINDOW_NO_WAIT_DISMISSIBLE` `SHOW_DIALOGUE_AT` `SHOW_DIALOGUE_AT_NO_WAIT` `SHOW_DIALOGUE_AT_NO_WAIT_DISMISSIBLE` `ASK_PLAYER_AT` `WAIT_FOR_DIALOGUE_WINDOW` `WAIT_FOR_DIALOGUE_MARK` `CLOSE_DIALOGUE_WINDOW` `SET_DIALOGUE_WINDOW_STYLE` `SET_MESSAGE_VARIABLE` `SET_MESSAGE_SPEED` `SET_MESSAGE_SKIP` `ASK_PLAYER_TO_MAKE_A_CHOICE` `MAIN_MENU_ACCESSIBILITY` `OPEN_MENU`, naming any menu declared with `[MenuName]`, your own included, and what it is opened on — a shop as a Shop Database names it for `OPEN_MENU Shop`, a character as a Character Database does for `OPEN_MENU NameEntry`, in the party or not, an entry or a category as a Codex Database does for `OPEN_MENU Codex`, or nothing for its list, how many parties it shows, or nothing for the one being played, for `OPEN_MENU PartySelect`, a number for a menu of yours opened on one, nothing for most — the script going on once it closes, `RUN_TUTORIAL`, playing one of your Tutorial Database's tutorials by its name, the script going on once it has ended or the player cancels it, `SHOW_NOTICE`, a line at the top of the screen that nothing waits on, and `SET_CODEX_STATE` and `GET_CODEX_STATE`, for an entry named as a Codex Database does, setting or reading its state |
| **The party** | `ADD_TO_PARTY` `REMOVE_FROM_PARTY` `SET_PARTY` `GET_PARTY_SLOT` `SET_CHARACTER_JOINED` `GET_CHARACTER_JOINED` `SET_CHARACTER_LOCKED` `GET_CHARACTER_STATUS` `SET_LEADER`, each naming a character as a Character Database does, or nobody for `SET_LEADER`; `GET_CHARACTER_IN_PARTY_SLOT`, who is in a slot, or 0; and for several parties `FORM_PARTY` `PLACE_PARTY` `SWITCH_PARTY` `REJOIN_PARTIES` |
| **HP, statuses and levels** | `ADD_HP` (a negative amount takes it away) `GET_HP` `REST` `SET_CHARACTER_STATUS` `ADD_EXPERIENCE` `GET_LEVEL` `RAISE_LEVEL`, each saying who: a character, `Party`, `Everyone` or a party slot such as `Slot0`. A status is named as a Status Database does, one that ends with the battle refused |
| **Money** | `ADD_MONEY` `SUBTRACT_MONEY` |
| **Items** | `ADD_ITEM` (a negative count takes them away) `GET_ITEM_COUNT`, each naming an item as an Item Database does |
| **Equipment** | `ADD_EQUIPMENT` (a negative count takes them away, those worn too) `GET_EQUIPMENT_COUNT`, each naming a piece as an Equipment Database does; `REMOVE_ALL_EQUIPMENT` and `OPTIMISE_EQUIPMENT`, each naming a character, the last holding the script until they are dressed |
| **Entities** | `SET_PARTY_CHARACTER` `LOCK_INPUT` `SET_RUNNING_ENABLED` `JOIN_PARTY` `SET_FOLLOWING` `RESET_FOLLOWERS` `VISIBILITY` `SOLIDITY` `PUSH_SCRIPT_ACTIVATION` `INTERACTION_TRIGGER_ACTIVATION` `SET_INTERACTION_RANGE` `COLLISION_TRIGGER_ACTIVATION` `SET_ENTITY_POSITION` `SET_ENTITY_ROTATION` `SET_ENTITY_ROTATION_OVER_TIME` `SET_DIRECTION_TO_FACE_ENTITY` `SET_DIRECTION_TO_FACE_POSITION` `SET_DIRECTION_TO_FACE_PARTY_MEMBER` `TURN_TO_ENTITY_AND_WAIT` `COPY_ENTITY_POSE` `ENTITY_IN_FIELD` `IS_ENTITY_IN_RANGE` `GET_ENTITY_POSITION` `GET_ENTITY_DIRECTION` `TURN_TO_PARTY_MEMBER_AND_WAIT` `GET_PARTY_MEMBER_POSITION` `GET_PARTY_MEMBER_DIRECTION` |
| **Movement** | `SET_MOVEMENT_SPEED`; `MOVE_ENTITY` `GLIDE_ENTITY` `SLIDE_ENTITY` `MOVE_ENTITY_TO_ENTITY` `MOVE_ENTITY_TO_PARTY_MEMBER` `GLIDE_ENTITY_TO_ENTITY` `GLIDE_ENTITY_TO_PARTY_MEMBER`, each also `_AND_WAIT`; `WAIT_FOR_MOVEMENT` `STOP_MOVEMENT` `SET_FOOTSTEPS_ENABLED` `SET_FOOTSTEP_SOUND` `JUMP_ENTITY_AND_WAIT` `JUMP_ENTITY_TO_PARTY_MEMBER_AND_WAIT` `CLIMB_LADDER_AND_WAIT` `SET_LADDER_ANIMATIONS` `SET_ENTITY_DRAW_OFFSET` `SET_ENTITY_DRAW_OFFSET_AND_WAIT` `WAIT_FOR_ENTITY_DRAW_OFFSET` `SET_ENTITY_DRAW_ORDER` |
| **Animation** | `SET_BASE_ANIMATION`; `PLAY_ANIMATION` and `PLAY_PART_OF_ANIMATION`, each also `_AND_WAIT`, `_AND_HOLD`, `_HOLDING` and `_LOOPING`; `SET_ANIMATION_SPEED` `WAIT_FOR_ANIMATION` `STOP_ANIMATION` `PUSH_ANIMATION_STATE` `POP_ANIMATION_STATE` |
| **The head** | `HEAD_LOOK_AT_ENTITY` `HEAD_LOOK_AT_PARTY_MEMBER` `HEAD_LOOK_AT_POSITION` `HEAD_LOOK_AT_ANGLES` `HEAD_LOOK_FORWARD`, each also `_AND_WAIT`; `WAIT_FOR_HEAD` `SET_HEAD_LIMITS` |
| **The camera** | `SCROLL_SCREEN_TO_POSITION` `SCROLL_SCREEN_TO_ENTITY` `SCROLL_SCREEN_TO_PARTY_MEMBER` `WAIT_FOR_SCROLLING` `SET_CAMERA` |
| **The screen, effects, blockers and layers** | `FADE_SCREEN` `FADE_SCREEN_AND_WAIT` `WAIT_FOR_FADE` `SUBTRACT_SCREEN_COLOUR` `ADD_SCREEN_COLOUR` `WAIT_FOR_SCREEN_COLOUR` `SHAKE_SCREEN` `STOP_SCREEN_SHAKE` `EFFECT_ACTIVATION` `BLOCKER_ACTIVATION` `SET_LAYER_DRIFT` |
| **Music and sounds** | `PLAY_MUSIC` `CROSSFADE_MUSIC` `STOP_MUSIC` `MUSIC_STEM_STATE` `IS_MUSIC_PLAYING` `SET_MUSIC_VOLUME` `FADE_MUSIC_VOLUME` `FADE_MUSIC_VOLUME_FROM` `WAIT_FOR_MUSIC_VOLUME` `SET_BATTLE_MUSIC` `PLAY_SOUND` `STOP_SOUND` `STOP_ALL_SOUNDS` `IS_SOUND_PLAYING` `FADE_SOUND_VOLUME` `FADE_SOUND_PAN` `SET_ALL_SOUND_VOLUME` `FADE_ALL_SOUND_VOLUME` `SET_REVERB_PRESET` `SET_REVERB_VOLUME` |
| **The countdown** | `SET_COUNTDOWN_TIMER` `SHOW_COUNTDOWN_TIMER` `HIDE_COUNTDOWN_TIMER` `GET_COUNTDOWN_TIMER` |
| **Input** | `WAIT_FOR_BUTTON` `SET_VIBRATION` |

### A game's own opcodes

What only your game has — its own data, kept in its variables, read or changed by C# a script can't express — can be an
opcode of its own, offered in the palette under **Game** and compiled and checked as the framework's are.
**Assets > Create > RPG Framework > Field > Game Opcodes** makes a script to start from: the enum, its example opcode at
`GAME_BASE`, and the database that runs it, in one file so it compiles at once; split them as it grows.

1. **Describe it** in a `ushort` enum of your own, with the attributes the framework's opcodes use. Values start at
   `FieldScriptOpCodeRanges.GAME_BASE`, `0x8000`; the framework's are below. Every exported field holds the values, so
   give each new opcode the next one and never change or reuse one.

   ```csharp
   internal enum GameOpCode : ushort
   {
       [FieldOpCode("COUNT_CARDS", ArgumentLayout.Sequential, Summary = "Read how many of a card the player holds")]
       [Argument(0, "count", ArgumentType.Variable, VariableWidth.Int)]
       [Argument(1, "card",  ArgumentType.Byte)]
       CountCards = FieldScriptOpCodeRanges.GAME_BASE
   }
   ```

2. **Handle it** in a class of your own implementing `IFieldGameOpCodeDatabase`, which holds each opcode's value with the
   method that runs it, a dictionary as the framework's own handlers are; the field puts them in one table with its
   own as each field's VM is made, indexed by the opcode. A method reads every argument, in order, with the read its type takes — `ReadByte` for a
   `Byte` or an id (`EntityId`, `BlockerId`, `EffectId`, `CameraId`), `ReadUShort`, `ReadInt` (also for `Seconds`), `ReadFloat`, `ReadBool`,
   `ReadName` for a hashed name or key, `ReadMembers` for `Members`, and `ReadDestination` for a `Variable` — then acts. A number can come from a
   variable, as any opcode's can. It writes a result to a destination with `WriteInt` and the rest, at the width the
   destination declares: `Bool`, `Byte`, `UShort`, `Int` or `Float`. The class's constructor takes your game's services.
   `ReadMembers` takes Core's `IPartyStore` and gives the `Roster` records of whoever the line means, none where it means nobody, so a
   `RESTORE_MP Everyone` of your own sits beside the framework's `REST Everyone`.

   ```csharp
   internal sealed class GameOpCodeDatabase : IFieldGameOpCodeDatabase
   {
       private readonly ICardStore                             m_Cards;
       private readonly Dictionary<ushort, FieldOpCodeHandler> m_Handlers;

       internal GameOpCodeDatabase(ICardStore cards)
       {
           m_Cards    = cards;
           m_Handlers = new Dictionary<ushort, FieldOpCodeHandler>
                        {
                            { (ushort)GameOpCode.CountCards, CountCards }
                        };
       }

       IReadOnlyDictionary<ushort, FieldOpCodeHandler> IFieldGameOpCodeDatabase.Handlers => m_Handlers;

       private void CountCards(FieldScriptContext context)
       {
           FieldScriptDestination count = context.ReadDestination();
           byte                   card  = context.ReadByte();

           context.WriteInt(count, m_Cards.Count(card));
       }
   }
   ```

3. **Bind it** in the field scene's installer, where the field otherwise binds one holding none:

   ```csharp
   container.BindSingleton<IFieldGameOpCodeDatabase, GameOpCodeDatabase>();
   ```

A handler runs once and the script carries on, in the same frame. It acts on your game's own services, not on the field:
moving an entity, showing a message or opening a menu stay the framework's opcodes, written beside yours. Your enum
must be in an assembly a player builds.

**To wait for something of your game's**, give it two opcodes, one that starts it and one that writes whether it has
happened to a `Bool`, and have the script ask again each frame until it has. `YIELD` ends the script's turn until the
next frame, and the player and everyone else carry on meanwhile:

```
CAST_LINE 3
LABEL Waiting
HAS_FISH_BITTEN $fish_bitten
IF_BOOL $fish_bitten == false
    YIELD
    GOTO_JUMP Waiting
END_IF
SHOW_DIALOGUE_WINDOW 0 Lake/Bite true
```

**What is checked.** Export refuses a value below `0x8000` or one two opcodes share, a script name the framework or
another of yours uses, a layout other than `Sequential`, and an argument type a handler can't read: a jump, a
comparison, a bank layout's value, or one of dialogue's channels, styles and slots. As the field module enters in play,
the editor logs an opcode described but never added, and one added but never described or below `0x8000`. In the editor, every read a handler makes is checked against its attributes; a read of another type, past the
last argument or an argument left unread is logged, and the script stops there.

---

## At run time

- **Movement:**
  - In a tile field every body moves a tile at a time on its walkable tilemap. Elsewhere a body moves with a driver
    chosen from what it has: a 3D rigidbody, a 2D rigidbody, or a plain transform.
  - Bodies are kinematic. The rigidbody drivers sweep and slide along what they hit, rather than pushing or being
    pushed.
  - Everything moves in every frame, so a walk is as smooth and as fast at any frame rate. Below 20 frames a second a
    character walked freely by the player slows down instead, and on tiles one frame covers at most the tile under way and
    half the next, so a long frame never carries anyone past a trigger unseen. A body's Interpolate setting is turned off
    as the field starts, as it would only draw the body late.
  - Scripts walk entities to a point, glide or slide them there, or have one walk or glide up to another, going after them
    until it arrives: straight there, or on a tile field a tile at a time. It stops the distance you give short of them,
    from middle to middle, 1.5 in a new block; at 0 it never arrives at somebody solid, and a script waiting for it waits
    for good.
  - In 3D a walk or a glide of a body with a rigidbody is over once above or below its point, taking the point's height along
    the way until something solid stops it, so a point written a little under the floor is still reached. Only a slide goes
    straight up or down, and it counts height: sent to a point under a solid floor, it never arrives.
  - The player walks or runs. It runs at your map's `RunSpeed` times its own walking speed — 3 units a second, or a
    script's `SET_MOVEMENT_SPEED` — while the stick is tilted at least `RunTilt` and `RunsByDefault` is not turned the
    other way by `Run` held, and walks otherwise. A script holds the player to walking with `SET_RUNNING_ENABLED false`
    until they leave the field, or lets them run again; every field starts with running allowed. Bind the stick whole, `<Gamepad>/leftStick`, for its tilt to count: a composite
    of its four directions makes every tilt a full one. A script moving the player goes at its own speed.
  - In a 3D field with ground, a body with a 3D rigidbody is held to it. Everywhere else movement is physics, a tilemap or
    plain transforms. A scripted walk is straight: only a party member around the leader finds a way round, on that ground.
- **Facing:** every entity with a body faces one way, which walking turns it to at once, scripts set or turn over time,
  and interaction, the saved game and its animation read.
  - A 3D entity faces by turning its body.
  - A 2D entity never turns its sprite: it keeps the way it faces and its animation shows it through `FacingX` and
    `FacingY`. A rotation a script gives is read as Unity's 2D rotations are — none faces up the screen, and `0 0 90`
    a quarter turn anticlockwise, to the left. It stands facing down the screen, towards the camera, until something
    turns it; the player arrives facing the way its spawn point is turned.
- **Blockers** are objects in the field with an id that a script switches on and off. Switching one switches its
  colliders, its tilemap of closed cells and its visuals together, to close off part of a field.
- **Interaction:**
  - Confirm talks to whoever is most nearly straight ahead of the player, among the entities within their own
    interaction range and the field's height limit. Distance only decides who is in range. An entity can be made to
    answer only when it faces the player, by narrowing its interaction angle.
  - Which entity is the player is a script's choice, and may be none, for a field that is all cutscene.
- **Animation:**
  - An entity's base animation is one Animator state.
  - The field writes a `Speed` parameter, and `FacingX` and `FacingY` — which way the entity faces, with up the screen
    positive — so your controller decides how idle, walking and running blend, and which way a sprite looks.
  - Scripts play other states over the base one, once or looping, and can wait for them.
  - Animation events, timeline cutscenes and animated turning aren't supported yet.
- **Dialogue:**
  - Windows are addressed by channel, 0 to 7, each keeping its position and style until the field changes, when
    every window closes.
  - A window can hold the player while it waits for confirm, or leave the player free to walk away. A background one
    stays up until a script closes it, or until a press does once its script waits for it.
  - The newest window has the focus, a question keeping it until answered: only it finishes typing, turns its page or
    answers. One press closes every window that has finished, so two people speaking at once both close together.
  - A background window turns its pages while it has the focus, and lets the press through, so the player can still
    talk to someone. A dismissible one also closes on a press once it has typed, as people chatting nearby do, their
    script closing each line after a while if the player does not.
  - A question's cursor starts on the answer its script names, and cancel moves it to its cancel answer, with the
    cancel sound; the player still confirms it.
  - Text types at the player's field message speed, unless `SET_MESSAGE_SPEED` has fixed its channel's in characters
    a second, for text timed to music, until the field unloads or 0 gives it back.
  - A press finishes a message's or a question's typing early, up to its next `{Wait}`, only where your game's
    `PressFinishesTyping` says, false as Core adds it, or a channel's `SET_MESSAGE_SKIP` — `GamesChoice`, `OnPress` or
    `Never` — until the field unloads. A window the player does not answer always types at its speed, as its press is
    the field's, and a fixed speed holds nothing by itself: text timed to music that a press must not rush takes both
    opcodes.
  - **An effect lands on a word** with a mark in the text, `I said {Mark Slam}GET OUT!`, which shows nothing, and
    `WAIT_FOR_DIALOGUE_MARK`, which waits for the typing to pass it. Show the line without waiting, and it can still hold
    the player until they dismiss it:

    ```
    LOCK_INPUT true
    SHOW_DIALOGUE_WINDOW_NO_WAIT 0 Story/GetOut
    WAIT_FOR_DIALOGUE_MARK 0 Slam
    PLAY_SOUND Door 1 0 0
    WAIT_FOR_DIALOGUE_WINDOW 0
    LOCK_INPUT false
    ```

    The wait is over too once the whole line has typed, or its window is gone, so it never holds a script for good. A
    question holds the script that asks it: have another entity's wait, asked for with `REQUEST_SCRIPT` just before. Export
    refuses a mark no line the field shows on that channel has, and one a translation has lost.
- **Giving and taking equipment.** A chest with a sword in it gives one to carry, and says so:

    ```
    ADD_EQUIPMENT IronSword 1
    SHOW_NOTICE Notices/Received Equipment/IronSword 1
    ```

  - **Taking one back** is a negative count. Those carried go first, then those worn, off everyone who has joined, in the party or not,
    whichever slot it empties. Someone who has left keeps what they wear.
  - **Whether the party has one**: `GET_EQUIPMENT_COUNT IronSword true $SwordCount` counts those worn too, by the same people. With `false`
    it counts only those carried, so ask that way, and take no more than it says, to leave what anyone wears alone.
  - **Someone leaving keeps what they wear**, and comes back in it. To let the party have it, write `REMOVE_ALL_EQUIPMENT Knight` before the
    `SET_CHARACTER_JOINED Knight false`. It empties every slot, one your database says must hold something too. A piece the party has no
    room to carry stays on them.
  - **Someone back straight into a battle**, with no menu in between, is dressed by `OPTIMISE_EQUIPMENT Knight` in the best the party
    carries, as the Equip menu's Optimise does. What is best is yours to say, for both at once: how your `IEquipmentProvider` rates a
    member, or an `IEquipmentOptimiser` of your own, bound in your global installer (Core's README, *Equipment*).
  - **A chest that stays shut when nothing more fits** counts before and after. With no room, nothing is given:

    ```
    GET_EQUIPMENT_COUNT IronSword false $Before
    ADD_EQUIPMENT IronSword 1
    GET_EQUIPMENT_COUNT IronSword false $After
    IF_USHORT $After == $Before
    SHOW_DIALOGUE_WINDOW 0 Village/NoRoom true
    ELSE
    SET_BOOL $ChestOpened true
    END_IF
    ```
- **Hurting, healing and resting the party, and raising a level.** Each of these lines says who it is for:

  - `Knight`, a character, in the party or not. Nothing happens to one your variable map's `Roster` has no record for.
  - `Party`, whoever is in the party now, and `Everyone`, all who have joined, those waiting out of it too.
  - `Slot0`, whoever is in a party slot, the leader's being 0. With nobody there, nothing happens.

  So a character cannot be called `Party`, `Everyone` or `Slot0`.

  A trap takes HP, and a spring gives a quarter of each one's maximum. The amount and the percentage count together:

    ```
    ADD_HP Party -50 0 false
    ADD_HP Party 0 25 false
    ```

  - **The last value says whether zero may be crossed.** With `false` a trap leaves everyone on 1 HP at least, and a spring passes over the
    knocked out. With `true` a trap can knock out, and `ADD_HP Party 1 0 true` puts the knocked out back on their feet.
  - **Everyone knocked out in a field does nothing by itself.** A script that allows it says what comes next, a game over or a rescue:

    ```
    ADD_HP Party -50 0 true
    GET_HP Party false $Left
    IF_INT $Left == 0
    GAME_OVER
    END_IF
    ```

  - `GET_HP` adds several members' HP together. With `true` it gives the percentage of their maximum, never 0 while anyone stands.
  - `REST Everyone` is a night at an inn: HP to the maximum, the knocked out too, and every status cleared. Your game's own points, such as
    MP, are its own to restore, with an opcode of its own beside it (*A game's own opcodes*).
  - **A quest's reward** is `ADD_EXPERIENCE Party 500`, that much to each, the knocked out too. Levels are gained as after a battle, one at a
    time through your `IGrowthProvider`, and HP is not filled.
  - **Someone who joins late** is brought up to the others and rested. Read the average before they join, or their own level is in it:

    ```
    GET_LEVEL Everyone $Level
    SET_CHARACTER_JOINED Knight true
    RAISE_LEVEL Knight $Level
    REST Knight
    ```

    `RAISE_LEVEL` takes a number too, for a level the story fixes, and never lowers anyone. Going straight into a battle, add
    `OPTIMISE_EQUIPMENT Knight` after it.
  - **Nothing is shown or played** for any of these. `SHOW_NOTICE` and `PLAY_SOUND` say so, and `GET_LEVEL` before and after tells you whether
    a level was gained.
- **Telling the player something in passing**, an item found or a page added to a journal, takes `SHOW_NOTICE text name number`: a line at
  the top of the screen for your variable map's `NoticeSeconds`, the player walking on and the script too.

    ```
    ADD_ITEM Potion 3
    SHOW_NOTICE Notices/Received Items/Potion 3
    ```

  - **One text serves every item.** In `Received {Name} × {Amount}`, `{Name}` is the text of the second key and `{Amount}` the number, which
    may be a variable. With no name write `""`, or pick *(none)*; a text that shows neither ignores both.
  - **Someone's name goes in the text**, as `{Character Knight}`, so it is the name the player chose; the second key is a text as you
    wrote it.
  - **Several come one after another**, in the order they were asked for. One asked for while the screen is covered, or whose time the menu
    or a pause interrupts, waits and has its whole time; walking to another field keeps them, and a battle or a load drops them.
  - **It makes no sound**: play one on the line before.
  - The field lists the sheets of both keys, as it does a message's, and export refuses one it does not, or a text showing `{Name}` where
    none is given.
  - Restyle it through the classes `rpg-notice-line` and `rpg-notice-line-text`.
- **Autosaving:**
  - `AUTOSAVE` writes an autosave of the game as it is at that line, the party where it stands, and the script carries on
    in the same frame. Nothing autosaves by itself, so put one wherever your game has a checkpoint: before a boss, after a
    long scene. How many are kept is the variable map's `AutosaveSlots`.
  - Nothing is shown. Show a line or an effect of your own beside it for the player to know.
  - **Put it before what should happen again.** A load runs the field's scripts from the start with the variables as they
    were saved, so what a script does after its `AUTOSAVE` is not in it.
  - **A script that starts by itself runs again after a load**: a default script, or the enter script of an area the player
    is standing in. An `AUTOSAVE` there would be written over an older one at every load, so set a flag before it and test
    the flag first, or save in the area's leave script.
  - **The field must say what music it has.** Walking in, a field that says nothing plays on what the last one left; after
    a load there was no last one, so it would be silent. Export asks a field that can be saved in for a `PLAY_MUSIC`,
    `CROSSFADE_MUSIC` or `STOP_MUSIC` in an init script, which starts nothing again if the song is already playing. If a
    script changes the song and then saves, have the init test the same flag and pick the song. A game whose variable map
    allows saving everywhere, `SaveEnabled` true, has no script for export to go by.
- **Scrolling:**
  - A scroll moves the view from wherever it is to a point or onto an entity, over seconds, steadily or easing in and
    out, or at once; `WAIT_FOR_SCROLLING` waits for it to arrive. A point stays put; an entity is followed as it moves,
    and the player is followed again after a scroll onto the player.
  - The player can still walk while the view is away, unless the script locks input.
  - A jump to another field starts with the view on the player; after the menu or a battle it is where the script left
    it.
- **Cameras:**
  - `SET_CAMERA` looks through another of the field's cameras: at once, or blending over seconds, steadily or easing in
    and out. A blend cut short by a battle comes back finished.
  - Every follow camera follows the same view, so a scroll carries on across a change between them.
- **Input:** `WAIT_FOR_BUTTON` waits for a press of a button action, picked by name from your input actions,
  made after the wait began — through a script's input lock, as a game-over screen waits for confirm.
- **The screen:**
  - Scripts fade the screen out and back in beneath the message windows, so a message can show over a black screen,
    through any transition or the field's own exit and entry transitions, or at once.
  - They take a colour from the screen or add one, at once or over seconds, as a tint or a flash.
  - A fade and a colour are one state, each replacing the other, and where a script leaves it is saved: a field left
    faded or tinted is still so after the menu, a battle or a load.
  - The colours, and the default subtractive fade, need URP (Core's README).
- **Leaving a field:** a gateway or a script jumps to another field and spawn point, the screen covered by the field's
  exit transition and revealed by the next field's entry transition, unless a script has turned the exit's cover off
  because it faded the screen itself. The player can walk and talk as a field fades in, whether arriving, back from
  the menu or a battle, or after a load. The menu button opens the party menu when the field allows it and the screen
  is clear — not while it fades in, nor while a script's fade plays or holds it covered — and a script can start a
  battle or end the game.
  - A battle names what is fought and where, separately, and carries its own flags. Whether losing it, or a countdown running out, ends the
    game is the battle mode's, which a script sets and the game saves; after the battle, a script reads how it ended.
  - Random battles come from a **Field Encounters** component on a field's root, which the Field Designer's Encounters
    tab edits: the seconds of walking between them on average, 0 for none, and four slots of what is fought and where,
    the first picked half the time, then a quarter, three sixteenths and a sixteenth, so a group in two slots comes up
    more often. Only the player's own walking counts, not
    while the screen fades or is held covered, and a script can stop them on a field. Running brings them sooner, each
    check raising the danger by your map's `DangerPerCheckRunning` rather than `DangerPerCheckWalking`. A game wanting its own kind binds an
    `IFieldEncounterDriver` in the field scene's installer, which reads from `PlayerWalkArgs` how long and how far the
    player walked, where to, and whether it ran; one with enemies on the field starts its battles from their scripts.
  - **A status can cost the party HP as the player walks**, as your Status Database says (Core's README, *Statuses*): the same
    walking counts, random battles stopped or not, running as the walk over the same ground, and it never takes a member's last HP.
  - A game over sends the player to the game-over field your map names, entered afresh: a field like any other, whose
    scripts decide what it shows and when the game goes back to the title.
  - Returning from the menu or a battle puts the field back as it was: positions, animations, visibility, blockers, the
    camera and more.
  - Arriving in a new field starts it afresh.
- **Saving:**
  - Saving is allowed where your game's policy says: anywhere, or only where a script allows it, such as at a save
    point.
  - The player's position and facing are saved with the game, and a loaded game resumes in the field it was saved in.
- **The countdown:**
  - Scripts set it in seconds and show it where they choose, as minutes and seconds with a blinking colon; a battle
    carrying it shows it in the same place. It counts down beside the play time, in every module, shown or not, and is
    saved with the game.
  - A battle won as the time runs out is won: the battle stops reacting to the countdown once the fight is over, and a
    script that hides the countdown straight after `START_BATTLE` ends nothing when it reaches zero.
  - Shown and at zero, it sends the player to the game-over field, as a lost battle does, unless the battle mode lets it
    run out. Hiding it ends a timed stretch early.
  - Restyle it through Core's `rpg-countdown` class, which battles share.
- **Pausing:**
  - `Pause` stops the field where it stands, still on screen: nothing moves, scripts and their waits hold, and the
    play time and the countdown stop. The music plays on, and the Pause Text blinks in the middle of the screen until
    `Pause` is pressed again.
  - It is refused while the screen is fading, while `MAIN_MENU_ACCESSIBILITY` keeps the menu shut, while a script has
    locked the player's input, and while a message that holds the player shows, a question among them. A message in
    the background, which the player can walk away from, carries on typing under the pause.
  - In a built game, the field pauses itself as the window loses focus, wherever `Pause` would have paused it, and stays
    paused until `Pause` is pressed. Where `Pause` is refused, the game plays on, with **Run In Background** on in the
    Player Settings. In the editor it never pauses itself, as every click outside the Game view takes the focus.
  - Restyle its window through Core's `rpg-pause` class and the word through `rpg-pause-word`.
- **Music:**
  - Scripts play, crossfade and stop music, and switch its stem states.
  - They set or fade its volume, Core's `SongVolume`, which is saved so it outlasts the menu and battles, and plays
    under the player's own music volume.
  - They set the battle music, which every battle plays until a script sets another, and which is saved.
  - A battle pauses the field's music, unless it keeps it playing, and the field picks it up where it was on the
    return, fading it in over a second as the battle's fades out, with its echo and reverb as they were.
  - A battle that keeps the music but plays its victory fanfare leaves the fanfare playing; the script that started it
    fades it out and starts what comes next.
- **Sounds:**
  - `PLAY_SOUND` plays a sound at a volume and pan on a channel, 1 to 32, which holds one sound, a new one replacing it;
    channel 0 keeps none. `STOP_SOUND`, `FADE_SOUND_VOLUME` and `FADE_SOUND_PAN` reach it again by its channel.
  - A change of field leaves the channels playing. `STOP_ALL_SOUNDS` stops them all at once, and every other sound
    effect playing: one on channel 0, a footstep, a menu's. A sound played afterwards plays as usual.
  - `SET_ALL_SOUND_VOLUME` and `FADE_ALL_SOUND_VOLUME` reach the same sounds, taking each to one volume in place of its own.
    A sound played afterwards is at its own volume, so to fade a scene out while someone walks, turn footsteps off too. A
    sound faded to nothing plays on unheard, into the next field as well, until it is stopped: fade, wait, then
    `STOP_ALL_SOUNDS`.
  - `IS_SOUND_PLAYING` stores whether a channel's sound is playing, from when it is asked for until it is stopped or ends,
    so a script can wait for one to end by asking each frame.
  - A looping sound on a channel stops for a battle and starts again after it, from where it had got to. Looping
    ambience is a looping sound played in `Init`.
  - Footsteps are off until a script turns them on, and becoming the player turns on the player's. A step sounds at two
    points of the walk animation, set on the body's Field Entity, panned by where the entity is on the screen and
    quieter further from a perspective camera.

---

## Sample

**2D Field Sample**: a field module scene for a 2D game, `FieldModule`, and two fields joined by a gateway each way,
drawn with Unity's built-in sprites:

- `SampleField`, walked freely and larger than the screen: ground walled in, with pillars, a 2D Follow camera, a player
  character playing the Starter's first character, `Knight`, a villager who turns to face whoever talks to them, a save
  point, and a checkpoint before the gateway, an area with nothing to see that autosaves as the player walks out of it;
- `SampleTileField`, a tile field walked a tile at a time, seen through a 2D Fixed camera: its ground the Walkable
  Tilemap, a wall across it, and a villager standing in the way, who steps aside when talked to, across and then up,
  and comes back.

The characters share an Animator controller whose blend tree reads `FacingX` and `FacingY` and moves a marker to the
side they face, as a sprite sheet's frames would. Its scene installer has nothing of the fields to bind, as they are read from
the `Fields.bin` your export writes, and its input adapter uses the `Player` map of the RPG Framework Starter sample's actions: it runs as the field of the
Starter's game, whose README says how to set it up, exporting the fields among the steps.

---

## Tests

The tests are in `Tests/Editor`, on Unity's Test Framework. They compile only in a project that lists the package as
testable: add it to `testables` in `Packages/manifest.json`,

```json
"testables": [
  "com.rpgframework.field"
]
```

then open **Window › General › Test Runner** and run the **EditMode** tests. They run scripts' bytecode through the VM —
maths, comparisons, waits, priority slots, requests between scripts, init, and what scripts ask the field for — compile
and run every opcode's new block, and test the compiler, the block editor's text and a new block's choices, the opcode
list, who confirm talks to, 2D facing, walking a tile field under input and by script, walking over and under a 2D field's
bridges, where its layers stand, walking a 3D field's ground, and
export's camera, audio and tile checks. With AI Navigation installed there are more, on ground they bake: walks, ways round, and
export's bake and checks. The field itself,
which needs loading in play mode, is not tested yet.
