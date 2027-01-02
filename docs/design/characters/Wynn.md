# Wynn

The Taunter: he draws the enemies to himself and lets them hurt themselves on his thorns. The rules and numbers of his abilities are in [`GAME_DESIGN.md`](../../GAME_DESIGN.md#heroes); this sheet covers who he is, how he looks, moves and sounds. Technical rules are in [`ART_PIPELINE.md`](../../ART_PIPELINE.md), the look rules in [`STYLE_GUIDE.md`](../../STYLE_GUIDE.md).

## Role

- **Side:** hero, male. Asset id `ThornWarden`.
- **Land:** none; he came to the Sacred Oak Stronghold from distant lands.
- **Archetype or role:** Taunter (Defender class): the most health of the starting heroes, Taunted on the enemy he hits, Thorns on his allies.
- **Encounters:** a starting hero, with Egon and Reina.

## Concept and tone

An elderly druid from far away, who followed the roots of the world's trees until they led him to the Sacred Oak. He is a foreigner, so he does not dress like a Slav, and what he fights with grew rather than was made. Patient, dry and impossible to move.

## Look

- **Silhouette and body:** an old man who is still broad and strong, with natural proportions and a wide, planted stance.
- **Size:** 1.45 m to the top of the head, 1.35 m in the battle stance.
- **Key features:** the **white hair and full beard**, the **living thorn vines** wound across his chest and round his left arm, and the **round bark shield and club, both with thorns**. Also a sleeveless hide tunic with a wide belt, a torn rust-red hip cloth, a few autumn leaves on his left shoulder and boots wrapped in strips of cloth.
- **Colours:** hide brown and grey-brown cloth, rust red as the accent, moss green vines, bone thorns, and the white hair as the lightest area. Weathered dark skin, pale eyes.
- **Weapon:** the club on the `weapon.R` bone and the shield on the `shield.L` bone are separate meshes that share one texture.
- **Concept sheet:** `Art/Concepts/Wynn.png` (not in the repo yet).

## Abilities

| Ability | Kind | What it does | Clip | VFX | Sound |
|---|---|---|---|---|---|
| Thorn Lash | Attack | Melee hit that puts Taunted on the enemy; perfect: Weaken. | `Attack` | A green trail follows the club; a cut and splinters on the hit, then thorny vines wind round the enemy. | `Whoosh`, `Smash`. |
| Thorn Guard | Support | Thorns on an ally; perfect: Shield. | `Cast` | Two vines run along the ground to the ally and coil round the ally among rising leaves. | `Magic`, `Shield`. |
| Bramble Wall | Rage | Strong Thorns on the party. | `Rage` | Sparks from two blows on his shield, then the club hits the ground: a wide ring, vines to every ally, a low coil and a hedge of brambles in front of each. | `Block` twice, `Smash`, `Shield`. |

The sounds are the shared ones of the prototype; he has none of his own yet.

## Animations

Slow to start, heavy to land, 30 fps, in place.

| Clip | What happens | `OnHitFrame` |
|---|---|---|
| `Idle` (81 frames, loops) | Slow breathing behind the shield, the club ready. | – |
| `Attack` (41) | A wind-up behind the shield, then a heavy swing from above. | 21 |
| `Cast` (47) | He gathers himself low and raises the club and the shield. | 26 |
| `Rage` (72) | He beats the club on his shield twice (`OnCutFrame` 11 and 22), then slams it into the ground. | 45 |
| `Hit` (23) | He barely gives way behind the shield. | – |
| `Death` (53) | His knees give and he falls on his back, the club beside him. | – |
| `Victory` (73, loops) | He straightens up and raises the club. | – |
| `Sit` (121, loops) | On the stump by the campfire, the club across his knees, looking slowly from side to side. | – |

## Sounds

To be made; until then he uses the shared sounds.

- **Thorns:** creaking wood and quick growing twigs; a deep root rumble for Bramble Wall.
- **Hit:** a dull wooden knock and an unimpressed grunt.
- **Death:** a long creak of a falling tree.
- **Victory:** a low, warm chuckle.

## Asset checklist

- [x] Character sheet approved
- [ ] Concept sheet
- [x] Model
- [x] Club and shield models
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

- Which distant lands is he from, and why did he come to the Sacred Oak?
- Thorns have no colour in the style guide's effect table; the build uses moss green with bone thorns.
