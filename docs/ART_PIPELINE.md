# Art Pipeline

How a 3D character goes from an idea to the game; buildings and props follow the same steps without the rig, with the differences in [Environment models](#environment-models). How it should look (proportions, heights by role, fur, textures, colours, VFX) is in [`STYLE_GUIDE.md`](STYLE_GUIDE.md); this file covers the technical rules every character follows, so Unity and the battle code can use it without special cases.

**Only what the game uses goes into the repo:** the exported `.fbx`, the `.clips.json`, the textures and the concept. The `.blend` files and the Blender scripts (export, reference images) stay on the disk of the developer who makes the model, never in the repo.

## Steps

1. **Character sheet:** copy [`design/characters/TEMPLATE.md`](design/characters/TEMPLATE.md) to `docs/design/characters/<Name>.md` and fill in role, look, abilities, animations, VFX and sounds.
2. **Concept:** a concept sheet in `Art/Concepts/<Name>.png` (front and side silhouette, colours, key features, battle pose).
3. **Model** in `<Name>.blend`, on your own disk.
4. **Texture:** bake the albedo texture from the sculpt in the same `.blend`.
5. **Rig and animate** in the same `.blend`.
6. **Export** with the export script (below) into `Assets/Art/Characters`.
7. **In Unity:** the importer applies the clip settings automatically. Adding the character to the game (`UnitCatalog`, `UnitDefinition`, encounter) is a separate task.
8. **Tick the asset checklist** in the character sheet.

## Names and folders

The character name is one English word or PascalCase phrase, the same everywhere: `Bies`, `Wolf`, `LadyMidday`.

| What | Where |
|---|---|
| Character sheet | `docs/design/characters/<Name>.md` |
| Concept | `Art/Concepts/<Name>.png` |
| Blender source | `<Name>.blend` on your own disk, never in the repo |
| Exported model | `Assets/Art/Characters/<Name>.fbx` |
| Clip data | `Assets/Art/Characters/<Name>.clips.json` (written by the export script) |
| Texture | `Assets/Art/Characters/Textures/<Name>_Albedo.png` (written by the export script) |
| Portrait | `Assets/Art/UI/Portraits/<Name>.png` |

Inside the `.blend`:
- the armature object is `Rig`, the mesh object is `<Name>`;
- bones are lower-case English, with `.L` and `.R` suffixes for sides (`arm.L`, `leg.R`) so Blender can mirror them;
- the root bone is `root`, at the origin.

## Scale and orientation

- **Units:** 1 Blender unit = 1 metre. Model at the final in-game size; the unit's `modelScale` stays 1 and its `height` is the height the export script prints.
- **Up and front:** Z is up, the character faces −Y (you see its face in Blender's front view, numpad 1). The battle code turns heroes and enemies towards each other; never model a character facing sideways.
- **Origin:** the object origins and the root bone sit on the ground between the feet, at the world origin.
- **Apply transforms:** rotation and scale of the rig and the mesh are applied (Ctrl+A) before export.
- **Height:** the target height for each role is in the style guide.

## Budgets

Up to six characters are on screen on a phone at once.

| | Regular | Elite and boss |
|---|---|---|
| Triangles: aim for | 3,000–6,000 | 5,000–8,000 (the Bies has 5,444) |
| Triangles: never more than | 8,000 | 12,000 |
| Texture | 1024 × 1024 | 2048 × 2048 |

- Bones: up to 60, at most 4 bone weights per vertex.
- One material and one albedo texture per character (PNG, sRGB), so a character is one draw call; the export warns when more materials are used. No normal, roughness or metallic maps: shading comes from the toon shader.
- Weapons and other equipment will be separate models with their own material, attached to a hand bone in the game; their rules come with the equipment work.

## Rig

- One armature per file, with every mesh parented to it through an Armature modifier.
- Unity imports it as a Generic rig. Humanoid-style bone names are not required.
- Constraints and IK are fine while animating; the export bakes the result.
- Heroes and humanoid enemies can start from Rigify; quadrupeds need their own rig. Keep only the bones the animations need.

## Animation

- 30 fps.
- One Blender action per clip, named exactly as the code plays them:

| Clip | Loops | Typical length | Notes |
|---|---|---|---|
| `Idle` | yes | 40–60 frames | first and last pose identical |
| `AttackWindup` | yes | 8–16 frames | the held wind-up pose before the strike. Optional and not played now: the block slows down the `Attack` clip just before its `OnHitFrame` instead |
| `Attack` | no | 20–30 frames | starts from the `AttackWindup` pose when there is one; needs the `OnHitFrame` marker |
| `Cast` | no | 25–35 frames | the special ability; needs the `OnHitFrame` marker |
| `Rage` | no | 50–75 frames | heroes only: the Rage action, the showiest move of the hero; needs the `OnHitFrame` marker. An ability plays it when its `AbilityVisuals` names the `Rage` state |
| `Hit` | no | 10–15 frames | returns to the idle pose |
| `Death` | no | 25–40 frames | ends lying on the ground |
| `Victory` | yes | 30–60 frames | first and last pose identical |
| `Sit` | yes | 90–150 frames | heroes only: sitting by the campfire in the Stronghold; first and last pose identical |

- Set each action's frame range (Action → Manual Frame Range); the export uses it.
- **`OnHitFrame`:** in the Action editor, turn on Show Pose Markers and add a pose marker named `OnHitFrame` on the frame the blow lands or the spell fires. The game shows damage on that frame, so it must match the motion.
- **`OnCutFrame`** (optional): a marker on every earlier cut of the same clip that touches the target. The game shows a light hit there, without damage.
- Other actions in the file (tests, work in progress) are fine; the export leaves them out.
- **`Sit`:** the origin stays where the hero would stand, in front of the stump. The stump (`Stump.fbx`) is 0.51 m high, about 0.35 m in radius, and its middle is 0.6 m behind the origin (+Y in Blender). The feet stay flat on the ground, and the hands, the weapon and the cape stay out of the stump. A hero without this clip stands in `Idle` by the fire.
- Heroes will need more clips (support, block). They are added to this table together with the code that plays them.

## Export

The export script (`export_character.py`) is kept with the Blender files, outside the repo. Run it with the repository folder as the target:

```bash
blender -b <your folder>/Bies.blend -P <your folder>/export_character.py -- <repo>/Assets/Art/Characters
```

`blender` is your Blender 5.x executable; use its full path if it is not on `PATH`. The script:
- runs only from the command line with `-b`, because it changes the open file while it works (in an open Blender a later Ctrl+S would save those changes);
- checks the rig, the mesh, the clips and the `OnHitFrame` markers, and stops with a clear message if something is missing; `AttackWindup` is exported when it exists;
- warns about unapplied transforms (in any rotation mode), more than one material, a wrong frame rate, extra actions and budgets;
- leaves out preview outlines (a Solidify modifier with flipped normals or named `Outline`), because the toon shader draws the outline in the game;
- writes `<Name>.fbx` and `<Name>.clips.json` to `Assets/Art/Characters` and the material's image texture to `Textures/<Name>_Albedo.png`, linked from the FBX so Unity assigns it, and refuses to overwrite a file that is not locked;
- exports the material through its Principled BSDF, so a preview node setup (toon ramp, mix shaders) may stay in the `.blend`;
- prints the triangle count, bone count and height, measured on the first frame of `Idle`, the pose the unit stands in (use the height for the unit's `height`).

Pass another folder after `--` to export somewhere else for a test.

## Version control

- Every binary in the repo (`.fbx`, `.png`) is in Git LFS and lockable. Lock each existing file before you change it and unlock it after the merge, as [`CONTRIBUTING.md`](CONTRIBUTING.md) shows.
- A character is added or changed in its own `art/` PR, with no gameplay rule changes. Code that puts the character into the game comes in its own PR.
- Commit the export, the texture and the concept together with their `.meta` files; never the `.blend`.

## Environment models

Buildings, trees and props (for example the Stronghold's, listed with their concept sheets in [`STYLE_GUIDE.md`](STYLE_GUIDE.md#sacred-oak-stronghold)) follow the character steps without the rig and the animation. Only the differences are here.

### Names and folders

The model name is the concept sheet's name: `Forge`, `SacredOak`, `Palisade`. One `.blend` per sheet holds every object drawn on it.

| What | Where |
|---|---|
| Concept | `Art/Concepts/<Place>/<Name>.png` (for example `Art/Concepts/Stronghold/Forge.png`) |
| Blender source | `<Name>.blend` on your own disk, never in the repo |
| Exported model | `Assets/Art/Environment/<Place>/<Object>.fbx`, one per object |
| Texture | `Assets/Art/Environment/<Place>/Textures/<Name>_Albedo.png`, one per `.blend` |

Inside the `.blend`:
- a building and its ruined variant are two objects, `<Name>` and `<Name>Ruined` (`Forge`, `ForgeRuined`), with the same origin and footprint, so the scene swaps one for the other in place. In `Stronghold.layout.json` the lights and effects of a building carry its `group` (`Forge`, `Hut`, `Tavern`, `Shop`), so they go out while it is in ruins;
- a kit names each piece after the kit: `PalisadeStraight`, `PalisadeBroken`, `PalisadeEnd`; `GraveCross`, `GraveMarker`, `Headstone`, `GraveMound`, `Bones`;
- separate props drawn with a building (the Forge's anvil and trough) are their own objects in its `.blend`: `ForgeAnvil`, `ForgeTrough`.

### Scale, origin and orientation

- 1 Blender unit = 1 metre, at the size given in the model list; Z is up.
- The Stronghold's camp render scene is modelled at half size; its conversion doubles every model and the layout, so the game gets the models at real size.
- The front (the door, the shrine, the side the camera sees) faces −Y, as for characters. The scene turns each model into place.
- The origin is on the ground at the centre of the footprint, so a model stands on the ground at Y 0 in Unity.
- Apply rotation and scale before export.

### Budgets

The whole Stronghold is on screen at once, so the budget is shared.

| | Building (each variant) | Large prop (Sacred Oak, dead tree) | Small prop or kit piece |
|---|---|---|---|
| Triangles: aim for | 2,000–4,000 | 1,500–4,000 | 100–800 |
| Triangles: never more than | 6,000 | 6,000 | 1,500 |
| Texture | 1024 × 1024, shared by the building and its ruin | 1024 × 1024 | one 1024 × 1024 atlas per kit |

- The whole Stronghold scene stays under about 100,000 triangles, characters included.
- One material and one albedo texture per `.blend`: a building, its ruin and its separate props share one atlas, and every piece of a kit shares one atlas, so the scene needs few draw calls.
- Texel density about 200 px per metre, even across the atlas; the Stronghold camera is far, so detail comes from shapes, not from the texture.
- No normal, roughness or metallic maps, as for characters.

### Modelling and texture

- Model straight in low poly from the reference images; a high-res sculpt is optional and only worth it for organic shapes (the Sacred Oak's trunk and roots, the dead trees).
- Chunky, slightly irregular shapes: logs, planks and stones are a little crooked and uneven in size, never perfectly straight or repeated. Silhouette breaks (roof edges, broken planks, chimney stones) are real geometry; small detail goes into the texture.
- A ruined variant starts as a copy of the intact model: break the roof, walls and props on that copy, so its shape and footprint stay the same. Its burnt and broken areas get their own islands in the shared atlas.
- Leaf crowns are a few big closed clumps, not single leaves or cards. The Sacred Oak is the exception: its crown is a dense mass of big drawn leaves.
- Texture as for characters: flat colours from the land palette with light baked ambient occlusion, following the texture rules of the style guide.
- Lights, flames, glows, mist and wisps are not part of the model. Mark where they go with empties named `Light`, `Light.001`, ... (a hearth, a window, a lantern, a candle) and `Label` (where the place's name label sits), placed in the object's hierarchy; the scene builder reads them.

### Look in the game

- Environment models use the `Featherguard/Toon` shader and its outline, like characters, so the Stronghold reads in the same style.
- Models at the edges of the scene (dead trees, palisade) may use the background softness the style guide allows, but never more detail than the buildings.
- Colliders are not modelled: the scene builder adds simple ones for the places the player taps.

### Export

- Every object in the `.blend` is exported to its own FBX at its origin, with the shared texture, into `Assets/Art/Environment/<Place>`. Export by hand or with your own script, with these settings: **Selected Objects**, Apply Scalings **FBX All**, Forward **−Z**, Up **Y**, Smoothing **Face**, no animation.
- The object's one material is named after the shared texture without `_Albedo` (`Forge` for `Forge_Albedo.png`, also on `ForgeRuined` and `ForgeAnvil`); the scene builder finds the texture by that name.
- Lock and commit exactly as for characters (see [Version control](#version-control)): one `art/` PR per model or kit.

### World map

The world map (`Assets/Art/Environment/WorldMap`) is one Blender scene of the whole valley, converted to models and `WorldMap.layout.json` the way the Stronghold is. Only the differences are here.

- **Scale:** 1 Blender unit = 1 metre for the terrain and the layout, about 260 × 180 m. The landmarks are modelled at real size and enlarged by their instance scale in the layout (×0.6 to ×3), because the map is a model seen from far above and real-size objects vanish in the frame. The scene builder shrinks the whole map evenly when it places it, so the scene's light, shadow and fog distances stay those of the other scenes.
- **Models:** one FBX per landmark (`Map<Name>`: `MapStronghold`, `MapStrongholdCrown`, `MapKalinovBridge`, `MapRyeStooks`, `MapRyePatchA`–`C`, `MapScarecrow`, `MapRoadsideCross`, `MapLanternPost`, `MapSignpost`, `MapReeds`, `MapJetty`, `MapBaldMountainPeak`, `MapRockA`–`D`, `MapDeadForest`, `MapDeadForestSparse`, `MapNavGraves`, `MapNavGravesB`) and one per terrain piece (`Terrain<Land>` for each land, `TerrainStronghold`, `TerrainRiver`, `TerrainEdge`). A land's terrain piece is also its tap area. Neighbouring terrain pieces share their border vertices, so there are no gaps.
- **Budget:** the whole map, every instance counted, stays under 80,000 triangles; the terrain under 30,000.
- **Atlases:** one 1024 × 1024 albedo per land (`RyeFields`, `Marshes`, `BaldMountain`, `OldForest`, `Nav`) for its terrain and landmarks, and `Stronghold` for the Stronghold, the bridge, the river and the edge. The material is named after the atlas. `MapStrongholdCrown` uses the material `SacredOakLeaves` and the Stronghold's `SacredOakCrown_Albedo.png`; it has no texture of its own. Variants of one landmark share their UVs.
- **Empties** in the scene, written to the layout in Unity coordinates:

| Empty | Layout entry | What it marks |
|---|---|---|
| `MapCamera` | `camera` | The one fixed camera |
| `<Land>Label`, `<Land>Activities` | `lands` | The centre of the land's name label and the top centre of its row of activity buttons |
| `StrongholdLabel` | `stronghold` | The Stronghold's name label |
| `<Land>Mist` | `effects`, kind `LockedMist` | The box the mist over a locked land fills |
| `LightCampfire`, `LightRyeLantern` | `lights` | The two warm lights |
| `EffectCampfire`, `EffectRyeLantern`, `EffectDragonFire`, `EffectForestGlow`, `EffectMarshWisps`, `EffectNavGhost`, `EffectGroundMist.001`… | `effects`, kinds `Campfire`, `Lantern`, `DragonFire`, `ForestGlow`, `MarshWisps`, `NavGhost`, `GroundMist` | Where each effect sits; an effect's `extent` is the size of its empty |

- Each entry of `models` is one instance: `name` (the FBX), `position`, `yaw` and `scale`.

## Material and potion icons

The material icons, the potion icons and the rarity frames are vector art drawn by Illustrator scripts, so each set stays consistent and can be redrawn at once.

- **Source:** `Art/Illustrator/icon_kit.jsx` holds the colours, the frame per rarity, the drawing helpers and the export; `material_icons.jsx`, `potion_icons.jsx` and `equipment_icons.jsx` hold one drawing function per icon and write to `Assets/Art/UI/Materials`, `Potions` and `Equipment`. Potions have no rarity, so their icons have no frame.
- **Run it:** in Illustrator, File > Scripts > Other Script..., or `Illustrator.exe Art/Illustrator/material_icons.jsx`. It opens a new document with one artboard and layer per icon (editable vectors) and exports a 256 × 256 PNG per artboard to `Assets/Art/UI/Materials` (`Frame_<Rarity>.png` for the empty frames, `<Material>.png` for the icons).
- **Redrawing:** the PNGs are lockable LFS files and read-only until locked; lock them (`git lfs lock`) before running a script again, or Illustrator cannot overwrite them.
- **Import:** the PNGs are sprites (`TextureImporterType.Sprite`, single, no mipmaps, alpha is transparency), like the generated icons.
- **Change a look:** change the script and run it again rather than editing a PNG, so the next run keeps the change. A new material is a new drawing function and a row entry.

## Character workflow

What worked for the Bies, the first hand-made character. Follow it for every new character; the Wolf, the first quadruped, added step 6b and the quadruped notes in step 7.

### 1. Concept and references

- Make an orthographic sheet: front, side and back in one row, at one scale, on one ground line, in flat light and a neutral A-pose (arms about 45° from the body, hands open). A top view is optional and rarely consistent; use it only as a hint.
- Check it before modelling: horns, shoulders, knees and feet must sit at the same height in every view. Where the views disagree, take widths and heights from the front and depth and posture from the side.
- In Blender, crop the sheet into one image per view and add them as reference image empties in a `<Name>_Refs` collection: front on the XZ plane, side on the YZ plane, back facing +Y, scaled so the feet are at Z = 0 and the top matches the target height. Pack the images into the `.blend`.

### 2. Blockout and high-res sculpt

The sculpt may be made by hand or start from a ready-made base whose licence allows use in the game. A base replaces only the sculpt: fix its proportions and shapes to match the sheet and the style guide, then make the game mesh, UVs, texture and rig in the steps below. Ready-made motions are allowed on the same terms: transfer them to our rig, then correct the arms, the feet and the weapon.

- Block out proportions with simple shapes (a skin-modifier skeleton works well) and compare them with the references in orthographic views before adding detail.
- Draw the direction of fur, hair or cloth on the model first, so the sculpt and the texture follow one flow.
- Sculpt one welded body mesh (voxel remesh, X symmetry on). Shape fur, hair and cloth as the style guide describes.
- Keep separate objects for parts that move or stay hard: lower jaw (origin at the hinge), teeth, eyes, claws or nails, horns and weapons.
- Create vertex groups per region (for example fur, bare skin, silhouette tufts); they are masks for sculpting and for the texture.

### 3. Retopology to the game mesh

- Aim for the triangle range in the budget table, well under the limit.
- Quads with clean edge loops around shoulders, elbows, wrists, hips, knees, ankles, the neck and the corners of the mouth. An even automatic quad remesh needs these loops added by hand before skinning.
- Exactly symmetric: build one half with a Mirror modifier and apply it.
- Silhouette features (horns, tufts, ears, claws) stay real geometry; small detail goes into the texture.
- Join everything into one mesh named `<Name>`, including the jaw and horns, so the character is one skinned mesh with one material.

### 4. UVs

- One 0–1 atlas for the whole character, no overlaps (mirrored halves get their own islands).
- Even texel density, about 500 px per metre on a 2048 texture; give the head 1.3× and hidden areas less.
- Island margin at least 8 px on 2048 (4 px on 1024).
- Hide seams from the battle camera: along the back of the spine, under the arms, on the inner side of arms and legs, under the jaw and under the mane or hair.

### 5. Baking and texture

- Bake from the sculpt onto the game mesh: ambient occlusion and a cavity mask, plus region masks from the vertex groups. They are folded into the albedo, not separate maps in the game.
- Build the base colour from flat colours per region and multiply the bakes in lightly, following the texture rules of the style guide.
- Connect the albedo to the Base Color of the material's Principled BSDF; the export saves it as `Assets/Art/Characters/Textures/<Name>_Albedo.png`.

### 6. Rig and skinning (biped)

- Layout:
  - `root` at the origin; it does not deform and is never animated.
  - A centre-of-gravity control.
  - `pelvis`, three spine bones, `chest`, two neck bones and `head`.
  - `jaw`, with its head at the hinge.
  - Ears, tail and hair or mane chains of one or two bones.
  - `clavicle`, `upper_arm`, `forearm` and `hand` per side, and two bones per finger.
  - `thigh`, `shin` and `foot` per side; digitigrade legs add a `metatarsal`.
- The 60-bone limit counts every bone, including controls and helpers. Give each helper one job or merge it: a single helper per leg can be both the IK target (its head) and the aim point (its tail).
- IK controls for the feet with knee poles. Arms need an FK/IK switch, FK for swings and IK only for planted hands (see Animation).
- Elbows and knees are hinges: lock the other two axes in the IK settings and set IK limits there. Limit Rotation constraints alone do not affect the IK solver.
- Skinning:
  - Start from automatic weights.
  - Put rigid parts (horns, teeth, eyes, claws) 100% on one bone, and the lower jaw 100% on `jaw`.
  - Limit to 4 influences per vertex, remove weights under 0.01 and normalize.
  - Test extreme poses (arms up, deep crouch, head turn, jaw open) before animating.

### 6b. Rig and skinning (quadruped)

What the Wolf, the first quadruped, uses:
- Layout:
  - `root` at the origin; it is never animated.
  - `ctrl_cog` above the middle of the back carries the whole body. A fall or a sit is a move or roll of `ctrl_cog`, not of `root`.
  - `pelvis`, two spine bones, `chest`, two neck bones and `head`.
  - `jaw`, with its head at the hinge.
  - `ear.L/R`, and a tail chain of three bones.
  - Front leg: `scapula`, `upper_arm`, `forearm`, `hand` (the pastern) and `toes_front`.
  - Hind leg: `thigh`, `shin`, `metatarsal` and `toes_hind`.
  - The Wolf has 49 bones, 31 of them deforming.
- Legs:
  - One IK control per paw on the ground (`ik_paw_front`, `ik_paw_hind`).
  - The front leg is a 2-bone IK (`upper_arm` to `forearm`) to a wrist target under the paw control, with the elbow pole behind the leg. `hand` copies the rotation of a helper under the paw control.
  - The hind leg is a 2-bone IK (`thigh` to `shin`) to a hock target, with the knee pole in front of the leg. `metatarsal` aims at a helper above the paw.
  - Set the pole angles so the rest pose does not move: the Wolf's error is 2 mm.
- Give every bone in a leg the same roll, local X = world X. That keeps every elbow, knee and hock a hinge on local X: lock IK Y and Z on `forearm` and `shin`.
- Skinning:
  - Bone heat often fails on a game mesh made of fur clumps that cut into the body. Instead, skin a voxel-remeshed copy of the welded sculpt with automatic weights, then transfer the weights to the game mesh (Data Transfer, nearest face interpolated).
  - Then fix by hand:
    - The jaw, lower fangs and nothing else go 100% on `jaw`. The upper lip and the cheeks stay on `head`, or the jaw drags them down as a spike when it opens.
    - Eyes and upper teeth go on `head`, claws on the toe bone of their paw.
    - Smooth the weights under the throat, on the shoulders and on the thighs, where neighbouring vertices switch bones within a centimetre.
    - Then limit to 4 influences, clean and normalize.
  - Test head up, head down, jaw open, crouch and a paw lifted. Measure the longest edge stretch per clip; the Wolf stays under 4 cm in the battle clips.

### 7. Animation

- Block key poses first, then breakdowns: snappy pose-to-pose with clear anticipation, a fast action and a follow-through that settles.
- Attack, Cast and Hit start and end exactly on Idle frame 1. Clips stay in place, with the feet planted through IK; the game moves the unit.
- Check every clip from the battle camera's side. Enemies face left, so you see them from +X and their near arm is `.L`; heroes face right, you see them from −X and their near arm is `.R`. Attack and point with the near arm.
- Attack:
  - The wind-up is slower than the strike, at most half its speed. Load the weight into the legs and twist the torso, elbow first.
  - Hold the wind-up as a moving hold; it is the block cue. Make it its own looping `AttackWindup` clip, so the game can stretch it to a random length.
  - Strike on an arc led by the hips, then the chest, then the arm.
  - Put `OnHitFrame` on the contact frame, right after the fastest frame.
  - Follow through past the target, then hold 2–3 frames for the hitstop.
- Wrists and elbows:
  - Keep wrists within about 60° and elbows between 30° and 165°.
  - A hand that copies the rotation of an unanimated IK control breaks the wrist as soon as the arm moves. Animate arms in FK, or key the IK control's rotation too.
  - Check that no hand or claw goes inside the body.
- Quadrupeds:
  - All four paws stay planted through IK in every clip except `Death`.
    - A lunge is `ctrl_cog` forward with the neck stretched.
    - A crouch is `ctrl_cog` down and back.
    - A sit or a howl is `ctrl_cog` down and back with the chest and neck raised. Keep the summed back and neck pitch under about 45°, or the body stands up like a biped.
  - To fall on the side in `Death`, roll `ctrl_cog` about its long axis (local Z, along −Y) and switch the leg IK off with constant interpolation on the influence keys, so the legs follow the body instead of stretching to the ground.
  - Key the tail clear of the ground in every pose: a low tail and a lowered `ctrl_cog` push the tip under the floor.
  - Check the lowest vertex on every frame; only paw pads and a one-frame impact may touch the ground.

### 8. What stays in the `.blend`

- Keep:
  - the sculpt and its parts,
  - the bake source,
  - the game mesh `<Name>` with `Rig`,
  - the clips,
  - the references,
  - the fur or hair flow guide.
- Name temporary backups with a `_Pre` suffix (`Attack_PreRebuild`, `Body_PreRig`) and delete them when the step is done.
- Purge orphan data (File → Clean Up) before you export.
- The `Outline` Solidify preview modifier may stay; the export leaves it out.

### 9. Unity import

- After exporting, open the project in Unity (or run it in batch mode) so the `.meta` files for the FBX, the clip data and the texture exist.
- Commit the `.meta` files together with the assets.

### Open points

- Portraits for these characters are not covered yet (the generated ones come from `render_portraits.py`).
- Quadruped clips are blocked with key poses only so far; breakdowns and timing polish like the Bies' are still to do.
