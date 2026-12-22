# Pictures still painted in code (milestones 5-8)

Everything below works now with art painted in code. Done ones load from `Resources/Places` (Getaway pieces as
`getaway-*`) and `Resources/Food` (apple, carrot, golden, berries, mushroom, corn), the painted version staying as the fallback. The chef and the child were redrawn in the big-head style. A drawn picture would replace it. Use the same style as the
earlier batches: storybook cartoon, chunky dark-brown outlines (#4A2A20), bright greens, on a flat green
backdrop unless it says "fills the whole picture". Top-down pieces are seen from straight above.

## The Getaway (side view)
1. Done: **getaway-pickup**: the rescuer's teal pickup truck from the side, facing right, with an open wooden bed
   (empty) and a small heart on the door.
2. Done: **getaway-farmer-pickup**: the farmer's rusty red open-top pickup from the side, facing right, the farmer
   (big head, tiny body, cap) at the wheel, looking cross.
3. Done: **getaway-film-car**: a small yellow hatchback from the side with a woman leaning out of the window
   holding a big film camera.
4. Done: **getaway-bale**: one straw bale with twine, slightly tilted.

## The Town (top-down, 24 px squares)
5. Done (repeated 3 x 3, every other copy mirrored): **town-floor**: cobbled street, warm grey, fills the whole picture (square, can repeat).
6. Done (one over each house, stretched to it and tinted its colour): **town-roof**: one house roof seen from above, terracotta tiles, square (tinted in code for other colours).
7. Done (drawn from the front: only the awning, window and door are used, along the bottom of each house): **town-shopfront**: the front edge of a shop seen from above: a striped red and white awning over a window.
8. Done: **town-hedge**: one round, clipped green hedge seen from above (she hides under it).
9. Done: **town-poster**: a "Have you seen this pig?" poster with a pink pig face, slightly crumpled.

## The Forest (top-down)
10. Done (`forest-floor-alt` is a spare second try): **forest-floor**: mossy forest floor with fallen leaves, fills the whole picture (square, can repeat).
11. Done: **forest-tree**: one round tree top seen from above, deep green, with a soft shadow.
12. Done (two copies, the join under the log): **forest-river**: a stretch of river seen from above, blue with ripples and muddy banks, fills the whole
    picture (wide, can repeat sideways).
13. Done (two side by side across the river): **forest-log**: a fallen log seen from above, lying up and down, with a cut ring at the top end.
14. Done: **forest-bush**: a round berry bush seen from above (bare: the berries are drawn separately).
15. Done: **forest-fern**: a clump of ferns seen from above, fronds fanning out.
16. Done: **berries** and **mushroom**: a sprig of blackberries; a red mushroom with white spots (food, small).
17. Done: **hunter-stand** and **hunter-aim**: a hunter in the big-head style sitting on a tree-stand platform, seen
    a little from above: blaze-orange cap and vest over camouflage, a hunting rifle across his knees; and the
    same hunter with the rifle raised to his shoulder, pointing right. Friendly cartoon, no blood anywhere.
18. Done (as `forest-stand`, drawn standing, shown while no hunter sits in it): **tree-stand**: an empty wooden tree-stand platform seen from above: planks, a rail, a short ladder down.
19. Done: **corn** and **corn-pile** (as `forest-corn-pile`): a cob of corn in its green husk (food, small); **corn-pile**: kernels scattered on the ground.
20. Done: **deer-graze** and **deer-alert**: a doe from the side, facing right: head down eating grass; and head up,
    ears forward, white tail raised like a flag.
21. Done: **jay** and **jay-scold**: a Eurasian jay (pinkish brown, blue wing patch with black bars, pale crest)
    perched; and the same jay with its beak open, scolding.

## The Sanctuary
22. Done (as `sanctuary-meadow`, cut to 2:1): **sanctuary**: a wide picture, fills the whole picture: a sunny meadow with a wooden fence along the back,
    an open-fronted shelter with straw on the left, a pond and a tree on the right, wildflowers. No pigs
    (they are placed on top), no halo, rainbow or heavenly light: a real farm sanctuary on the ground.

## Food
23. Done: **apple**, **carrot** and **golden** (the golden glow is added in code).

## The Farm
24. Done: **farm-floor**, **farm-tree** (apple tree), **farm-fence** (one stretch, turned for the sides) and **farm-mud**.

## Walking
25. Done: **sow-walk-1/2** (only her legs are used, under whichever face she has), **farmer-walk-1/2**, **butcher-walk-1/2** and **deer-run-1/2** (made with ChatGPT, as Gemini refused the second frame).

## The Getaway backdrop
26. Done: **getaway-sky**, **getaway-hills-far**, **getaway-hills-near** (both on magenta) and **getaway-road**.

## Effects
27. Done: **effect-oink-wave** and **effect-swoosh** (on black), **effect-sparkle**, **effect-heart** and **effect-puff** (on green), all white so the game tints them.

## The Town wall, the panel icons and the logo
28. Done: **town-wall**, **icons-seasons** (blossom, sun, leaf, snowflake) and **icons-panel** (daisy, hourglass, ear tag), cut apart into `Resources/Icons`.
29. Done: **logo** on one line, in the panel (the first came out on two lines and is kept as `logo-stacked`, for a title screen).

## The sows in the Shed's crates
30. Done (attach `shed-crate.png` and `sow-calm.png`; she is drawn pink and the game recolours her pink to each pig's coat, so one picture serves Maya, Hazel, Rosie and Cedar):
    **shed-crate-sow** (a sow lying in the crate with her piglets), **shed-crate-sow-blink** (eyes closed), **shed-crate-sow-up** (the same, her head raised, hopeful) and **shed-crate-open** (the gate swung open, the crate empty).
    Seen from straight above like the Shed's crate, so they sit on its floor plan; a first try drawn at a three-quarter angle (the crate as a tall box) did not match the Shed.

## The 20 visitors, all redrawn in one go
31. Partly done (16 of 20 in; still to make: 2 photographer, 4 scientist, 19 butcher having second thoughts, 20 global news crew, and a matching 1 child and 10 whistleblower to replace the older ones): one picture per quest, in a single Gemini chat (attach `journalist.png` as the style, paste the list, then say "next"). Saved as `Resources/Characters/{quest id}`-style names: child, photographer, investigator, scientist, journalist, vet, chef, filmmaker, tech-founder, whistleblower, teacher, lawyer, organizer, sanctuary-founder, env-lawyer, author, exec, politician, butcher-hesitant, news-crew.
