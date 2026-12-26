# Happy Herd: plan for the journey and the years after

The design is in three pages (private links, kept by the owner):
- One life, one journey: the map of a life by age
- How the getaway truck works: a playable sketch
- Years with the herd: the Sanctuary home, Today's sow and the healthy-play rules

This file turns them into steps. Each step ends with something you can try in the Unity editor.
Nothing is committed, built or published without your go-ahead.

## Changed: helping opens the road
Her age no longer moves her along. Each place's gate opens once about half of its pigs are free, over all her
lives (Farm with the Shed 4 of 8, Town 4 of 7, Forest 3 of 5), and she chooses when to leave.
1. **Built, to be tried:** the gates, visitors one after another, the truck and the signposts, the signs on the road map.
2. Farmers grow more alert with each freed pig, and a new Life Ended page: what she leaves behind.
3. The Town's escape by night and the Forest's at dawn. The Town itself is in `TOWN_PLAN.md`.
4. The Sanctuary as a home that fills with friends.

What follows is the first plan; where it speaks of moving on by age, the above holds.

## The design in one paragraph
A life lasts up to 20 years (30 seconds a year, about 10 minutes). Her age moves her along a road:
Shed (0-4), Farm (4-8), a 30-second Getaway chase at 8, Town (8-14) and Forest (14-20). Living to 20
reaches the Sanctuary. **Changed since: every life now starts on the Farm (0-8), and the Shed is where the
first farmer to catch her takes her, once a life (see CLAUDE.md, `Captivity.cs`).** In this plan every sow is born in the Shed. The rules stay the same everywhere (walk, eat,
hide, Oink); each place changes the map and adds one twist. Freed pigs, perks and friends carry over.

## How each step is done
1. I read the matching code, then write the change.
2. Unity recompiles; I check the console for errors.
3. EditMode tests run (98 now). Every step adds tests for its rules.
4. I play it in the editor and send screenshots.
5. You try it in the editor (Play, arrow keys, Space).
6. When you say so: commit. At the end of a milestone, when you say so: web build and publish, then
   you test on your phone.

Size: S is one short session, M is one to two, L is several.

---

## Milestone 0: save what we have (S)
The new characters, cape, crate, badge, ear tag and butcher are finished but not committed.
- 0.1 Commit them on `unity-port`, leaving out Unity's own setting changes and `_Recovery`.
- 0.2 Optional: web build and publish, so the live game has the new art.

## Milestone 1: places in the rules, no visible change (M)
The groundwork. After it the game plays exactly as now, but knows which place she is in.

- 1.1 **Place data.** A new `PlaceConfig` (ScriptableObject) for each place: name, start age, end age,
  and switches: butchers on or off, farmers on or off, hay on or off, mud spots, food spots or random
  food, darkness on or off. `GameConfig` gets a list of four places. All four start as copies of
  today's Farm, so nothing changes yet.
  - Files: new `Scripts/Places.cs`, `Scripts/GameConfig.cs`, a new asset in `Data/`.
- 1.2 **The sim knows the place.** `HerdSim.Place` and an event `PlaceChanged`, raised when her age
  crosses a start age. Hunters, hay and food read their switches from the current place.
  - Files: `HerdSim.cs`, `Hunters.cs`, `Terrain.cs`.
- 1.3 **Saving.** `Progress` gets `furthestPlace`, `bestAge`, and the last life's place, age and what
  ended it. Old saves must still load (new fields start empty).
  - Files: `Quests.cs` (where `Progress` lives), `ProgressStore.cs`.
- 1.4 **Quests by place.** New ages in the `QuestBook` so each pig appears in her place:
  Shed: Maya 0.6, Hazel 1.4, Rosie 2.3, Clara 3.2. Farm: Bella 4.7, Nina 5.5, Dolly 6.3, Lola 7.2.
  Getaway: Ruby 8. Town: Tina 9.2, Sara 10, Pearl 10.8, Eva 11.6, Amy 12.3, Kate 13.
  Forest: Grace 14.7, Asha 15.5, Jane 16.3, Zoe 17.7, Lucy 18.8.
  The per-life choice of 7-8 quests becomes "up to 2 from each place", so every place has visitors.
  `minLives` stays (Eva after 1 life, Kate after 2).
  - Files: `QuestBook.cs`, `Quests.cs`.
- Tests: place by age, `PlaceChanged` fires once at each border, old save JSON loads, every quest's age
  falls inside a place, each life gets visitors in each place it reaches.
- You check: the game plays as before.

## Milestone 2: Life Ended shows how far she got (S)
Step 1 of the build order. Useful at once, even before the new places exist.

- 2.1 **Journey strip** on the Life Ended screen: Shed, Farm, Town, Forest, Sanctuary as a road, with
  a marker where she stopped and the best life so far as a faint marker.
- 2.2 **The line under it**, for example "She reached the Town. 3 years from the Forest." and "Tina and
  Sara are still waiting in the Town."
- 2.3 **Place banner** in the game when she enters a place: "The Farm, ages 4 to 8".
- Files: `Screens.cs`, `Hud.cs`, `UiKit.cs`.
- Tests: the line for each place and age, including age 20.
- You check: end a life at different ages and read the screen.

## Milestone 3: walls and paths (M)
The Shed and the Town need walls. This is the hardest technical part, so it comes before the art.

- 3.1 **Map grid.** Each place can have a 20 by 20 grid (24 pixels a square) typed as text rows in the
  Inspector: `.` floor, `#` wall, `C` crate (wall), `D` door, `F` food trough, `H` hiding spot.
  An empty grid means an open field (the Farm).
- 3.2 **She stops at walls** and slides along them, instead of passing through.
- 3.3 **Hunters walk around walls.** A distance map from her square is recomputed a few times a
  second; hunters step downhill on it. Cheap enough for phones.
- 3.4 **Spawning respects walls.** Food, visitors, orbs and hay only appear on open squares.
- Files: new `Scripts/MapGrid.cs`, `HerdSim.cs` (`Move`), `Hunters.cs` (`Chase`), `Quests.cs`
  (`RandomVisitorPoint`, orbs), `Terrain.cs`.
- Tests: no walking through walls, a hunter reaches her around a wall, nothing spawns in a wall.

## Milestone 4: the Shed, ages 0-4 (L)
The first new place. After it, every life starts indoors.

Done: layout (door at the top, not the bottom, so the message banner never covers it), darkness as a
dark layer with holes (no 2D lights needed so far), patrol and torch sight, Shed switches, troughs,
visitors at the door, break-out, crate on open floor. Still to do: seasons as window light, a phone test
of the darkness's speed, Gemini pictures.

- 4.1 **Layout.** Pens and rows of crates as walls, a locked door, two food troughs. Painted in code
  first (floor slats, crates), Gemini picture later.
- 4.2 **Darkness and the torch.** The Shed is dim, with soft light around her. The farmer carries a
  torch cone. First try Unity's 2D lights (the project uses the Universal 2D renderer); if they are
  slow in the web build, fall back to a dark overlay with holes. Decide after a phone test.
- 4.3 **The farmer patrols.** New hunter state `Patrolling`: he walks a fixed round. He sees her only
  inside his torch cone, in range, with no wall between; then he chases. If she stays out of sight
  for a few seconds he goes back to his round. When he catches her, the farrowing crate works as now.
- 4.4 **Shed switches.** No butchers, no hay, no mud, food only at the troughs, seasons shown as light
  from the windows only.
- 4.5 **Visitors come through the door**: Maya, Hazel, Rosie and Clara.
- 4.6 **Break-out at age 4.** The door glows and the banner says "Oink at the door!". An Oink Blast near
  the door bursts the crates and the door; a short burst of effects, then the Farm. If she does not
  reach it in a few seconds, the door gives way anyway (no one is stuck).
- 4.6b **The farrowing crate** is a big picture and can cover a pen wall; place it on open floor in a walled place.
- 4.7 **Tuning** in the editor, then a web build and a phone test (with your go-ahead).
- Files: `Places.cs`, `Hunters.cs` (patrol, sight), new `Scripts/ShedViews.cs` and art in
  `PlaceholderArt.cs` or a new `ShedArt.cs`, `HappyHerdGame.cs` (lights or overlay), `Crate.cs` (no change
  expected, to check).
- Tests: seen in the cone, not seen behind a wall or outside the cone, loses her after hiding,
  break-out moves her to the Farm at age 4, no butcher spawns in the Shed.
- Pictures to ask Gemini for: a top-down shed floor (480 by 480 field), crate rows from above, an open
  door, the farmer seen from above holding a torch (or reuse the current farmer).

## Milestone 5: moving between places (S)
Done (not yet committed): `Places.Arrive`, the arrival veil in `HappyHerdGame.cs`, `ArrivalTests.cs`.
- 5.1 A short fade between places with the banner, at 4 (after the break-out), 8 and 14.
- 5.2 On arrival: hunters cleared, food reset for the new place, needs and age kept, friends follow.
- Files: `HappyHerdGame.cs`, `Effects.cs`.
- Tests: needs are kept, hunters are cleared.

## Milestone 6: the Getaway chase at age 8 (M)
Done (not yet committed): `Getaway.cs`, `GetawayView.cs`, `GetawayArt.cs`, `GetawayTests.cs`. The pickups and the film car are painted in code.
A 30-second scene in side view, not a full level.
- 6.1 **Rules** in a small separate class: the pickup drives; the farmer's pickup closes in; straw bales
  sit on the back. An Oink Blast pushes a bale off the back and the farmer falls behind. If he catches
  up she loses some life and a bale, and the chase goes on. After 30 seconds he is lost and she
  arrives in the Town.
- 6.2 **View**: reuse the drawn pickup from the sketch (painted in code), the sow pictures, the farmer.
- 6.3 **The filmmaker** films the chase: push 3 bales off while she films to free Ruby.
- Files: new `Scripts/Getaway.cs`, `Scripts/GetawayView.cs`, `HappyHerdGame.cs`.
- Tests: bales slow him, catching up costs life but does not end the chase, it always ends at 30 s.
- Pictures: the pickup from the side, the farmer's pickup.

## Milestone 7: the Town, ages 8-14 (L)
Done (not yet committed): `TownMap` in the GameConfig, posters in `Hunters.cs`, hedges in `Terrain.cs`, painting in `PlaceArt.cs`, `TownTests.cs`. There is no farmer in the Town: CLAUDE.md rules out farmers from age 5, which wins over 7.3.
- 7.1 Map grid with streets, shop fronts and hedges. Hedges are hiding spots that never run out (like hay).
- 7.2 **Posters**: when a butcher sees her, hunters move faster for a while ("Seen! Posters are up").
- 7.3 Two butchers and the farmer; six visitors (Tina, Sara, Pearl, Eva, Amy, Kate). Kate's quest
  (walk up slowly, no Oink) is the Town's ending moment.
- Pictures: a top-down town map, hedges, shop fronts.

## Milestone 8: the Forest and the Sanctuary ending, ages 14-20 (L)
Done (not yet committed): `ForestMap` in the GameConfig, `Forest.cs` (bushes, river, nights, the tree-stand hunters, jays and deer), `ForestArt.cs`, `ForestViews.cs`, `SanctuaryArt.cs`, `Screens.ShowSanctuary`, `ForestTests.cs`. The Forest and the Sanctuary are painted in code.
- 8.1 Little food: mushrooms and berries at fixed bushes that regrow slowly. Hunger is the danger.
- 8.2 Rebuilt after a design review: no farmers or butchers in the woods. At dawn and dusk hunters sit
  in tree stands over corn and shoot if she stays in their view; trees and ferns hide her, jays scold and
  deer bolt near a taken stand, and the long dark nights are safe. (First built as a lantern butcher at night.)
- 8.3 The river: slow to wade, a log to cross; hunters are slower in the water.
- 8.4 At 20 the Sanctuary ending replaces today's Nirvana screen: the freed pigs by name, alive and safe.
  No halo or heaven: the Sanctuary is a real place on the ground.
- Pictures: a top-down forest map, bushes, the river and log, the Sanctuary.

After Milestone 8 the journey is complete. Update `CLAUDE.md` ("Intended differences") as each place lands.

---

## Phase 2: years with the herd
Planned in less detail; each becomes its own milestone when we get there.

- **S1 The Sanctuary as a home (L).** A calm screen to visit between lives: freed pigs by name, a garden
  that grows in real time (it waits if you are away, never dies), treats and mud baths. "One year ago
  today you freed Maya" from the saved date of each pig. Needs a freed date in `FreedPig`.
- **S2 Today's sow (M).** The date sets the random seed (`HerdSim` already accepts one), so every player
  gets the same life that day, with no server. One counted try a day; a short result to copy and share.
  Copying in the web build needs a small browser plugin (`.jslib`).
- **S3 Sow traits and harder levels (M).** Each sow is born with one trait (fast, clever, loud, brave).
  Ten optional harder levels after the first Sanctuary.
- **S4 Real seasons and weekly twists (S).** The game's season follows the real month; a twist of the
  week (fog, twins, long nights) set from the date.
- **S5 Chapter 2, the hens (L).** The first yearly chapter: new animal, new place on the road, a new
  part of the Sanctuary. New pictures.

## Rules that hold for every step
- No streaks that can be lost, no loot boxes, no ads, no chat with strangers.
- Deaths stay free of blood, halos, wings or a peaceful place. Sanctuary pigs never die.
- Gentle sound never plays the scream clips.
- Tuning numbers stay editable in the Inspector.
- The Phaser game in `src/` stays unchanged.

## Risks to watch
- 2D lights in the web build on phones (Milestone 4): test early, keep the overlay fallback.
- Hunters and walls (Milestone 3): if the distance map is too slow, update it less often.
- Quests that need open space (orbs, survive) inside walled maps: place orbs on open squares only.
- Old saves: every new saved field must have a safe empty default, covered by a test.
- Download size: each new place picture adds to the web build; keep pictures around 1 MB or less.
