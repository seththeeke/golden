# Golden Retriever

Status: Character, 2026-12-31.

Every model of the golden retriever lives here, so the character can grow without touching any other model: the standing model now, and its rig, poses, expressions and animations later. Unity assets live in `game/Assets/Art/Characters/GoldenRetriever/`. `docs/specs/26-house-art.md` section 4.10 is its standard.

## 1. Layout

```
art-source/goldenretriever/
  README.md
  build.py                  the standing model: GoldenRetriever.blend and GoldenRetriever.fbx
```

## 2. Rules

1. The dog faces local +z with its origin on the floor under its body, 0.95 m from nose to tail base and 0.65 m to the top of its head, the graybox `Decor/Dog`'s frame.
2. Parts are separate objects, named for what later rigs and expressions drive: `Body`, `Fur`, `Ears`, `Tail`, `Jaw` (the tongue fused in as its second material), `Eyes`, `Nose`, `Mouth`, `Collar`. `Tail` and `Jaw` carry their pivots as origins, so `DogIdle` turns them in place; a part never nests inside another, because a nested child exports off its parent's frame.
3. The coat uses `Golden/CartoonFur`, the hair piles' shader, so the dog and its shedding read as the same fur.
4. Build: `blender -b --factory-startup --python art-source/goldenretriever/build.py`.
