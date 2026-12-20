# Happy Herd

A pig-farm survival game. The live game is the **Unity** version (in `unity/`), published as a WebGL build from `web/`.
The original Phaser + Vite version is kept in `src/` and `index.html` as the reference it was ported from
(`npm install && npm run dev` still runs it).

## Updating the live game
1. Open `unity/` in Unity 6000.6.11f1 and build: File > Build Profiles > Web, output `unity/Builds/WebGL`
   (compression Disabled, which GitHub Pages needs).
2. Run `tools/publish-web.sh` to copy the build into `web/`.
3. Commit `web/` and push to `main`. The workflow in `.github/workflows/deploy.yml` publishes `web/` to GitHub Pages.

Credits: pig sounds from the Soundwel Database (CC BY 4.0); see `unity/Assets/HappyHerd/Resources/Sounds/Pig/CREDITS.txt` and the journal screen.
