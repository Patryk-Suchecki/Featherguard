# Reina

The AoE Mage: her lightning reaches every enemy. The rules and numbers of her abilities are in [`GAME_DESIGN.md`](../../GAME_DESIGN.md#heroes); this sheet covers who she is, how she looks, moves and sounds. Technical rules are in [`ART_PIPELINE.md`](../../ART_PIPELINE.md), the look rules in [`STYLE_GUIDE.md`](../../STYLE_GUIDE.md).

## Role

- **Side:** hero, female. Asset id `Thundercaller`.
- **Land:** none; a village woman who lives in the Sacred Oak Stronghold.
- **Archetype or role:** AoE Mage (Mage class): damage to many enemies, and a call that makes an ally strike at once. The least health of the starting heroes.
- **Encounters:** a starting hero, with Egon and Wynn.

## Concept and tone

A sorceress from a village, tied to Perun, the Slavic god of thunder. Lightning struck her and she lived: it left a white streak in her hair, a branching scar down her arm and a burnt cape, and since then the storm answers her. Villagers carved a six-petalled thunder mark into roof beams to keep lightning away; she carries that mark on her staff and calls the lightning instead. She is calm and stubborn: the storm is loud, so she does not have to be.

## Look

- **Silhouette and body:** an adult woman of about 30, upright and strong, with natural proportions. The outline is uneven: a cape on one side, a bare forearm and a braid on the other.
- **Size:** 1.45 m to the top of the head; the staff is 1.4 m.
- **Key features:** the three shapes that carry the silhouette are the **long coat split into wide panels**, the **ragged burnt cape on her left shoulder only** and the **forked staff with a round thunder mark**. Also a thick braid over her right shoulder with a white streak from the temple, a rolled-up right sleeve over the lightning scar, a string of red beads, a round bronze clasp, a knotted belt with a pouch and tall boots.
- **Colours** (base tones of the painted texture; the exported one has its dark tones lifted for the toon light):

| Part | Colour |
|---|---|
| Coat | slate `#46474C`, the largest area |
| Cape | charcoal brown `#59534B`, burnt edge `#231A16` |
| Hair | copper `#8F4423`, light `#BF6D3C`; streak `#C9C4BC` |
| Embroidery, beads | dark red `#86262A`, `#A42A30`, the accent |
| Belt, boots | `#533A2B`, `#49362B` |
| Clasp | bronze `#A07C42` |
| Staff | charred oak `#3E3530`, disc `#4E5156` |
| Thunder mark, lightning | cold blue-white, the only glowing colour |
| Skin | `#D39D82`, blue-grey eyes |

- **Weapon:** a charred oak branch, split at the top by lightning; the fork holds a round iron disc with the thunder mark. It is a separate mesh on the `weapon.R` bone.
- **Concept sheet:** `Art/Concepts/Reina.png` (not in the repo yet).

## Abilities

| Ability | Kind | What it does | Clip | VFX | Sound |
|---|---|---|---|---|---|
| Chain Lightning | Attack | A bolt that jumps to every other enemy; perfect: a chance to Stun. | `Attack` | Sparks gather on the thunder mark, then a jagged bolt with a dark outline jumps from enemy to enemy. Each one crackles, with shards and a ring on the ground. | `Magic` for every jump, `Hit`. |
| Call of Thunder | Support | An ally, or herself, attacks a random enemy at once. | `Cast` | A thunderbolt falls on the staff and jumps on to the ally, who stands crackling on a glowing six-petal thunder sign. | `Magic`, `Buff`. |
| Perun's Storm | Rage | Damage to all enemies. | `Rage` | Painted storm clouds roll over the sky and the field darkens while she rises over the thunder sign and draws three bolts onto the staff. She slams it down: one broad thunderbolt per enemy and a few around them, and the clouds light up where they strike. | `Magic` for every bolt, `Smash`. |

The sounds are the shared ones of the prototype; she has none of her own yet.

## Animations

Calm body, sudden accents, 30 fps, in place. In battle the staff stays on her right, clear of her face as the camera sees it.

| Clip | What happens | `OnHitFrame` |
|---|---|---|
| `Idle` (73 frames, loops) | The staff stands on the ground beside her; she breathes, the coat, cape and braid sway. | – |
| `Attack` (44) | She steps in, swings the staff back behind her shoulder and throws it forward; the bolt leaves the mark. | 18 |
| `Cast` (53) | She lifts the staff to the sky with her other hand raised, then strikes the ground with its foot. | 28 |
| `Rage` (79) | The storm lifts her off the ground, staff held high; she comes down and slams it into the ground, the cape flying. | 51 |
| `Hit` (26) | Thrown back, she folds over the staff and straightens up. | – |
| `Death` (62) | Her strength leaves her: she sinks to her knees on the staff, then falls forward, the staff beside her. | – |
| `Victory` (65, loops) | She raises the staff to the sky and looks up at it. | – |
| `Sit` (121, loops) | On the stump by the campfire, the staff leaning at her side. | – |

## Sounds

To be made; until then she uses the shared sounds.

- **Lightning:** a rising crackle, a snap for every jump, one clear thunderclap for Call of Thunder, and a distant roll, a pause and a crash for Perun's Storm.
- **Hit:** a sharp breath and a small static crackle.
- **Death:** a fading hum, the staff falling, a last distant roll of thunder.
- **Victory:** a quiet laugh and a light, friendly crackle.

## Asset checklist

- [x] Character sheet approved
- [ ] Concept sheet
- [x] Model
- [x] Staff model
- [x] Texture
- [x] Rig
- [x] `Idle`
- [x] `Attack`
- [x] `Cast`
- [x] `Hit`
- [x] `Death`
- [x] `Victory`
- [x] `Rage`
- [x] `Sit`
- [x] Exported to `Assets/Art/Characters`
- [x] Portrait
- [x] VFX
- [ ] Sounds
- [x] In the game (`UnitDefinition` and an encounter)

## Open questions

- Did Perun choose her, or is she looking for him?
- Lightning has no colour in the style guide's effect table.
- When does block get its own clip?
