# Happy Herd

Web game (Phaser + Vite) in `src/` and `index.html`. It is being ported to Unity 6000.6.11f1
(Universal 2D) in `unity/`, on branch `unity-port`.

## Port rules
- The web code is the spec. Read the matching code before writing C#; do not work from memory.
  - Rules and tuning: `src/scenes/GameScene.js`, `src/data/constants.js`
  - Quests and the 20 pigs: `src/data/events.js`
  - HUD, overlays, journal: `index.html`
  - Saving: `src/systems/persistence.js`
- Keep the web game unchanged.
- Port behaviour faithfully first; change design or art only when asked.
- The playfield is 480x480 with y pointing down. Unity's y points up, so flip it. Speeds are in pixels/second.
- Keep tuning numbers and quest data editable in the Inspector (ScriptableObjects).

## Intended differences from the web game
- No farmers from age 5 (the sow can't conceive): none spawn, and any still chasing leave.
- Oink Blast does nothing while paused.
- The "perform" (four directions) quests also accept touch drag.
- "New Journey" needs a second click, because it erases all progress.

## Art style
Storybook cartoon (chosen over pixel art and golden dusk): chunky dark-brown outlines (`#4A2A20`), expressive faces, bright greens. Sprites are painted in code with `Painter`.

## Sound
Real pig calls from the Soundwel Database (CC BY 4.0), in `unity/Assets/HappyHerd/Resources/Sounds/Pig`. Keep the credit line in the journal screen and `CREDITS.txt`. Sound mode (Full / Gentle / Off) is saved in PlayerPrefs `hh_sound`; Gentle must never play the scream clips (hit, taken).

## Order
1. Movement, field, food
2. Hunger, life, age, day cycle
3. Butchers, farmers, Oink Blast, taken babies
4. Quests
5. UI, journal, saving
6. Art and new gameplay
7. Web build
