import Phaser from 'phaser';
import GameScene from './scenes/GameScene.js';

window.__hhDifficulty = 'medium';

const config = {
  type: Phaser.CANVAS,
  width: 480,
  height: 480,
  parent: 'game-container',
  backgroundColor: '#6AAF4B',
  scene: [GameScene],
  input: {
    keyboard: { capture: ['UP', 'DOWN', 'LEFT', 'RIGHT', 'SPACE', 'W', 'A', 'S', 'D'] },
  },
  render: {
    antialias: true,
    pixelArt: false,
  },
};

const game = new Phaser.Game(config);

// Resize canvas to fill the game-wrap container
function resize() {
  const container = document.getElementById('game-container');
  if (!container) return;
  const size = container.offsetWidth;
  const canvas = container.querySelector('canvas');
  if (canvas) {
    canvas.style.width  = size + 'px';
    canvas.style.height = size + 'px';
  }
}

window.addEventListener('resize', resize);
// Initial resize after Phaser creates the canvas
setTimeout(resize, 100);
