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
- When a farmer takes a baby, the sow is locked in a farrowing crate (an outer cage around her stall and a piglet pen). The world runs at `crateTimeScale` and the Oink Blast is locked for `farrowSeconds` (15s, 4 of the 24 weeks) while the piglet nurses. After that an Oink Blast breaks the crate. The baby's 90s countdown carries on (Nursing, Weaner, Finisher) and is still lost at the end. Further farmers give up while she is crated. There is no rescue.
- Each freed pig gives its herd a small perk from the next life on (`perk` and `perkAmount` on each quest in the QuestBook); the journal shows them.
- Two mud wallows sit at fixed spots (`mudSpots`): standing in one raises happiness but slows her. A hay pile appears for `haySeconds` (5s) at a random spot when a butcher arrives; hiding in it makes farmers and butchers lose her: they slowly back away (`hideLeaveSpeed`), and the chase carries on when the hay is gone.
- Seasons turn every `seasonDays` days (spring, summer, autumn, winter) and change food (`foodPlenty`), hunger drain, hunter speed and how often hunters come. The numbers are per season in the GameConfig. Spring is the normal game.
- Each freed pig also walks onto the field that life, in her own coat with a scarf, bow, ring, heart and name label (never the sow's pink). Walking up to her makes the sow a super pig for `superSeconds` (15s): the Oink Blast reaches `superRange` times further and recharges in `superCooldown`. It is still locked while she nurses in the crate.
- A life is a road out, by age (`places` in the GameConfig): the Shed (0-4), the Farm (4-8), the Town (8-14) and the Forest (14-20), and the Sanctuary at 20. Each place can turn farmers, butchers, hay and mud on or off (all on for now). The 20 pigs' ages were moved so each waits in one place, and a life meets up to `questsPerPlace` (2) visitors from each. Each place can have a map (`map`, 20 rows of 20 squares of 24 px: `.` floor, `#` wall, `C` crate, `D` door, `F` trough, `H` hiding spot): she and the hunters stop at walls and slide along them, hunters find their way round, and nothing appears inside a wall. Only the Shed has walls so far (a first layout of pens and crates). A banner names each place as she arrives. Life Ended shows how far she got on the road, her best life, and who is still waiting. See `unity/JOURNEY_PLAN.md`.

## Art style
Storybook cartoon (chosen over pixel art and golden dusk): chunky dark-brown outlines (`#4A2A20`), expressive faces, bright greens. Sprites are painted in code with `Painter`.

Characters are moving to drawn pictures (made with Gemini on a flat green backdrop) in `unity/Assets/HappyHerd/Resources/Characters`, originals in `unity/ArtSource`: the sow (calm, happy, scared, sleepy, oink), butcher, farmer, piglet, child and chef. The newer style is big head, tiny body, oversized tool (done for the sow, farmer and butcher; the child and chef are still the older, evenly sized ones). The butcher swaps to `butcher-raised` to swing when he is close. The sow's faces share one crop so she does not jump between moods. While she is a super pig she shows `sow-super`, `-up` and `-down` in turn (a drawn cape that flutters) in place of the painted cape and her moods. A missing picture falls back to the painted sprite. The farrowing crate is drawn too (`crate-*`): each picture holds the crate, the sow and six piglets, and they are swapped for breathing, a blink and shoving at the bars. The `wriggle` and `breath` pictures were made from `crate-nursing` by nudging the pink pixels, not by Gemini. A taken baby's badge face grows with its stage (newborn, weaner, finisher). When one is lost the face drains to grey and leaves an ear tag, and the Life Ended screen shows her empty crate. Keep deaths free of blood, and also free of halos, wings or a peaceful place: she is simply gone. The drawn butcher holds a cleaver, so his weapon no longer changes with age.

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

## Publishing
The Unity WebGL build in `web/` is the live game on GitHub Pages (it replaced the Phaser version, which stays in `src/` as the reference). Rebuild in Unity (compression Disabled), run `tools/publish-web.sh`, commit `web/` and push to `main`.
