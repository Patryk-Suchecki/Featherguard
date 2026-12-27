# <Name>

Copy this file to `<Name>.md`, fill in every section and keep the asset checklist up to date. Technical rules are in [`ART_PIPELINE.md`](../../ART_PIPELINE.md).

## Role

- **Side:** hero or enemy.
- **Land:** where it appears.
- **Archetype or role:** for example Slasher, Elite, tank, healer (see [`GDD.md`](../../GDD.md)).
- **Encounters:** who it usually fights alongside.

## Concept and tone

What it is in Slavic folklore and how our version reads, in two or three sentences.

## Look

- **Silhouette and body:** humanoid or beast, posture, proportions.
- **Size:** target height (see the table in the art pipeline).
- **Key features:** what makes it recognisable as a black silhouette at phone size.
- **Colours:** two or three main colours and where they go.
- **Concept sheet:** `Art/Concepts/<Name>.png`.

## Abilities

| Ability | Kind | What it does | Clip | VFX | Sound |
|---|---|---|---|---|---|
| | Attack | | `Attack` | | |
| | Special | | `Cast` | | |

## Animations

| Clip | What happens | `OnHitFrame` |
|---|---|---|
| `Idle` | | – |
| `Attack` | | frame |
| `Cast` | | frame |
| `Hit` | | – |
| `Death` | | – |
| `Victory` | | – |
| `Rage` (heroes only) | | frame |
| `Sit` (heroes only) | | – |

## Sounds

Hit, death and any idle or voice sounds besides the ability sounds above.

## Asset checklist

- [ ] Character sheet approved
- [ ] Concept sheet
- [ ] Model
- [ ] Texture
- [ ] Rig
- [ ] `Idle`
- [ ] `Attack`
- [ ] `Cast`
- [ ] `Hit`
- [ ] `Death`
- [ ] `Victory`
- [ ] `Rage` (heroes only)
- [ ] `Sit` (heroes only)
- [ ] Exported to `Assets/Art/Characters`
- [ ] Portrait
- [ ] VFX
- [ ] Sounds
- [ ] In the game (`UnitDefinition` and an encounter)

## Open questions
