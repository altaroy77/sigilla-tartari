# Art direction - illustrated Aegean

A coherent original painted 3D language, rather than realistic photographs on simplified objects. Greek history and imagery establish architecture, material and motif; they are not a template for copying another game's finished art. The camera, route clarity and human scale stay unchanged.

## Visual roles

- Pale warm mineral pigment, terracotta, wood and desaturated olive leaves in daytime locations. The sea uses deep blue-green, shallow turquoise and foam tied to the actual shoreline. The underworld palette is cooler; menace and combat cues use a restricted violet/red accent.
- Broad, readable architectural silhouettes, sculpted stone shapes, restrained geometric relief, softly stepped light and small brush marks. Avoid photographic details on stylized primitives and uniform procedural spots on terrain. Ground changes follow the actual terrain and ecology; scattered geometry establishes the plants.
- The sanctuary island is a settlement around a real-scale temple. Keep its central footpath and landing fixed, and connect terraces to the ruined forge, market and priest's dwelling. Occupied variants appear only from saved resident state. The first expedition currently rescues the priest; dedicated merchant and smith recruitment belongs to later progression.
- Ocean surface moves as a world-space swell; the boat samples the same wave, and shallow foam follows the sampled coastline. Trees flex from their anchored roots, with secondary leaf motion. Rain is not part of this first daytime slice unless it has an actual scene purpose.
- Mythic symbol work should remain original: the temple relief depicts a fractured seal and olive/palmette ornament. Ancient Attic vase-painting at the Metropolitan Museum of Art demonstrates the relation of geometric ornament to the vessel silhouette (e.g. https://www.metmuseum.org/art/collection/search/250551). Do not reproduce protected game artwork.

## Acceptance

Compare full scenes at the ordinary player-camera size, not only isolated models. Inspect the temple exterior and nave, boat transition, both first roads, the sacred grove and cave, and the large boss. Preserve visible attack warning contrast, player recognition and readable HUD. Check physical placement, walking, collision, animated travel, frame rate and both permanent and temporary progression. A working executable with placeholder art is not the final demo.

## Geographic world

The main expedition is a single connected landmass, not a series of fenced or isolated islands. The national relief covers mainland Greece, the Peloponnese and the Aegean archipelago, while the first playable region adapts the real Messenian Gulf and inland hills. The national terrain is built from a physically connected terrain mesh atlas. Only the first Messenian expedition has authored encounters, quest progression, and detailed location content; the remaining regions are territorial foundations for later content. Preserve the geography as further regions are authored. Source data, bounds and checksums are recorded under Assets/Sigilla/Art/Geography/provenance.json. The distinct temple island is fictional and remains the home base; the small sanctuary boat and the separate working harbor cargo boat have independent geometry and layouts.

## Painted surfaces

The original four-material painted atlas uses generated brushwork for plaster, limestone, cedar and terracotta, not photographs or copied game art. The source is ArtSource/Environment/PaintedMaterialAtlas.png; prepare_painted_atlas.py creates tileable pigment maps, and PaintedMaterialPass assigns them to the intended architectural materials while retaining their separate palette.

## Current realistic environment experiment

The visual target changed after approving the real Agios Georgios hub shape. The current environment trial uses physically based triplanar terrain materials and photo-based CC0 albedo, normal and roughness maps from Poly Haven, actual shoreline depth, a physically lit ocean look, neutral sunlight, and more realistic treatments of existing masonry, stone, terracotta and wood. The temple is positioned on a western hillside terrace; the graded descent passes four separated resident sites before the restored boat landing. Ruin roof conditions and function-specific architecture now differ (priest's cottage, merchant frontage, chimney/forge, low abandoned storehouse). The original illustrated materials remain in the project for comparison and rollback.

This is a realistic material and location experiment, not yet photorealistic art or an AAA-quality finished game. The existing stylized character geometry, enemy appearance, and animation have not been redesigned in this phase. Final art quality and target-device performance must be judged from the ordinary game camera and a standalone build, not only the national or island overview.
## Haven natural-detail pass

Agios Georgios is rocky and sparsely vegetated, not lush woodland. For its silhouette and cliff character, compare [C messier's 2016 photograph on Wikimedia Commons](https://commons.wikimedia.org/wiki/File:%CE%86%CE%B3%CE%B9%CE%BF%CF%82_%CE%93%CE%B5%CF%8E%CF%81%CE%B3%CE%B9%CE%BF%CF%82_%CE%9B%CE%B1%CF%85%CF%81%CE%B5%CF%89%CF%84%CE%B9%CE%BA%CE%AE%CF%82_9326.jpg); modern infrastructure is intentionally excluded. The low drought-resistant phrygana vegetation is based on the [Greek National Biodiversity Strategy](https://dev-chm.cbd.int/doc/world/gr/gr-nbsap-01-en.pdf#page=48) and [Greek habitat guide](https://necca.gov.gr/wp-content/uploads/2024/08/Plant-Guide.pdf#page=37). The photographs are visual references only, not imported game assets.

HavenNaturalDetailPass.Apply adds terrain micro-relief outside the protected road and settlement footprint, leaving the measured coastline and pier connection intact. It corrects inherited root import transforms of existing scrub variants, places more low scrub and limestone outcrops in geographic clusters, and combines static instances into spatial material batches. Larger outcrops have colliders away from the routes. HavenNaturalDetailPass.PolishSurfaces adds separately lit foliage, restrained shallow water colors and broken shoreline foam, and enough shadow range for the actual gameplay camera. The previously approved country geography and characters are not remodeled by this pass.

## Messenia natural-detail and geography transition

The municipality of Kalamata describes the olive habitat on dry lowland and the pine/fir forests of Taygetos (https://www.kalamata.gr/en/environment/); its local visitor site also describes steep forested mountain gorges (https://visit.kalamata.gr/nature-sea/mount-taygetos/). MainlandNaturalDetailPass restores the imported root transform of 462 existing scrub instances; they had been effectively centimeter-sized. Existing foliage receives physically lit shaded variants. The nine tested walking paths use the same terrain pigment and normals along their margins, with a worn dirt center rather than a separate hard material strip. A 32-metre interior transition blends the local expedition's pigment into the national terrain along their shared boundary. Terrain vertex positions, route positions, encounter triggers, and collision geometry are unchanged. The local coast uses broken wave foam. The national map remains a compressed geographic foundation with authored detail concentrated in the initial expedition; the island and character assets are unchanged.
