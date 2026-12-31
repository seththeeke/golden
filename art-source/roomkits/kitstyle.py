"""How a room kit treats each graybox material (docs/specs/26-house-art.md section 4.12).

`STYLE` maps a graybox material name to its treatment: the edge bevel family and the real
size in meters of its texture, which sets the model's box-projected UVs. The textures and
finishes themselves live in the Unity kit materials (HouseSkins.KitLooks), whose texture
sizes match `METERS` here.
"""

# Real-world meters of one repeat of each kit texture (art-source/housesurfaces/build.py).
METERS = {
    "WoodGrain": 1.0,
    "FabricWeave": 0.25,
    "Leather": 0.5,
    "Marble": 1.5,
    "BrushedMetal": 0.5,
    "WhiteTile": 0.6,
    "Concrete": 2.4,
    "PoolDeck": 3.0,
    "BedroomCarpet": 1.0,
    "FountainWater": 0.6,
}

# material -> (family, texture)
#   hard: crisp furniture and fixtures, small rounded edges
#   soft: upholstery, bedding, curtains and rugs, deep pillowy edges
#   flat: glass, mirrors, screens and paintings, no bevel
#   leaf: foliage and hedges, rebuilt as leafy clusters
#   bottle: bottles, rebuilt as turned bottles
#   shade: lamp shades, rebuilt as open tapered drums
STYLE = {
    "Wood": ("hard", "WoodGrain"),
    "DarkWood": ("hard", "WoodGrain"),
    "Door": ("hard", "WoodGrain"),
    "Fabric": ("soft", "FabricWeave"),
    "CurtainFabric": ("soft", "FabricWeave"),
    "ClosetFabricCharcoal": ("soft", "FabricWeave"),
    "ClosetFabricCream": ("soft", "FabricWeave"),
    "ClosetFabricNavy": ("soft", "FabricWeave"),
    "ClosetFabricOlive": ("soft", "FabricWeave"),
    "ClosetFabricRust": ("soft", "FabricWeave"),
    "Carpet": ("soft", "BedroomCarpet"),
    "GameRug": ("soft", "BedroomCarpet"),
    "HallRunner": ("soft", "BedroomCarpet"),
    "Roller": ("soft", "FabricWeave"),
    "GameFelt": ("hard", "FabricWeave"),
    "Leather": ("soft", "Leather"),
    "Steel": ("hard", "BrushedMetal"),
    "Bronze": ("hard", "BrushedMetal"),
    "CabinetMetal": ("hard", "BrushedMetal"),
    "Stone": ("hard", "Marble"),
    "StoneLight": ("hard", "PoolDeck"),
    "Tile": ("hard", "WhiteTile"),
    "PoolTile": ("hard", "WhiteTile"),
    "Concrete": ("hard", "Concrete"),
    "Glass": ("flat", None),
    "CarGlass": ("flat", None),
    "Mirror": ("flat", None),
    "GameScreen": ("flat", None),
    "Canvas": ("flat", None),
    "PoolWater": ("flat", None),
    "FountainWater": ("flat", "FountainWater"),
    "HedgeBody": ("soft", None),
    "Foliage": ("leaf", "Leather"),
    "Hedge": ("leaf", "Leather"),
    "LampShade": ("shade", "FabricWeave"),
}


def style(material):
    if material.startswith("Bottle"):
        return ("bottle", None)
    return STYLE.get(material, ("hard", None))


def meters(texture):
    return METERS.get(texture, 1.0)


# The number of paintings art.py writes; a Canvas part draws one of them.
PAINTINGS = 12
