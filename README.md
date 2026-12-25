# Sigilla Tartari

[Русский](README.ru.md)

An offline, single-player 3D action roguelike set in a mythological ancient Greece. Broken seals of Tartarus unleash monsters; a mortal restored to the living world by Hades journeys from an island sanctuary to restore the seals.

## Development status

**Early development prototype, not the finished demo.** Unity 6.3.31f1 LTS, Universal Render Pipeline, Windows target.

The first expedition begins at the island sanctuary, crosses by boat to a fixed harbor, and continues on foot across one continuous Messenian landscape through ruined city streets or rocky coastline, a cave challenge or sacred grove, and the Cyclops temple. The national relief of Greece is represented physically in the scene, with natural geographic features and planned region connections. The first authored expedition is a compressed Messenian section of the Peloponnese; the remaining country has not yet been populated with playable encounters and quests. The player can choose temporary blessings, combine combat effects, rescue a priest, and unlock a single starting relic for subsequent runs. Animated characters, original music, ambient sounds, local saves, and a Russian interface are implemented. Art direction and combat balance remain in development.

## Open the project

Clone the repository and open its root in Unity Hub with Editor version 6000.3.31f1. Install the project packages when prompted. Open `Assets/Sigilla/Scenes/Haven.unity` and enter Play mode.

- WASD / arrow keys: move
- Left mouse button: attack toward the cursor
- Right mouse button / Q: special attack (sword sweep or Poseidon wave)
- Space: dash
- E: interact with the boat, route gates, priest, merchant, and boss gate
- Escape: pause

The game uses local profile data and does not require game cloud services.

## Historical and visual references

- [Temple of Aphaia, Hellenic Heritage](https://www.hh.gr/en/destinations/aphaia-temple/) — Doric architecture.
- [Temple of Poseidon, Visit Greece](https://www.visitgreece.gr/en/experiences/culture/archaeological-sites-monuments/temple-of-poseidon) — placement on elevated rocky terrain.
- [Delos, Hellenic Heritage](https://www.hh.gr/en/destinations/delos/) — coastal settlement and architecture.

These references inform original, stylized assets. The fictional sanctuary is built on a scaled, adapted actual Agios Georgios landform with authored access terraces. The mainland uses real national and regional elevation grids from the Mapzen Terrarium collection, with authored terrain adaptation for gameplay. Source and attribution are recorded in `Assets/Sigilla/Art/Geography/provenance.json`.

## Asset provenance

Original environment and character adaptations, painted material artwork, geometric mosaic and music were created for this project. The game uses CC0 Poly Haven textures, CC0 Quaternius character and animation assets, CC0 individual sound samples and OFL typefaces. Exact sources and licenses are included with the assets under Art/Models/Characters, Art/Textures/CC0, Resources/Audio, and Resources/Fonts inside Assets/Sigilla. The music is an original composition rendered from the credited individual samples.

