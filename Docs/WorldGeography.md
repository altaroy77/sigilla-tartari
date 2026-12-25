# World geography foundation

## Scope

The home temple remains a separate fictional sanctuary island. The mainland geographic foundation covers Greece and its geographic surroundings (18.9–29.8 E, 34.15–42.15 N), with a single horizontal coordinate system, and no fabricated separation into arena islands. The authored first expedition is a compressed Messenian region stitched into the same geography. At the country scale, relative terrain height is gently exaggerated for readability and future level design; geographic distances are strongly compressed. It is not a surveyed reconstruction of ancient Greece or a claim that today's exact shoreline is ancient.

The country-scale terrain includes the mainland, Peloponnese, major Aegean and Ionian islands, Crete, the northern mountain ranges, hills, valley and plain systems. Natural Earth geographic hydrography supplies inland lakes and rivers, omitting recognised modern artificial reservoirs. The map contains 30 named regional anchor points and planned land/sea connections; the country landmass is physically represented and region roads must be verified against the actual walking surface. Maritime connections beyond the existing sanctuary departure are geographic planning data, not implemented transport or doors to completed levels.

## Sources and generation

- [Mapzen Terrain Tiles, AWS Open Data](https://registry.opendata.aws/terrain-tiles/) and [attribution](https://github.com/tilezen/joerd/blob/master/docs/attribution.md). The national 800×640 grid derives from zoom 9 tiles; detailed Messenia from zoom 10 tiles. Tile checksums and licensing are in `Assets/Sigilla/Art/Geography/provenance.json`.
- [Natural Earth physical vectors](https://www.naturalearthdata.com/downloads/10m-physical-vectors/) and [terms](https://www.naturalearthdata.com/about/terms-of-use/). Natural lake/river shape data is national-scale and generalized, and is not an authoritative historical hydrological survey.
- `ArtSource/Geography/download_greek_relief.py`, `download_country_detail.py`, `download_hydrography.py`, and `plan_country_routes.py` reproduce the geographic inputs and original terrain-derived route proposal. The paths are game design, not historical road surveying.
- The already-authored expedition terrain is retained. The Unity editor passes `CountryTerrainPass.Build()`, then `CountryHydrographyPass.Build()`, then `CountryNetworkPass.Build()` create physical country tiles, lakes/rivers, and region anchor/corridor geometry in Mainland.unity. If future changes regenerate the local MainlandBuilder base, reapply these passes afterwards. The cave region has a recessed chamber, surrounding geological mass and actual roof, shaped by CaveLandformPass.Build() followed by CaveRoofTerrainPass.Apply(). The roof renderer cuts away on approach without moving the actual terrain or scene.

## Acceptance

Inspect the country from above and a local terrain region in player-camera framing. Verify the geographic seam at all regional edges, dry land vs sea/lake traversability, nonempty water surfaces, each regional land corridor, and the original ordinary-player departure and first expedition route. The geography stage precedes visual detail, model design, decoration, enemy look, and expanding encounters into the remaining named regions.
