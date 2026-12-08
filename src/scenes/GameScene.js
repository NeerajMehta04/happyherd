import Phaser from 'phaser';
import { W, H, FM, DIFF, TREES, BABY_DEATH_HP_LOSS, BABY_DEATH_HAPPY_LOSS, MIN_MAX_HEALTH, MIN_MAX_HAPPINESS, BABY_TIMER_SECS, FARMER_SPAWN_MIN_AGE, FARMER_SPAWN_MAX_AGE, DAY_LEN, YEAR_DAYS } from '../data/constants.js';
import { EVENT_POOL, ALL_PIGS } from '../data/events.js';
import { loadProgress, saveProgress, clearProgress } from '../systems/persistence.js';

export default class GameScene extends Phaser.Scene {
  constructor() {
    super({ key: 'GameScene' });
  }

  // ─── Phaser lifecycle ─────────────────────────────────────────────────────

  create() {
    this.ctx = this.sys.game.canvas.getContext('2d');

    // Keyboard input
    this.cursors   = this.input.keyboard.createCursorKeys();
    this.wKey      = this.input.keyboard.addKey('W');
    this.aKey      = this.input.keyboard.addKey('A');
    this.sKey      = this.input.keyboard.addKey('S');
    this.dKey      = this.input.keyboard.addKey('D');
    this.spaceKey  = this.input.keyboard.addKey('SPACE');
    this.spaceKey.on('down', () => this.activateSuperpower());
    this.pKey = this.input.keyboard.addKey('P');
    this.pKey.on('down', () => this._togglePause());

    // Touch input
    this.touchStart = null;
    this.touchDir   = null;
    this.lastTapTime = 0;
    this.input.on('pointerdown',  (p) => { this.touchStart = { x: p.x, y: p.y }; });
    this.input.on('pointermove',  (p) => {
      if (this.touchStart) this.touchDir = { dx: p.x - this.touchStart.x, dy: p.y - this.touchStart.y };
    });
    this.input.on('pointerup',    (p) => {
      if (p.time - this.lastTapTime < 300) this.activateSuperpower();
      this.lastTapTime = p.time;
      this.touchStart = null;
      this.touchDir   = null;
    });

    // DOM button bindings
    this._bindDOM();

    this.msgTid      = null;
    this.pigFreedTid = null;
    this.paused      = false;

    // Draw custom canvas content after Phaser's own render step clears the canvas
    this.events.on('render', () => {
      const t = this.sys.game.loop.time / 1000;
      this._render(t);
    });

    this.initGame();
  }

  update(time, delta) {
    const dt = Math.min(delta / 1000, 0.1);
    const t  = time / 1000;

    if (this.paused) return;

    if (this.phase === 'playing') {
      this._handleInput(dt);
      this._updateGame(dt, t);
    } else if (this.phase === 'nirvana') {
      this._updateNirvana(dt, t);
    }
  }

  // ─── Initialisation ───────────────────────────────────────────────────────

  initGame() {
    const p = loadProgress();
    this.freedPigs       = p.freedPigs;
    this.triggeredEvents = p.triggeredEvents;
    this.livesLived      = p.livesLived;

    this.age       = 0;
    this.life      = 100;
    this.maxLife   = 100;
    this.hunger    = 100;
    this.happy     = 100;
    this.maxHappy  = 100;
    this.fed       = 0;
    this.day       = 1;
    this.dayTime   = 0;
    this.phase     = 'playing';
    this.paused    = false;
    this.babies    = 0;
    this.nirvanaTick = 0;
    this.butcherTimer = 0.25 * YEAR_DAYS * DAY_LEN + 3;
    this.farmerTimer  = 2 + Math.random() * 3;

    this.player = { x: 240, y: 240, r: 15, spd: 115 };
    this.sp     = { cd: 0, maxCd: DIFF[this._diff()].cd, flashR: 5, flashA: 0 };
    this.hitFlash  = 0;
    this.babyFlash = 0;
    this.shake     = 0;

    this.butchers     = [];
    this.foods        = [];
    this.particles    = [];
    this.farmers      = [];
    this.takenBabies  = [];
    this.visitor      = null;
    this.seqOrbs      = [];
    this.blastUsedThisVisit = false;

    this._spawnFood(DIFF[this._diff()].foodInit);
    this._selectLifeEvents();
    this._updateFarmCounter();

    // DOM state
    const gp = document.getElementById('genderPill');
    if (gp) { gp.textContent = '♀ Sow'; gp.className = 'gender-pill female'; }
    document.getElementById('sBabyStat')?.style && (document.getElementById('sBabyStat').style.display = '');

    ['overlayGO','overlayNV','overlayJournal','overlayTrueEnd'].forEach(id =>
      document.getElementById(id)?.classList.remove('show'));

    document.getElementById('dayPill')?.textContent && (document.getElementById('dayPill').textContent = 'Year 0');
    document.getElementById('sDay')  && (document.getElementById('sDay').textContent  = 1);
    document.getElementById('sFed')  && (document.getElementById('sFed').textContent  = 0);
    document.getElementById('visitorHint')?.classList.remove('show');
    document.getElementById('pigFreedPopup')?.classList.remove('show');

    this.showMsg('🐷 Survive 20 years! Help every visitor you meet.', 5000);
  }

  _diff() {
    return window.__hhDifficulty || 'medium';
  }

  _ageLabel(age, long) {
    let yrs = Math.floor(age);
    let mos = Math.round((age - yrs) * 12);
    if (mos === 12) { yrs++; mos = 0; }
    if (yrs === 0)  return long ? `${mos} mo`      : `${mos}m`;
    if (mos === 0)  return long ? `Year ${yrs}`    : `${yrs}y`;
    return long ? `Year ${yrs}, ${mos}mo` : `${yrs}y ${mos}m`;
  }

  _togglePause() {
    if (this.phase !== 'playing') return;
    this.paused = !this.paused;
    this.showMsg(this.paused ? '⏸ Paused — press P to resume' : '▶ Resumed', this.paused ? 99999 : 1500);
  }

  _selectLifeEvents() {
    const available = EVENT_POOL.filter(e =>
      !this.triggeredEvents.has(e.id) &&
      (!e.minLives || this.livesLived >= e.minLives));
    const pool = [...available];
    for (let i = pool.length - 1; i > 0; i--) {
      const j = Math.floor(Math.random() * (i + 1));
      [pool[i], pool[j]] = [pool[j], pool[i]];
    }
    const count = Math.min(pool.length, 7 + Math.floor(Math.random() * 2));
    this.lifeEvents = pool.slice(0, count)
      .sort((a, b) => a.age - b.age)
      .map(e => ({ ...e, triggered: false, done: false }));
  }

  // ─── Input ────────────────────────────────────────────────────────────────

  _handleInput(dt) {
    let dx = 0, dy = 0;

    if (this.cursors.left.isDown  || this.aKey.isDown) dx -= 1;
    if (this.cursors.right.isDown || this.dKey.isDown) dx += 1;
    if (this.cursors.up.isDown    || this.wKey.isDown) dy -= 1;
    if (this.cursors.down.isDown  || this.sKey.isDown) dy += 1;

    if (this.touchDir) {
      if (this.touchDir.dx < -12) dx -= 1;
      if (this.touchDir.dx >  12) dx += 1;
      if (this.touchDir.dy < -12) dy -= 1;
      if (this.touchDir.dy >  12) dy += 1;
    }

    if (dx && dy) { dx *= 0.707; dy *= 0.707; }

    this.player.x = Math.max(FM, Math.min(W - FM, this.player.x + dx * this.player.spd * dt));
    this.player.y = Math.max(FM, Math.min(H - FM, this.player.y + dy * this.player.spd * dt));

    // Spin visitor detection
    if (this.visitor?.state === 'waiting' && this.visitor.ev.action === 'spin') {
      const dist = Math.hypot(this.player.x - this.visitor.x, this.player.y - this.visitor.y);
      if (dist < 90) {
        const sk = this.visitor.spinKeys;
        if (this.aKey.isDown || this.cursors.left.isDown)  sk.add('L');
        if (this.dKey.isDown || this.cursors.right.isDown) sk.add('R');
        if (this.wKey.isDown || this.cursors.up.isDown)    sk.add('U');
        if (this.sKey.isDown || this.cursors.down.isDown)  sk.add('D');
        if (sk.size >= 4) this.succeedEvent();
      }
    }
  }

  // ─── Main update ─────────────────────────────────────────────────────────

  _updateGame(dt, t) {
    const diff = DIFF[this._diff()];

    // Aging
    this.age = Math.min(20, this.age + dt / (YEAR_DAYS * DAY_LEN));
    if (this.age >= 20) { this._triggerNV(); return; }

    // Needs
    this.hunger = Math.max(0, this.hunger - 3.5 * dt);
    if (this.hunger === 0) {
      this.life = Math.max(0, this.life - 4 * dt);
      if (this.life <= 0) { this._triggerGO(); return; }
    }
    if (this.hunger > 50) this.happy = Math.min(this.maxHappy, this.happy + 5 * dt);
    else                  this.happy = Math.max(0, this.happy - 8 * dt);

    if (this.hunger < 18 && Math.floor(t / 2) % 2 === 0 && t % 2 < 0.08)
      this.showMsg('⚠️ Starving! Find food!', 1500);

    // Day cycle
    this.dayTime += dt;
    if (this.dayTime >= DAY_LEN) {
      this.dayTime = 0;
      this.day++;
      document.getElementById('sDay') && (document.getElementById('sDay').textContent = this.day);
      if (this.foods.length < 4) this._spawnFood(2);
      else if (this.foods.length < 6) this._spawnFood(1);
    }

    // Food collision
    for (let i = this.foods.length - 1; i >= 0; i--) {
      const f = this.foods[i];
      if (Math.hypot(this.player.x - f.x, this.player.y - f.y) < this.player.r + f.r) {
        const { x: fx, y: fy, golden } = f;
        this.foods.splice(i, 1);
        this.hunger = Math.min(100, this.hunger + 32);
        this.fed++;
        document.getElementById('sFed') && (document.getElementById('sFed').textContent = this.fed);
        this._burst(fx, fy, golden ? '#FFD166' : f.type === 'apple' ? '#D92B1E' : '#F4821F', 5);
        this.showMsg(golden ? '✨ Golden food! +32' : f.type === 'apple' ? '🍎 Yummy! +32' : '🥕 Crunch! +32');
        this._notifyEatNearVisitor(fx, fy, !!golden);
        if (this.foods.length < 4) this._spawnFood(1);
      }
    }

    // Superpower cooldown
    if (this.sp.cd > 0) this.sp.cd = Math.max(0, this.sp.cd - dt);
    if (this.sp.flashA > 0) {
      this.sp.flashR += 275 * dt;
      this.sp.flashA = Math.max(0, this.sp.flashA - 2 * dt);
    }

    // Systems
    this._checkEventTriggers();
    this._updateVisitor(dt, t);
    this._checkSeqOrbs();
    this._updateFarmers(dt);
    this._updateButchers(dt);

    if (this.hitFlash > 0)  this.hitFlash  = Math.max(0, this.hitFlash  - dt * 3.5);
    if (this.babyFlash > 0) this.babyFlash = Math.max(0, this.babyFlash - dt * 1.8);
    if (this.shake > 0) this.shake = Math.max(0, this.shake - dt * 4);

    // Particles
    for (let i = this.particles.length - 1; i >= 0; i--) {
      const p = this.particles[i];
      p.x += p.vx * dt; p.y += p.vy * dt;
      p.vy += 60 * dt; p.vx *= 0.98;
      p.life -= dt * (p.slash ? 2.5 : 1.4);
      if (p.life <= 0) this.particles.splice(i, 1);
    }

    // DOM updates
    this._updateDOM(t);
  }

  _updateNirvana(dt, t) {
    this.nirvanaTick += dt;
    if (Math.random() < dt * 8)
      this._burst(this.player.x, this.player.y - this.nirvanaTick * 8, '#FFD166', 2);
    for (let i = this.particles.length - 1; i >= 0; i--) {
      const p = this.particles[i];
      p.x += p.vx * dt; p.y += p.vy * dt;
      p.vy -= 15 * dt; p.life -= dt * 0.7;
      if (p.life <= 0) this.particles.splice(i, 1);
    }
  }

  _updateDOM(t) {
    const h = this.hunger;
    const hFill = document.getElementById('hungerFill');
    if (hFill) {
      hFill.style.width = h + '%';
      hFill.style.background = h > 55
        ? 'linear-gradient(90deg,#E55D00,#F97316,#FFAD3B)'
        : h > 25
          ? 'linear-gradient(90deg,#D97706,#F59E0B,#FCD34D)'
          : 'linear-gradient(90deg,#991B1B,#DC2626,#EF4444)';
    }

    const lp = this.life / this.maxLife * 100;
    const lFill = document.getElementById('lifeFill');
    if (lFill) {
      lFill.style.width = lp + '%';
      lFill.style.background = lp > 60
        ? 'linear-gradient(90deg,#16A34A,#22C55E)'
        : lp > 30
          ? 'linear-gradient(90deg,#D97706,#F59E0B)'
          : 'linear-gradient(90deg,#991B1B,#DC2626)';
    }
    const lifeVal = document.getElementById('lifeVal');
    if (lifeVal) lifeVal.textContent = this.maxLife < 100
      ? `${Math.round(this.life)}/${Math.round(this.maxLife)}`
      : Math.round(this.life);

    const ageFill = document.getElementById('ageFill');
    if (ageFill) ageFill.style.width = (this.age / 20 * 100) + '%';
    const ageVal = document.getElementById('ageVal');
    if (ageVal) ageVal.textContent = this._ageLabel(this.age, false);

    const dp = document.getElementById('dayPill');
    if (dp) dp.textContent = this._ageLabel(this.age, true);

    const hpFill = document.getElementById('happyFill');
    if (hpFill) hpFill.style.width = (this.happy / this.maxHappy * 100) + '%';
    const happyVal = document.getElementById('happyVal');
    const happyTxt = this.maxHappy < 100
      ? `${Math.round(this.happy)}/${Math.round(this.maxHappy)}`
      : Math.round(this.happy);
    if (happyVal) happyVal.textContent = happyTxt;
    const sMood = document.getElementById('sMood');
    if (sMood) sMood.textContent = happyTxt;

    const pp = (1 - this.sp.cd / this.sp.maxCd) * 100;
    const pFill = document.getElementById('powerFill');
    if (pFill) pFill.style.width = Math.max(0, pp) + '%';
    const pHint = document.getElementById('powerHint');
    if (pHint) pHint.innerHTML = this.sp.cd <= 0
      ? '<span class="power-ready">SPACE ready!</span>'
      : `${this.sp.cd.toFixed(1)}s`;
    const oinkBtn = document.getElementById('oinkBtn');
    if (oinkBtn) oinkBtn.disabled = this.sp.cd > 0;
  }

  // ─── Spawning ─────────────────────────────────────────────────────────────

  _spawnFood(n = 1) {
    const m = 52;
    for (let i = 0; i < n; i++) {
      this.foods.push({
        x: m + Math.random() * (W - m * 2),
        y: m + Math.random() * (H - m * 2),
        r: 9,
        type: Math.random() > 0.5 ? 'apple' : 'carrot',
        bob: Math.random() * Math.PI * 2,
      });
    }
  }

  _spawnButcher() {
    const e = Math.floor(Math.random() * 4), m = FM;
    let bx, by;
    if      (e === 0) { bx = m + Math.random() * (W - m * 2); by = m; }
    else if (e === 1) { bx = W - m; by = m + Math.random() * (H - m * 2); }
    else if (e === 2) { bx = m + Math.random() * (W - m * 2); by = H - m; }
    else              { bx = m; by = m + Math.random() * (H - m * 2); }
    this.butchers.push({ x: bx, y: by, r: 14, state: 'chasing', cooldown: 0, wanderA: Math.random() * Math.PI * 2, halo: 0, dropT: 0, wt: 0, fleeVx: 0, fleeVy: 0 });
  }

  _spawnFarmer() {
    const e = Math.floor(Math.random() * 4), m = FM;
    let fx, fy;
    if      (e === 0) { fx = m + Math.random() * (W - m * 2); fy = m; }
    else if (e === 1) { fx = W - m; fy = m + Math.random() * (H - m * 2); }
    else if (e === 2) { fx = m + Math.random() * (W - m * 2); fy = H - m; }
    else              { fx = m; fy = m + Math.random() * (H - m * 2); }
    this.farmers.push({ x: fx, y: fy, r: 14, state: 'chasing', cooldown: 0, wt: 0, fleeVx: 0, fleeVy: 0, caughtBaby: false, blasted: false });
  }

  // ─── Entity updates ───────────────────────────────────────────────────────

  _maxButchers() {
    const d = this._diff();
    return d === 'easy' ? 1 : d === 'medium' ? (this.age >= 15 ? 2 : 1) : (this.age >= 10 ? 2 : 1);
  }

  _butcherSpeed() {
    return (15 + this.age * 18) * DIFF[this._diff()].spdMult;
  }

  _updateButchers(dt) {
    const diff = DIFF[this._diff()];
    if (this.age >= 0.25) {
      this.butcherTimer -= dt;
      const active = this.butchers.filter(b => b.state !== 'done').length;
      if (active < this._maxButchers() && this.butcherTimer <= 0) {
        if (this.age >= FARMER_SPAWN_MAX_AGE || Math.random() < 0.2) this._spawnButcher();
        this.butcherTimer = this.age >= FARMER_SPAWN_MAX_AGE ? diff.respawn : diff.respawn * 3;
      }
    }

    const spd = this._butcherSpeed();
    for (let i = this.butchers.length - 1; i >= 0; i--) {
      const b = this.butchers[i];
      b.wt += dt;

      if (b.state === 'chasing') {
        const dx = this.player.x - b.x, dy = this.player.y - b.y, d = Math.hypot(dx, dy) || 1;
        if (b.cooldown > 0) {
          b.cooldown -= dt;
          b.x -= (dx / d) * 18 * dt;
          b.y -= (dy / d) * 18 * dt;
        } else {
          if (d > 2) { b.x += (dx / d) * spd * dt; b.y += (dy / d) * spd * dt; }
          if (d < b.r + this.player.r) {
            const dmg = diff.maxDmg;
            this.life = Math.max(0, this.life - dmg);
            b.cooldown = 2.5;
            this._burst(this.player.x, this.player.y, '#EF4444', 14);
            this._burst(this.player.x, this.player.y, '#fff', 6);
            this._slashBurst(this.player.x, this.player.y, Math.atan2(dy, dx));
            this.hitFlash = 1;
            this.shake = 1;
            this._notifyHitWhileVisitor();
            this.showMsg(`🔪 Strike! −${dmg} life`);
            if (this.life <= 0) this._triggerGO();
          }
        }
      } else if (b.state === 'fleeing') {
        b.x += b.fleeVx * dt; b.y += b.fleeVy * dt;
        if (b.x < FM - 50 || b.x > W - FM + 50 || b.y < FM - 50 || b.y > H - FM + 50) b.state = 'done';
      } else if (b.state === 'enlightened') {
        b.wanderA += (Math.random() - 0.5) * dt;
        b.x += Math.cos(b.wanderA) * 30 * dt;
        b.y += Math.sin(b.wanderA) * 30 * dt;
        b.halo = Math.min(1, b.halo + dt * 0.5);
        b.dropT = Math.min(1, b.dropT + dt * 2);
        b.wt -= dt;
        if (b.wt <= 0) b.state = 'done';
      } else if (b.state === 'done') {
        this.butchers.splice(i, 1);
        continue;
      }

      b.x = Math.max(FM - 60, Math.min(W - FM + 60, b.x));
      b.y = Math.max(FM - 60, Math.min(H - FM + 60, b.y));
    }
  }

  _updateFarmers(dt) {
    const diff = DIFF[this._diff()];
    if (this.age >= FARMER_SPAWN_MIN_AGE) {
      this.farmerTimer -= dt;
      if (this.farmers.filter(f => f.state !== 'done').length < diff.maxFarmers && this.farmerTimer <= 0) {
        if (this.age < FARMER_SPAWN_MAX_AGE || Math.random() < 0.15) {
          this._spawnFarmer();
          if (this.age < FARMER_SPAWN_MAX_AGE && Math.random() < diff.raidChance) {
            this._spawnButcher();
            this.showMsg('⚠️ Raiding party!', 2000);
          }
        }
        this.farmerTimer = this.age < FARMER_SPAWN_MAX_AGE
          ? diff.respawn * 0.9
          : diff.respawn * 5;
      }
    }

    const spd = this._butcherSpeed();
    for (let i = this.farmers.length - 1; i >= 0; i--) {
      const f = this.farmers[i];
      f.wt += dt;

      if (f.state === 'chasing') {
        const dx = this.player.x - f.x, dy = this.player.y - f.y, d = Math.hypot(dx, dy) || 1;
        if (f.cooldown > 0) {
          f.cooldown -= dt;
          f.x -= (dx / d) * 12 * dt;
          f.y -= (dy / d) * 12 * dt;
        } else {
          if (d > 2) { f.x += (dx / d) * spd * dt; f.y += (dy / d) * spd * dt; }
          if (d < f.r + this.player.r) {
            this.takenBabies.push({ id: Date.now() + Math.random(), timer: BABY_TIMER_SECS, maxTimer: BABY_TIMER_SECS });
            this.babies++;
            document.getElementById('sBabyNum') && (document.getElementById('sBabyNum').textContent = this.babies);
            this._burst(this.player.x, this.player.y - 10, '#F472B6', 20);
            this._burst(this.player.x, this.player.y - 10, '#fff', 8);
            this.babyFlash = 1;
            this.shake = 0.7;
            this.showMsg('😢 Baby taken away… she won\'t forget.', 3500);
            f.caughtBaby = true;
            f.state = 'grabPause';
            f.grabT = 0.65;
            const ex = f.x - this.player.x, ey = f.y - this.player.y, ed = Math.hypot(ex, ey) || 1;
            f.fleeVx = (ex / ed) * 95 + (Math.random() - 0.5) * 25;
            f.fleeVy = (ey / ed) * 95 + (Math.random() - 0.5) * 25;
          }
        }
      } else if (f.state === 'grabPause') {
        f.grabT -= dt;
        if (f.grabT <= 0) f.state = 'fleeing';
      } else if (f.state === 'fleeing') {
        f.x += f.fleeVx * dt; f.y += f.fleeVy * dt;
        // Distress trail from piglet
        if (f.caughtBaby && Math.random() < dt * 10) {
          const px = f.x + 18, py = f.y + 4;
          this.particles.push({ x: px, y: py, vx: (Math.random() - 0.5) * 30, vy: -20 - Math.random() * 30, r: 2.5, life: 0.9, color: '#F472B6' });
        }
        if (f.x < FM - 50 || f.x > W - FM + 50 || f.y < FM - 50 || f.y > H - FM + 50) f.state = 'done';
      } else if (f.state === 'done') {
        this.farmers.splice(i, 1);
        continue;
      }

      f.x = Math.max(FM - 60, Math.min(W - FM + 60, f.x));
      f.y = Math.max(FM - 60, Math.min(H - FM + 60, f.y));
    }

    for (let i = this.takenBabies.length - 1; i >= 0; i--) {
      const b = this.takenBabies[i];
      b.timer -= dt;
      if (b.timer <= 0) { this._babyKilled(); this.takenBabies.splice(i, 1); }
    }
  }

  _babyKilled() {
    this.maxLife  = Math.max(MIN_MAX_HEALTH,    this.maxLife  - BABY_DEATH_HP_LOSS);
    this.maxHappy = Math.max(MIN_MAX_HAPPINESS, this.maxHappy - BABY_DEATH_HAPPY_LOSS);
    this.life     = Math.min(this.life,  this.maxLife);
    this.happy    = Math.min(this.happy, this.maxHappy);
    this._burst(this.player.x, this.player.y, '#FF69B4', 16);
    this._burst(this.player.x, this.player.y, '#EF4444', 8);
    this.showMsg('💔 Baby lost. Max life & joy reduced forever.', 4500);
    if (this.life <= 0) this._triggerGO();
  }

  // ─── Superpower ───────────────────────────────────────────────────────────

  activateSuperpower() {
    if (this.sp.cd > 0 || this.phase !== 'playing') return;
    const diff = DIFF[this._diff()];
    this.sp.cd = diff.cd; this.sp.maxCd = diff.cd;
    this.sp.flashR = 5; this.sp.flashA = 1.0;
    this._notifyBlastNearVisitor();
    let nButcher = 0, nFarmer = 0;

    this.butchers.forEach(b => {
      const d = Math.hypot(this.player.x - b.x, this.player.y - b.y);
      if (d < 145 && b.state === 'chasing') {
        b.state = 'fleeing';
        const dx = b.x - this.player.x, dy = b.y - this.player.y, dist = Math.hypot(dx, dy) || 1;
        b.fleeVx = (dx / dist) * 185 + (Math.random() - 0.5) * 40;
        b.fleeVy = (dy / dist) * 185 + (Math.random() - 0.5) * 40;
        this._burst(b.x, b.y, '#B0BEC5', 10); this._burst(b.x, b.y, '#FFD166', 5);
        nButcher++;
      }
    });

    this.farmers.forEach(f => {
      const d = Math.hypot(this.player.x - f.x, this.player.y - f.y);
      if (d < 145 && f.state === 'chasing') {
        f.state = 'fleeing';
        f.blasted = true;
        const dx = f.x - this.player.x, dy = f.y - this.player.y, dist = Math.hypot(dx, dy) || 1;
        f.fleeVx = (dx / dist) * 185 + (Math.random() - 0.5) * 40;
        f.fleeVy = (dy / dist) * 185 + (Math.random() - 0.5) * 40;
        this._burst(f.x, f.y, '#FFD166', 10); this._burst(f.x, f.y, '#86EFAC', 6);
        nFarmer++;
      }
    });

    this._burst(this.player.x, this.player.y, '#FFD166', 24);
    this._burst(this.player.x, this.player.y, 'rgba(255,255,255,.8)', 12);
    const n = nButcher + nFarmer;
    let msg;
    if (n === 0)        msg = '⚡ Oink Blast! No one in range.';
    else if (nFarmer && nButcher) msg = `💥 OINK BLAST! Farmer and butcher ran away!`;
    else if (nFarmer)   msg = `💥 OINK BLAST! Farmer got dizzy and ran away! 😵`;
    else                msg = `💥 OINK BLAST! ${nButcher} butcher${nButcher > 1 ? 's' : ''} fled!`;
    this.showMsg(msg, n > 0 ? 3000 : 1800);
  }

  // ─── Visitor / event system ───────────────────────────────────────────────

  _checkEventTriggers() {
    if (this.visitor || this.phase !== 'playing') return;
    for (const ev of this.lifeEvents) {
      if (!ev.done && !ev.triggered && this.age >= ev.age && this.age < ev.age + 0.5) {
        this._spawnVisitor(ev);
        return;
      }
    }
  }

  _spawnVisitor(ev) {
    ev.triggered = true;
    const side = Math.floor(Math.random() * 4), m = 58;
    let vx, vy;
    if      (side === 0) { vx = m + Math.random() * (W - 2 * m); vy = m; }
    else if (side === 1) { vx = W - m; vy = m + Math.random() * (H - 2 * m); }
    else if (side === 2) { vx = m + Math.random() * (W - 2 * m); vy = H - m; }
    else                 { vx = m; vy = m + Math.random() * (H - 2 * m); }

    this.blastUsedThisVisit = false;
    this.visitor = {
      ev, x: vx, y: vy,
      timer: ev.action === 'alive' ? 1 : 15,
      maxTimer: 15,
      state: 'waiting',
      holdTimer: 0, surviveTimer: 0, wasHit: false,
      spinKeys: new Set(), seqNext: 1,
    };

    if (ev.action === 'sequence') this.seqOrbs = this._spawnSeqOrbs(vx, vy);
    else if (ev.action === 'eat_golden') {
      const a = Math.random() * Math.PI * 2;
      this.foods.push({
        x: Math.max(FM + 10, Math.min(W - FM - 10, vx + Math.cos(a) * 70)),
        y: Math.max(FM + 10, Math.min(H - FM - 10, vy + Math.sin(a) * 70)),
        r: 9, type: 'golden', bob: 0, golden: true,
      });
    }

    const _vCols = { 'child-bond': '#60A5FA', 'photographer': '#F472B6', 'investigator': '#F87171', 'scientist': '#A78BFA', 'journalist': '#FCD34D', 'kind-vet': '#34D399', 'chef': '#86EFAC', 'filmmaker': '#C084FC', 'tech-founder': '#67E8F9', 'whistleblower': '#FB923C', 'schoolteacher': '#60A5FA', 'lawyer': '#C4B5FD', 'ballot-organizer': '#FBBF24', 'sanctuary-founder': '#86EFAC', 'env-lawyer': '#4ADE80', 'author': '#FCA5A5', 'corp-ethics': '#94A3B8', 'politician': '#60A5FA', 'butcher-redemption': '#EF4444', 'news-crew': '#FCD34D' };
    this._showVisitorHint(ev.hint, ev.label, _vCols[ev.id] || '#FFD166');
    this.showMsg(`👤 ${ev.label} appeared! ${ev.hint}`, 5000);
    if (ev.action === 'alive') setTimeout(() => this.succeedEvent(), 500);
  }

  _spawnSeqOrbs(vx, vy) {
    return [0, 1, 2].map(i => {
      const a = (i / 3) * Math.PI * 2, dist = 85 + Math.random() * 35;
      return {
        x: Math.max(FM + 12, Math.min(W - FM - 12, vx + Math.cos(a) * dist)),
        y: Math.max(FM + 12, Math.min(H - FM - 12, vy + Math.sin(a) * dist)),
        r: 11, step: i + 1, collected: false,
      };
    });
  }

  _updateVisitor(dt, t) {
    if (!this.visitor || this.phase !== 'playing') return;
    const v = this.visitor;

    if (v.state === 'leaving') {
      v.leaveT = (v.leaveT || 0) + dt;
      if (v.leaveT > 1.2) this.visitor = null;
      return;
    }

    v.timer -= dt;
    if (v.timer <= 0) { v.ev.triggered = false; v.ev.done = false; this._failEvent(); return; }

    // Update quest card timer ring
    if (v.ev.action !== 'alive') {
      const frac = Math.max(0, v.timer / (v.maxTimer || 15));
      const ring = document.getElementById('qRing');
      const secs = document.getElementById('qSecs');
      if (ring) ring.setAttribute('stroke-dasharray', (frac * 62.8).toFixed(2) + ' 62.8');
      if (secs) secs.textContent = Math.ceil(v.timer) + 's';
    }

    const { ev } = v;
    const dist = Math.hypot(this.player.x - v.x, this.player.y - v.y);

    if (ev.action === 'approach' || ev.action === 'sanctuary-founder') {
      if (dist < 65) { v.holdTimer += dt; if (v.holdTimer >= (ev.approachSecs || 3)) this.succeedEvent(); }
      else v.holdTimer = Math.max(0, v.holdTimer - dt * 0.5);
    } else if (ev.action === 'approach_butcher') {
      if (this.blastUsedThisVisit) { this._failEvent(); return; }
      if (dist < 65) { v.holdTimer += dt; if (v.holdTimer >= (ev.approachSecs || 3)) this.succeedEvent(); }
      else v.holdTimer = Math.max(0, v.holdTimer - dt * 0.5);
    } else if (ev.action === 'survive_attack') {
      if (v.wasHit) this.succeedEvent();
    } else if (ev.action === 'survive') {
      if (!v.surviveHit) {
        v.surviveTimer += dt;
        if (v.surviveTimer >= (ev.surviveSecs || 15)) this.succeedEvent();
      }
    }
  }

  succeedEvent() {
    if (!this.visitor || this.visitor.state !== 'waiting') return;
    this.visitor.state = 'leaving'; this.visitor.leaveT = 0;
    this._hideVisitorHint(); this.seqOrbs = [];

    const ev = this.visitor.ev;
    ev.done = true; this.triggeredEvents.add(ev.id);

    const pig = ALL_PIGS.find(p => p.event === ev.id);
    if (pig && !this.freedPigs.find(p => p.name === pig.name)) {
      this.freedPigs.push({ name: pig.name, story: pig.story, life: this.livesLived + 1, age: this.age.toFixed(1) });
      saveProgress({ freedPigs: this.freedPigs, triggeredEvents: this.triggeredEvents, livesLived: this.livesLived });
      this._updateFarmCounter();
      this._showPigFreed(pig);
      this._burst(this.visitor.x, this.visitor.y, '#34D399', 20);
      this._burst(this.visitor.x, this.visitor.y, '#FFD166', 12);
      if (this.freedPigs.length >= 20) setTimeout(() => this._triggerTrueEnd(), 3500);
    }
  }

  _failEvent() {
    if (!this.visitor) return;
    this.visitor.state = 'leaving'; this.visitor.leaveT = 0;
    this._hideVisitorHint(); this.seqOrbs = [];
    this.showMsg('⌚ They couldn\'t wait — but will return another life…', 3000);
  }

  _checkSeqOrbs() {
    if (!this.visitor || this.visitor.state !== 'waiting' || this.visitor.ev.action !== 'sequence') return;
    for (const o of this.seqOrbs) {
      if (!o.collected) {
        if (o.step === this.visitor.seqNext && Math.hypot(this.player.x - o.x, this.player.y - o.y) < this.player.r + o.r) {
          o.collected = true;
          this._burst(o.x, o.y, ['#FFD166', '#34D399', '#A78BFA'][o.step - 1], 8);
          this.visitor.seqNext++;
          if (this.visitor.seqNext > 3) this.succeedEvent();
        }
        break;
      }
    }
  }

  _notifyBlastNearVisitor() {
    if (!this.visitor || this.visitor.state !== 'waiting') return;
    if (this.visitor.ev.action === 'blast' && Math.hypot(this.player.x - this.visitor.x, this.player.y - this.visitor.y) < 170)
      this.succeedEvent();
    if (this.visitor.ev.action === 'approach_butcher') { this.blastUsedThisVisit = true; this._failEvent(); }
  }

  _notifyEatNearVisitor(fx, fy, isGolden) {
    if (!this.visitor || this.visitor.state !== 'waiting') return;
    const a = this.visitor.ev.action;
    const d = Math.hypot(fx - this.visitor.x, fy - this.visitor.y);
    if (a === 'eat_near' && d < 160) this.succeedEvent();
    if (a === 'eat_golden' && isGolden) this.succeedEvent();
  }

  _notifyHitWhileVisitor() {
    if (!this.visitor || this.visitor.state !== 'waiting') return;
    const a = this.visitor.ev.action;
    if (a === 'survive_attack') { this.visitor.wasHit = true; }
    if (a === 'survive') { this.visitor.surviveTimer = 0; this.showMsg('⚔️ Timer reset — avoid hunters!', 1800); }
  }

  // ─── Game over / nirvana ──────────────────────────────────────────────────

  _triggerGO() {
    this.phase = 'gameover';
    this.livesLived++;
    saveProgress({ freedPigs: this.freedPigs, triggeredEvents: this.triggeredEvents, livesLived: this.livesLived });
    document.getElementById('goAge') && (document.getElementById('goAge').textContent = this.age.toFixed(1));
    document.getElementById('goFed') && (document.getElementById('goFed').textContent = this.fed);
    document.getElementById('goDay') && (document.getElementById('goDay').textContent = this.day);
    document.getElementById('overlayGO')?.classList.add('show');
  }

  _triggerNV() {
    this.phase = 'nirvana'; this.nirvanaTick = 0;
    this.livesLived++;
    saveProgress({ freedPigs: this.freedPigs, triggeredEvents: this.triggeredEvents, livesLived: this.livesLived });
    document.getElementById('nvFed') && (document.getElementById('nvFed').textContent = this.fed);
    document.getElementById('nvDay') && (document.getElementById('nvDay').textContent = this.day);
    document.getElementById('overlayNV')?.classList.add('show');
  }

  _triggerTrueEnd() {
    ['overlayGO','overlayNV','overlayJournal'].forEach(id => document.getElementById(id)?.classList.remove('show'));
    document.getElementById('overlayTrueEnd')?.classList.add('show');
  }

  // ─── Journal / UI helpers ─────────────────────────────────────────────────

  _updateFarmCounter() {
    const r = Math.max(0, 20 - this.freedPigs.length);
    const el = document.getElementById('farmCounter');
    if (el) el.textContent = r > 0 ? `🐷 ${r} in captivity` : '🌿 Farm is a sanctuary!';
  }

  _showVisitorHint(text, label, color) {
    const el = document.getElementById('visitorHint');
    if (!el) return;
    const c = color || '#FFD166';
    const bar  = document.getElementById('qBar');
    const dot  = document.getElementById('qDot');
    const name = document.getElementById('qName');
    const hint = document.getElementById('qHint');
    const ring = document.getElementById('qRing');
    const secs = document.getElementById('qSecs');
    if (bar)  bar.style.background = c;
    if (dot)  dot.style.background = c;
    if (name) name.textContent = (label || '').toUpperCase();
    if (hint) hint.textContent = text;
    if (ring) { ring.style.stroke = c; ring.setAttribute('stroke-dasharray', '62.8 62.8'); }
    if (secs) secs.textContent = '15s';
    el.classList.add('show');
  }

  _hideVisitorHint() {
    document.getElementById('visitorHint')?.classList.remove('show');
  }

  _showPigFreed(pig) {
    const el = document.getElementById('pigFreedPopup');
    if (!el) return;
    el.innerHTML = `🐷 <strong>${pig.name}</strong> is free!<br><span style="font-size:.62rem;font-weight:400">${pig.story}</span>`;
    el.classList.add('show');
    if (this.pigFreedTid) clearTimeout(this.pigFreedTid);
    this.pigFreedTid = setTimeout(() => el.classList.remove('show'), 4500);
  }

  showJournal() {
    ['overlayGO','overlayNV'].forEach(id => document.getElementById(id)?.classList.remove('show'));
    document.getElementById('jLives')  && (document.getElementById('jLives').textContent  = this.livesLived);
    document.getElementById('jFreed')  && (document.getElementById('jFreed').textContent  = this.freedPigs.length);
    document.getElementById('jRemain') && (document.getElementById('jRemain').textContent = Math.max(0, 20 - this.freedPigs.length));

    const subs = ['The movement has just begun…','Every life moves the needle…','Every life moves the needle…','The tide is turning…','The tide is turning…','The tide is turning…','Half the farm senses something new…','Half the farm senses something new…','So close to change…','So close to change…','So close to change…','So close to change…','The world is watching…','The world is watching…','The world is watching…','One final push…','One final push…','One final push…','One final life may free them all…','One final life may free them all…','All 20 pigs are free — the story must be told.'];
    document.getElementById('jSub') && (document.getElementById('jSub').textContent = subs[Math.min(this.freedPigs.length, 20)]);

    const grid = document.getElementById('jPigGrid');
    if (grid) {
      grid.innerHTML = '';
      ALL_PIGS.forEach(pig => {
        const freed = this.freedPigs.find(p => p.name === pig.name);
        const c = document.createElement('div');
        c.className = 'pig-card' + (freed ? ' freed' : '');
        c.innerHTML = `<div class="pig-card-name">${freed ? '🐷' : '🔒'} ${pig.name}</div>`
          + `<div class="pig-card-story">${freed ? freed.story : 'Still waiting…'}</div>`
          + (freed ? `<div class="pig-card-meta">Life ${freed.life} · age ${freed.age}</div>` : '');
        grid.appendChild(c);
      });
    }
    document.getElementById('overlayJournal')?.classList.add('show');
  }

  reincarnate() {
    document.getElementById('overlayJournal')?.classList.remove('show');
    this.initGame();
  }

  resetProgress() {
    clearProgress();
    this.freedPigs = []; this.triggeredEvents = new Set(); this.livesLived = 0;
    ['overlayJournal','overlayTrueEnd'].forEach(id => document.getElementById(id)?.classList.remove('show'));
    this.initGame();
  }

  setDiff(d) {
    window.__hhDifficulty = d;
    if (this.sp) this.sp.maxCd = DIFF[d].cd;
    document.querySelectorAll('.diff-btn').forEach(b => b.classList.toggle('active', b.dataset.d === d));
  }

  // ─── Particles ────────────────────────────────────────────────────────────

  _burst(x, y, color, n) {
    for (let i = 0; i < n; i++) {
      const a = Math.random() * Math.PI * 2, s = 55 + Math.random() * 95;
      this.particles.push({ x, y, vx: Math.cos(a) * s, vy: Math.sin(a) * s, r: 2 + Math.random() * 3, life: 1, color });
    }
  }

  _slashBurst(x, y, hitAngle) {
    // 3 slash lines fanning out from impact
    for (let i = 0; i < 3; i++) {
      const a = hitAngle - 0.5 + i * 0.5;
      const s = 90 + Math.random() * 60;
      this.particles.push({ x, y, vx: Math.cos(a) * s, vy: Math.sin(a) * s, r: 1.5, life: 1, color: '#fff', slash: true, angle: a, len: 18 + i * 6 });
    }
  }

  showMsg(txt, dur = 2000) {
    const el = document.getElementById('msg');
    if (!el) return;
    el.textContent = txt; el.style.opacity = '1';
    if (this.msgTid) clearTimeout(this.msgTid);
    this.msgTid = setTimeout(() => { el.style.opacity = '0'; }, dur);
  }

  // ─── Rendering ────────────────────────────────────────────────────────────

  _render(t) {
    const ctx = this.ctx;
    ctx.clearRect(0, 0, W, H);

    // Screen shake
    const shakeAmt = this.shake > 0 ? Math.sin(this.shake * 40) * 6 * this.shake : 0;
    if (shakeAmt) { ctx.save(); ctx.translate(shakeAmt, shakeAmt * 0.5); }

    this._drawGrass(ctx);
    TREES.forEach(tr => this._drawTree(ctx, tr.x, tr.y));

    if (this.phase !== 'gameover') this.foods.forEach(f => this._drawFood(ctx, f, t));

    this._drawFlash(ctx);

    this.particles.forEach(p => {
      ctx.save();
      ctx.globalAlpha = p.life;
      if (p.slash) {
        ctx.strokeStyle = p.color;
        ctx.lineWidth = 2.5 * p.life;
        ctx.lineCap = 'round';
        ctx.beginPath();
        ctx.moveTo(p.x - Math.cos(p.angle) * p.len * 0.3, p.y - Math.sin(p.angle) * p.len * 0.3);
        ctx.lineTo(p.x + Math.cos(p.angle) * p.len * 0.7, p.y + Math.sin(p.angle) * p.len * 0.7);
        ctx.stroke();
      } else {
        ctx.fillStyle = p.color;
        ctx.beginPath(); ctx.arc(p.x, p.y, p.r * p.life, 0, Math.PI * 2); ctx.fill();
      }
      ctx.restore();
    });

    this.farmers.forEach(f  => this._drawFarmer(ctx, f, t));
    this.butchers.forEach(b => this._drawButcher(ctx, b, t));
    if (this.visitor) this._drawVisitor(ctx, this.visitor, t);
    this._drawSeqOrbs(ctx, t);
    this._drawTakenBabies(ctx, t);
    this._drawPig(ctx, this.player.x, this.player.y, t);

    // Night overlay
    const dp = this.dayTime / DAY_LEN;
    if (dp > 0.72) {
      const a = Math.pow((dp - 0.72) / 0.28, 2) * 0.38;
      ctx.fillStyle = `rgba(10,5,42,${a})`; ctx.fillRect(0, 0, W, H);
    }

    if (this.phase === 'nirvana') {
      const a = Math.min(0.4, this.nirvanaTick * 0.07);
      ctx.fillStyle = `rgba(255,220,80,${a})`; ctx.fillRect(0, 0, W, H);
    }

    // Hit flash (red overlay)
    if (this.hitFlash > 0) {
      ctx.fillStyle = `rgba(220,30,30,${this.hitFlash * 0.32})`;
      ctx.fillRect(0, 0, W, H);
    }
    // Baby taken flash (pink overlay)
    if (this.babyFlash > 0) {
      ctx.fillStyle = `rgba(244,114,182,${this.babyFlash * 0.28})`;
      ctx.fillRect(0, 0, W, H);
    }

    if (shakeAmt) ctx.restore();

    if (this.paused) {
      ctx.fillStyle = 'rgba(0,0,0,0.5)'; ctx.fillRect(0, 0, W, H);
      ctx.save();
      ctx.fillStyle = 'rgba(255,248,231,0.95)';
      ctx.font = 'bold 36px Nunito,sans-serif'; ctx.textAlign = 'center';
      ctx.fillText('⏸ PAUSED', W / 2, H / 2 - 10);
      ctx.font = '14px Nunito,sans-serif';
      ctx.fillStyle = '#C4A87A';
      ctx.fillText('Press P to resume', W / 2, H / 2 + 20);
      ctx.textAlign = 'left';
      ctx.restore();
    }
  }

  _drawGrass(ctx) {
    ctx.fillStyle = '#6AAF4B'; ctx.fillRect(0, 0, W, H);
    ctx.fillStyle = '#5FA040';
    for (let gx = 0; gx < 8; gx++) for (let gy = 0; gy < 8; gy++)
      if ((gx + gy) % 2 === 0) ctx.fillRect(gx * 60, gy * 60, 60, 60);
    ctx.fillStyle = '#72BA52'; ctx.beginPath(); ctx.roundRect(36, 36, W - 72, H - 72, 8); ctx.fill();
    ctx.strokeStyle = '#7A4F28'; ctx.lineWidth = 5; ctx.strokeRect(34, 34, W - 68, H - 68);
    ctx.fillStyle = '#8B5E3C';
    for (let i = 0; i <= 7; i++) {
      const t2 = i / 7, s = W - 68;
      ctx.fillRect(34 + t2 * s - 3, 30, 6, 12);
      ctx.fillRect(34 + t2 * s - 3, H - 42, 6, 12);
      ctx.fillRect(30, 34 + t2 * s - 3, 12, 6);
      ctx.fillRect(W - 42, 34 + t2 * s - 3, 12, 6);
    }
  }

  _drawTree(ctx, x, y) {
    ctx.fillStyle = 'rgba(0,0,0,.12)'; ctx.beginPath(); ctx.ellipse(x + 3, y + 6, 11, 6, 0, 0, Math.PI * 2); ctx.fill();
    ctx.fillStyle = '#6B3E1A'; ctx.fillRect(x - 3, y - 2, 7, 11);
    ctx.fillStyle = '#2E6B1E'; ctx.beginPath(); ctx.arc(x, y - 14, 13, 0, Math.PI * 2); ctx.fill();
    ctx.fillStyle = '#3A8028'; ctx.beginPath(); ctx.arc(x - 6, y - 10, 9, 0, Math.PI * 2); ctx.fill();
    ctx.beginPath(); ctx.arc(x + 6, y - 10, 9, 0, Math.PI * 2); ctx.fill();
    ctx.fillStyle = '#4E9E38'; ctx.beginPath(); ctx.arc(x, y - 16, 10, 0, Math.PI * 2); ctx.fill();
  }

  _drawFood(ctx, f, t) {
    const bob = Math.sin(t * 2.2 + f.bob) * 2;
    ctx.fillStyle = 'rgba(0,0,0,.14)'; ctx.beginPath(); ctx.ellipse(f.x, f.y + f.r + 1, f.r * 0.8, 3, 0, 0, Math.PI * 2); ctx.fill();

    if (f.golden || f.type === 'golden') {
      ctx.save(); ctx.shadowBlur = 14; ctx.shadowColor = '#FFD166';
      ctx.fillStyle = '#FFD166'; ctx.beginPath(); ctx.arc(f.x, f.y + bob, f.r, 0, Math.PI * 2); ctx.fill();
      ctx.shadowBlur = 0;
      ctx.fillStyle = 'rgba(255,255,255,.5)'; ctx.beginPath(); ctx.arc(f.x - 2, f.y - 2 + bob, f.r * 0.4, 0, Math.PI * 2); ctx.fill();
      ctx.font = 'bold 9px sans-serif'; ctx.textAlign = 'center'; ctx.fillStyle = '#1C1206';
      ctx.fillText('★', f.x, f.y + bob + 4); ctx.textAlign = 'left'; ctx.restore(); return;
    }

    if (f.type === 'apple') {
      ctx.fillStyle = '#D92B1E'; ctx.beginPath(); ctx.arc(f.x, f.y + bob, f.r, 0, Math.PI * 2); ctx.fill();
      ctx.fillStyle = 'rgba(255,255,255,.28)'; ctx.beginPath(); ctx.arc(f.x - 2, f.y - 2 + bob, f.r * 0.4, 0, Math.PI * 2); ctx.fill();
      ctx.strokeStyle = '#4A2C0A'; ctx.lineWidth = 2;
      ctx.beginPath(); ctx.moveTo(f.x, f.y - f.r + bob); ctx.lineTo(f.x + 3, f.y - f.r - 5 + bob); ctx.stroke();
      ctx.fillStyle = '#3A7A14'; ctx.beginPath(); ctx.ellipse(f.x + 3, f.y - f.r - 4 + bob, 4, 2.5, 0.4, 0, Math.PI * 2); ctx.fill();
    } else {
      ctx.fillStyle = '#F4821F'; ctx.beginPath();
      ctx.moveTo(f.x, f.y + f.r + bob); ctx.lineTo(f.x - f.r * 0.8, f.y - f.r + bob); ctx.lineTo(f.x + f.r * 0.8, f.y - f.r + bob);
      ctx.closePath(); ctx.fill();
      ctx.strokeStyle = '#3A7A14'; ctx.lineWidth = 2;
      [[f.x - 3, f.y - f.r, f.x - 7, f.y - f.r - 7], [f.x, f.y - f.r, f.x, f.y - f.r - 9], [f.x + 3, f.y - f.r, f.x + 7, f.y - f.r - 7]].forEach(([x1, y1, x2, y2]) => {
        ctx.beginPath(); ctx.moveTo(x1, y1 + bob); ctx.lineTo(x2, y2 + bob); ctx.stroke();
      });
    }
  }

  _drawFarmer(ctx, f, t) {
    const { x, y, state } = f;
    const flee = state === 'fleeing';
    const grab = state === 'grabPause';
    const blasted = flee && f.blasted;
    ctx.save();
    ctx.fillStyle = 'rgba(0,0,0,.18)'; ctx.beginPath(); ctx.ellipse(x + 2, y + 16, 11, 4, 0, 0, Math.PI * 2); ctx.fill();
    if (grab) { ctx.translate(x, y); ctx.rotate(Math.sin(t * 18) * 0.12); ctx.translate(-x, -y); }
    if (flee) { ctx.translate(x, y); ctx.rotate(blasted ? 0.35 : 0.15); ctx.translate(-x, -y); }
    // Body (overalls) — wider shoulders
    ctx.fillStyle = '#5C7A52'; ctx.beginPath(); ctx.ellipse(x, y + 5, 13, 14, 0, 0, Math.PI * 2); ctx.fill();
    // Shirt
    ctx.fillStyle = '#DEB887'; ctx.fillRect(x - 6, y - 2, 12, 14);
    // Dungaree front
    ctx.fillStyle = '#7A5C14'; ctx.fillRect(x - 4, y + 2, 8, 10);
    // Straps
    ctx.fillStyle = '#4A3A10'; ctx.fillRect(x - 5, y + 2, 2, 10); ctx.fillRect(x + 3, y + 2, 2, 10);
    // Arms
    ctx.fillStyle = '#DEB887';
    ctx.fillRect(x - 18, y, 8, 5); ctx.fillRect(x + 10, y, 8, 5);
    // Hands
    ctx.fillStyle = '#C8936A';
    ctx.beginPath(); ctx.arc(x - 17, y + 2, 3.5, 0, Math.PI * 2); ctx.fill();
    ctx.beginPath(); ctx.arc(x + 17, y + 2, 3.5, 0, Math.PI * 2); ctx.fill();
    // Pitchfork (right hand)
    ctx.strokeStyle = '#6B4226'; ctx.lineWidth = 2;
    ctx.beginPath(); ctx.moveTo(x + 17, y + 2); ctx.lineTo(x + 20, y - 28); ctx.stroke();
    ctx.lineWidth = 1.5;
    [x + 17, x + 20, x + 23].forEach(px => {
      ctx.beginPath(); ctx.moveTo(px, y - 20); ctx.lineTo(px, y - 28); ctx.stroke();
    });
    ctx.beginPath(); ctx.moveTo(x + 15, y - 20); ctx.lineTo(x + 25, y - 20); ctx.stroke();
    // Head
    ctx.fillStyle = '#C8936A'; ctx.beginPath(); ctx.arc(x, y - 10, 11, 0, Math.PI * 2); ctx.fill();
    // Straw hat brim (wider)
    ctx.fillStyle = '#D4A843'; ctx.fillRect(x - 17, y - 21, 34, 5);
    ctx.fillStyle = '#C8982A'; ctx.fillRect(x - 17, y - 21, 34, 2);
    // Straw hat crown
    ctx.fillStyle = '#C49A30'; ctx.fillRect(x - 8, y - 31, 16, 10);
    // Hat band
    ctx.fillStyle = '#8B6914'; ctx.fillRect(x - 8, y - 23, 16, 2);
    // Eyes
    ctx.fillStyle = '#2A1A0A';
    [[x - 4, y - 10], [x + 4, y - 10]].forEach(([ex, ey]) => { ctx.beginPath(); ctx.arc(ex, ey, 2, 0, Math.PI * 2); ctx.fill(); });
    // Baby bubble (chasing) or carried piglet + rope (grabPause/fleeing with catch) or dizzy (blasted)
    if (!flee && !grab) {
      ctx.fillStyle = 'rgba(255,100,180,.85)'; ctx.beginPath(); ctx.arc(x + 11, y - 20, 6, 0, Math.PI * 2); ctx.fill();
      ctx.font = '7px sans-serif'; ctx.textAlign = 'center'; ctx.fillText('👶', x + 11, y - 18); ctx.textAlign = 'left';
    } else if (blasted) {
      // Dizzy stars spinning around head
      for (let i = 0; i < 5; i++) {
        const a = (i / 5) * Math.PI * 2 + t * 4;
        const sx = x + Math.cos(a) * 13, sy = y - 22 + Math.sin(a) * 6;
        ctx.fillStyle = i % 2 === 0 ? '#FFD166' : '#FFF176';
        ctx.font = 'bold 8px sans-serif'; ctx.textAlign = 'center';
        ctx.fillText('★', sx, sy);
      }
      ctx.textAlign = 'left';
    } else if (grab || f.caughtBaby) {
      // Rope from farmer hand to piglet (struggling during grab, carried while fleeing)
      const struggle = grab ? Math.sin(t * 20) * 5 : 0;
      const px = x + 18 + struggle, py = y + 4 - Math.abs(struggle) * 0.5;
      ctx.strokeStyle = '#8B6914'; ctx.lineWidth = 1.5;
      ctx.beginPath(); ctx.moveTo(x + 11, y + 8);
      ctx.bezierCurveTo(x + 14, y + 10, px - 4, py - 2, px, py); ctx.stroke();
      // Small piglet body
      ctx.fillStyle = '#FFB6D6'; ctx.beginPath(); ctx.arc(px, py, 7, 0, Math.PI * 2); ctx.fill();
      ctx.fillStyle = '#FF8BB5'; ctx.beginPath(); ctx.arc(px + 2, py + 2, 4, 0, Math.PI * 2); ctx.fill();
      // Piglet ears
      [[px - 4, py - 5], [px + 4, py - 5]].forEach(([ex, ey]) => {
        ctx.fillStyle = '#FFB6D6'; ctx.beginPath(); ctx.arc(ex, ey, 2.5, 0, Math.PI * 2); ctx.fill();
        ctx.fillStyle = '#E91E8C'; ctx.beginPath(); ctx.arc(ex, ey, 1.5, 0, Math.PI * 2); ctx.fill();
      });
      // Piglet snout
      ctx.fillStyle = '#F06292'; ctx.beginPath(); ctx.ellipse(px, py + 3, 3, 2.5, 0, 0, Math.PI * 2); ctx.fill();
      // Piglet eyes
      ctx.fillStyle = '#3E2723';
      [[px - 2, py - 1], [px + 2, py - 1]].forEach(([ex, ey]) => { ctx.beginPath(); ctx.arc(ex, ey, 1, 0, Math.PI * 2); ctx.fill(); });
    }
    ctx.restore();
  }

  _drawButcher(ctx, b, t) {
    const { x, y } = b;
    const enl = b.state === 'enlightened', flee = b.state === 'fleeing';
    const alpha = enl ? Math.max(0.05, b.wt / 8) : 1;
    ctx.save(); ctx.globalAlpha = alpha;
    ctx.fillStyle = 'rgba(0,0,0,.18)'; ctx.beginPath(); ctx.ellipse(x + 2, y + 16, 11, 4, 0, 0, Math.PI * 2); ctx.fill();
    if (flee) { ctx.translate(x, y); ctx.rotate(0.3); ctx.translate(-x, -y); }
    // Body — wider shoulders for intimidating look
    ctx.fillStyle = enl ? 'rgba(240,230,200,.5)' : flee ? '#5D3A28' : '#3A2820';
    ctx.beginPath(); ctx.ellipse(x, y + 5, 14, 14, 0, 0, Math.PI * 2); ctx.fill();
    if (!enl) {
      // Dark shirt
      ctx.fillStyle = flee ? '#5A3A18' : '#2E1E14'; ctx.fillRect(x - 7, y - 2, 14, 14);
      // White apron
      ctx.fillStyle = flee ? 'rgba(220,210,200,.7)' : 'rgba(240,235,225,.9)';
      ctx.beginPath(); ctx.roundRect(x - 5, y, 10, 14, 2); ctx.fill();
      // Apron string tie at top
      ctx.fillStyle = 'rgba(200,190,180,.8)'; ctx.fillRect(x - 7, y, 3, 2); ctx.fillRect(x + 4, y, 3, 2);
      // Blood splatter on apron (chasing only)
      if (!flee) {
        ctx.fillStyle = 'rgba(160,0,0,.7)';
        [[x - 1, y + 4, 2.5], [x + 3, y + 7, 1.5], [x - 3, y + 10, 2], [x + 1, y + 11, 1]].forEach(([bx, by, br]) => {
          ctx.beginPath(); ctx.arc(bx, by, br, 0, Math.PI * 2); ctx.fill();
        });
      }
      // Arms
      ctx.fillStyle = flee ? '#5A3A18' : '#2E1E14';
      ctx.fillRect(x - 20, y - 1, 9, 5); ctx.fillRect(x + 11, y - 1, 9, 5);
      ctx.fillStyle = '#C8936A';
      ctx.beginPath(); ctx.arc(x - 19, y + 2, 3.5, 0, Math.PI * 2); ctx.fill();
      ctx.beginPath(); ctx.arc(x + 19, y + 2, 3.5, 0, Math.PI * 2); ctx.fill();
    } else {
      ctx.fillStyle = 'rgba(255,255,210,.4)'; ctx.beginPath(); ctx.ellipse(x, y + 5, 14, 14, 0, 0, Math.PI * 2); ctx.fill();
    }
    // Head
    ctx.fillStyle = enl ? '#D4A87A' : flee ? '#C07050' : '#C8936A';
    ctx.beginPath(); ctx.arc(x, y - 10, 11, 0, Math.PI * 2); ctx.fill();
    // Cap / hat
    if (enl) {
      ctx.strokeStyle = `rgba(255,215,100,${b.halo})`; ctx.lineWidth = 3;
      ctx.shadowBlur = 12 * b.halo; ctx.shadowColor = '#FFD166';
      ctx.beginPath(); ctx.ellipse(x, y - 24, 13, 4, 0, 0, Math.PI * 2); ctx.stroke();
      ctx.shadowBlur = 0;
    } else {
      // Butcher cap — wide flat cap
      ctx.fillStyle = flee ? '#5A3A18' : '#1A1008';
      ctx.fillRect(x - 11, y - 22, 22, 7);
      ctx.beginPath(); ctx.roundRect(x - 8, y - 27, 16, 6, 3); ctx.fill();
      // Cap brim
      ctx.fillStyle = flee ? '#4A2A10' : '#0A0806';
      ctx.fillRect(x - 13, y - 17, 26, 3);
    }
    // Eyes
    if (enl) {
      ctx.strokeStyle = '#5D4037'; ctx.lineWidth = 1.5;
      [[x - 4, y - 10], [x + 4, y - 10]].forEach(([ex, ey]) => { ctx.beginPath(); ctx.arc(ex, ey, 2, Math.PI, Math.PI * 2); ctx.stroke(); });
    } else if (flee) {
      ctx.fillStyle = '#FFF'; [[x - 4, y - 10], [x + 4, y - 10]].forEach(([ex, ey]) => { ctx.beginPath(); ctx.arc(ex, ey, 3, 0, Math.PI * 2); ctx.fill(); });
      ctx.fillStyle = '#1A0A00'; [[x - 4, y - 10], [x + 4, y - 10]].forEach(([ex, ey]) => { ctx.beginPath(); ctx.arc(ex, ey, 1.5, 0, Math.PI * 2); ctx.fill(); });
      ctx.fillStyle = '#5D1A00'; ctx.beginPath(); ctx.ellipse(x, y - 5, 4, 3, 0, 0, Math.PI * 2); ctx.fill();
    } else {
      // Chasing: glowing red eyes
      ctx.fillStyle = '#1A0A00'; [[x - 4, y - 10], [x + 4, y - 10]].forEach(([ex, ey]) => { ctx.beginPath(); ctx.arc(ex, ey, 2.5, 0, Math.PI * 2); ctx.fill(); });
      ctx.fillStyle = '#EE1100'; [[x - 4, y - 10], [x + 4, y - 10]].forEach(([ex, ey]) => { ctx.beginPath(); ctx.arc(ex, ey, 1.3, 0, Math.PI * 2); ctx.fill(); });
      // Furrowed brow lines
      ctx.strokeStyle = '#3E2723'; ctx.lineWidth = 2;
      ctx.beginPath(); ctx.moveTo(x - 7, y - 14); ctx.lineTo(x - 2, y - 12); ctx.stroke();
      ctx.beginPath(); ctx.moveTo(x + 7, y - 14); ctx.lineTo(x + 2, y - 12); ctx.stroke();
    }
    ctx.restore();
    if (b.state === 'chasing') this._drawWeapon(ctx, b);
    else if (enl && b.dropT < 1) {
      ctx.save(); ctx.globalAlpha = (1 - b.dropT) * alpha;
      const wx = b.x + 13, wy = b.y + 5 + b.dropT * 20;
      ctx.fillStyle = '#B0BEC5'; ctx.fillRect(wx, wy - 10, 10, 8);
      ctx.fillStyle = '#6D4C41'; ctx.fillRect(wx - 1, wy - 2, 6, 4);
      ctx.restore();
    }
  }

  _drawWeapon(ctx, b) {
    const tier = this.age < 2 ? 0 : this.age < 7 ? 1 : this.age < 13 ? 2 : 3;
    const swing = Math.sin(b.wt * 5) * 0.4 * (b.state === 'fleeing' ? 2 : 1);
    ctx.save(); ctx.translate(b.x + 13, b.y - 3); ctx.rotate(swing);
    if (tier === 0) {
      ctx.fillStyle = '#E0E0E0'; ctx.fillRect(1, -16, 3, 16);
      ctx.fillStyle = '#6D4C41'; ctx.fillRect(-1, 0, 6, 5);
      ctx.fillStyle = 'rgba(255,255,255,.7)'; ctx.beginPath(); ctx.ellipse(2.5, -10, 1, 4, 0.3, 0, Math.PI * 2); ctx.fill();
    } else if (tier === 1) {
      ctx.fillStyle = '#B0BEC5'; ctx.fillRect(0, -17, 15, 13);
      ctx.fillStyle = 'rgba(180,0,0,.35)'; ctx.fillRect(3, -17, 12, 13);
      ctx.fillStyle = '#6D4C41'; ctx.fillRect(-1, -4, 9, 6);
    } else if (tier === 2) {
      ctx.fillStyle = '#8D6E63'; ctx.fillRect(4, -20, 4, 22);
      ctx.fillStyle = '#90A4AE';
      ctx.beginPath(); ctx.moveTo(4, -20); ctx.bezierCurveTo(20, -24, 22, -10, 18, -4); ctx.lineTo(4, -4); ctx.closePath(); ctx.fill();
    } else {
      ctx.strokeStyle = '#78909C'; ctx.lineWidth = 2;
      for (let i = 0; i < 4; i++) { ctx.beginPath(); ctx.arc(5, i * 5 - 5, 2, 0, Math.PI * 2); ctx.fill(); }
      ctx.save(); ctx.translate(5, 15); ctx.rotate(Math.sin(b.wt * 7) * 0.6);
      ctx.strokeStyle = '#90A4AE'; ctx.lineWidth = 3;
      ctx.beginPath(); ctx.arc(0, 0, 8, Math.PI * 0.8, Math.PI * 1.9); ctx.stroke();
      ctx.restore();
    }
    ctx.restore();
  }

  _drawPig(ctx, x, y, t) {
    const nv = this.phase === 'nirvana';
    const ny = nv ? y - this.nirvanaTick * 16 : y;
    if (nv) { ctx.save(); ctx.shadowBlur = 28 + Math.sin(t * 3) * 8; ctx.shadowColor = '#FFD166'; }
    ctx.fillStyle = 'rgba(0,0,0,.14)'; ctx.beginPath(); ctx.ellipse(x, y + this.player.r + 2, this.player.r * 0.9, 4, 0, 0, Math.PI * 2); ctx.fill();
    const bc = nv ? '#FFD166' : '#FFB6D6';
    const sc = nv ? '#F4A800' : '#FF8BB5';
    ctx.fillStyle = bc; ctx.beginPath(); ctx.arc(x, ny, this.player.r, 0, Math.PI * 2); ctx.fill();
    ctx.fillStyle = sc; ctx.beginPath(); ctx.arc(x + 3, ny + 3, this.player.r * 0.55, 0, Math.PI * 2); ctx.fill();
    if (nv) {
      for (let i = 0; i < 8; i++) {
        const a = i / 8 * Math.PI * 2 + t;
        ctx.fillStyle = `rgba(255,200,80,${0.5 + Math.sin(t * 3 + i) * 0.3})`;
        ctx.beginPath(); ctx.arc(x + Math.cos(a) * 25, ny + Math.sin(a) * 25, 3.5, 0, Math.PI * 2); ctx.fill();
      }
    }
    [[x - 10, ny - 11], [x + 10, ny - 11]].forEach(([ex, ey]) => {
      ctx.fillStyle = sc; ctx.beginPath(); ctx.arc(ex, ey, 5, 0, Math.PI * 2); ctx.fill();
      ctx.fillStyle = nv ? '#C07000' : '#E91E8C'; ctx.beginPath(); ctx.arc(ex, ey, 3, 0, Math.PI * 2); ctx.fill();
    });
    ctx.fillStyle = nv ? '#E8A000' : '#F06292'; ctx.beginPath(); ctx.ellipse(x, ny + 5, 7, 5.5, 0, 0, Math.PI * 2); ctx.fill();
    ctx.fillStyle = nv ? '#C07000' : '#AD1457';
    [[x - 2.5, ny + 6], [x + 2.5, ny + 6]].forEach(([nx2, ny2]) => { ctx.beginPath(); ctx.arc(nx2, ny2, 1.5, 0, Math.PI * 2); ctx.fill(); });
    ctx.fillStyle = '#3E2723';
    [[x - 5, ny - 2], [x + 5, ny - 2]].forEach(([ex, ey]) => { ctx.beginPath(); ctx.arc(ex, ey, 2.2, 0, Math.PI * 2); ctx.fill(); });
    ctx.fillStyle = '#fff';
    [[x - 4.2, ny - 2.9], [x + 5.8, ny - 2.9]].forEach(([ex, ey]) => { ctx.beginPath(); ctx.arc(ex, ey, 0.8, 0, Math.PI * 2); ctx.fill(); });
    if (nv) ctx.restore();
  }

  _drawVisitor(ctx, v, t) {
    if (!v) return;
    const { x, y, state, timer, maxTimer, ev } = v;
    const alpha = state === 'leaving' ? Math.max(0, 1 - (v.leaveT || 0) / 1.2) : 1;
    if (alpha <= 0) return;
    ctx.save(); ctx.globalAlpha = alpha;
    ctx.fillStyle = 'rgba(0,0,0,.2)'; ctx.beginPath(); ctx.ellipse(x + 2, y + 16, 10, 4, 0, 0, Math.PI * 2); ctx.fill();
    const cols = { 'child-bond': '#60A5FA', 'photographer': '#F472B6', 'scientist': '#A78BFA', 'journalist': '#FCD34D', 'chef': '#86EFAC', 'tech-founder': '#67E8F9', 'lawyer': '#C4B5FD', 'sanctuary-founder': '#86EFAC', 'author': '#FCA5A5', 'politician': '#60A5FA', 'butcher-redemption': '#EF4444', 'news-crew': '#FCD34D' };
    const col = cols[ev.id] || '#FFF8E7';
    ctx.fillStyle = col; ctx.beginPath(); ctx.ellipse(x, y + 5, 10, 13, 0, 0, Math.PI * 2); ctx.fill();
    ctx.fillStyle = 'rgba(0,0,0,.2)'; ctx.fillRect(x - 5, y - 2, 10, 2); ctx.fillRect(x - 5, y + 4, 10, 2);
    ctx.fillStyle = '#C8936A'; ctx.beginPath(); ctx.arc(x, y - 10, 10, 0, Math.PI * 2); ctx.fill();
    ctx.fillStyle = '#1A0A00';
    [[x - 3.5, y - 11], [x + 3.5, y - 11]].forEach(([ex, ey]) => { ctx.beginPath(); ctx.arc(ex, ey, 1.8, 0, Math.PI * 2); ctx.fill(); });
    ctx.strokeStyle = '#5D1A00'; ctx.lineWidth = 1.5;
    ctx.beginPath(); ctx.arc(x, y - 7, 3, 0.1, Math.PI - 0.1); ctx.stroke();
    // Label
    ctx.fillStyle = 'rgba(0,0,0,.72)'; ctx.beginPath(); ctx.roundRect(x - 32, y - 32, 64, 14, 4); ctx.fill();
    ctx.fillStyle = '#FFF8E7'; ctx.font = 'bold 8px Nunito,sans-serif'; ctx.textAlign = 'center';
    ctx.fillText(ev.label, x, y - 21); ctx.textAlign = 'left';
    // Timer ring
    if (state === 'waiting' && ev.action !== 'alive') {
      const frac = timer / (maxTimer || 15);
      ctx.strokeStyle = 'rgba(255,209,102,.25)'; ctx.lineWidth = 2.5;
      ctx.beginPath(); ctx.arc(x, y, 22, 0, Math.PI * 2); ctx.stroke();
      ctx.strokeStyle = '#FFD166'; ctx.lineWidth = 2.5;
      ctx.beginPath(); ctx.arc(x, y, 22, -Math.PI / 2, -Math.PI / 2 + frac * Math.PI * 2); ctx.stroke();
    }
    // Approach hold progress
    if (state === 'waiting' && (ev.action === 'approach' || ev.action === 'approach_butcher') && v.holdTimer > 0) {
      const frac = Math.min(1, v.holdTimer / (ev.approachSecs || 3));
      ctx.strokeStyle = '#34D399'; ctx.lineWidth = 3;
      ctx.beginPath(); ctx.arc(x, y, 22, -Math.PI / 2, -Math.PI / 2 + frac * Math.PI * 2); ctx.stroke();
    }
    // Survive timer
    if (state === 'waiting' && ev.action === 'survive' && v.surviveTimer > 0) {
      const frac = Math.min(1, v.surviveTimer / (ev.surviveSecs || 15));
      ctx.strokeStyle = 'rgba(167,139,250,.3)'; ctx.lineWidth = 3;
      ctx.beginPath(); ctx.arc(x, y, 22, -Math.PI / 2, -Math.PI / 2 + Math.PI * 2); ctx.stroke();
      ctx.strokeStyle = '#A78BFA'; ctx.lineWidth = 3;
      ctx.beginPath(); ctx.arc(x, y, 22, -Math.PI / 2, -Math.PI / 2 + frac * Math.PI * 2); ctx.stroke();
    }
    ctx.restore();
  }

  _drawSeqOrbs(ctx, t) {
    this.seqOrbs.forEach((o, i) => {
      if (o.collected) return;
      const bob = Math.sin(t * 3 + i) * 4;
      const col = ['#FFD166', '#34D399', '#A78BFA'][i];
      ctx.save(); ctx.shadowBlur = 12; ctx.shadowColor = col;
      ctx.fillStyle = col; ctx.beginPath(); ctx.arc(o.x, o.y + bob, o.r, 0, Math.PI * 2); ctx.fill();
      ctx.shadowBlur = 0;
      ctx.fillStyle = '#1C1206'; ctx.font = 'bold 11px Nunito,sans-serif';
      ctx.textAlign = 'center'; ctx.fillText(o.step, o.x, o.y + bob + 4); ctx.textAlign = 'left';
      ctx.restore();
    });
  }

  _drawTakenBabies(ctx, t) {
    if (this.takenBabies.length === 0) return;
    this.takenBabies.forEach((b, i) => {
      const cx = 56 + i * 42, cy = 56;
      const frac = b.timer / b.maxTimer;
      const alarm = frac < 0.25;
      ctx.save();

      // Card background
      ctx.fillStyle = alarm ? 'rgba(80,0,0,.65)' : 'rgba(0,0,0,.52)';
      ctx.beginPath(); ctx.roundRect(cx - 17, cy - 17, 34, 34, 7); ctx.fill();

      // Timer ring track
      ctx.strokeStyle = 'rgba(255,100,157,.22)'; ctx.lineWidth = 3;
      ctx.beginPath(); ctx.arc(cx, cy, 15, 0, Math.PI * 2); ctx.stroke();
      // Timer ring fill
      ctx.strokeStyle = alarm ? '#EF4444' : '#FF69B4'; ctx.lineWidth = 3;
      ctx.beginPath(); ctx.arc(cx, cy, 15, -Math.PI / 2, -Math.PI / 2 + frac * Math.PI * 2); ctx.stroke();

      // Pig face — head
      ctx.fillStyle = '#FFB6D6'; ctx.beginPath(); ctx.arc(cx, cy, 9, 0, Math.PI * 2); ctx.fill();
      // Cheek highlight
      ctx.fillStyle = '#FF8BB5'; ctx.beginPath(); ctx.arc(cx + 2, cy + 2, 4.5, 0, Math.PI * 2); ctx.fill();
      // Ears
      [[cx - 5, cy - 7], [cx + 5, cy - 7]].forEach(([ex, ey]) => {
        ctx.fillStyle = '#FFB6D6'; ctx.beginPath(); ctx.arc(ex, ey, 3.5, 0, Math.PI * 2); ctx.fill();
        ctx.fillStyle = '#E91E8C'; ctx.beginPath(); ctx.arc(ex, ey, 2, 0, Math.PI * 2); ctx.fill();
      });
      // Snout
      ctx.fillStyle = '#F06292'; ctx.beginPath(); ctx.ellipse(cx, cy + 3, 4.5, 3.5, 0, 0, Math.PI * 2); ctx.fill();
      ctx.fillStyle = '#AD1457';
      [[cx - 1.5, cy + 3.5], [cx + 1.5, cy + 3.5]].forEach(([nx, ny]) => { ctx.beginPath(); ctx.arc(nx, ny, 1, 0, Math.PI * 2); ctx.fill(); });
      // Eyes — worried when alarm
      ctx.fillStyle = '#3E2723';
      [[cx - 3, cy - 2], [cx + 3, cy - 2]].forEach(([ex, ey]) => { ctx.beginPath(); ctx.arc(ex, ey, 1.5, 0, Math.PI * 2); ctx.fill(); });
      if (alarm) {
        // Furrowed brow lines
        ctx.strokeStyle = '#3E2723'; ctx.lineWidth = 1;
        ctx.beginPath(); ctx.moveTo(cx - 5, cy - 5); ctx.lineTo(cx - 2, cy - 4); ctx.stroke();
        ctx.beginPath(); ctx.moveTo(cx + 5, cy - 5); ctx.lineTo(cx + 2, cy - 4); ctx.stroke();
      }

      // Pulse ring when critical
      if (alarm) {
        const pulse = 0.4 + Math.sin(t * 12) * 0.4;
        ctx.globalAlpha = pulse; ctx.strokeStyle = '#EF4444'; ctx.lineWidth = 2;
        ctx.beginPath(); ctx.arc(cx, cy, 19, 0, Math.PI * 2); ctx.stroke();
        ctx.globalAlpha = 1;
      }

      ctx.restore();
    });
  }

  _drawFlash(ctx) {
    if (this.sp.flashA <= 0) return;
    const g = ctx.createRadialGradient(this.player.x, this.player.y, 0, this.player.x, this.player.y, this.sp.flashR);
    g.addColorStop(0, `rgba(255,240,120,${this.sp.flashA * 0.6})`);
    g.addColorStop(0.5, `rgba(255,200,50,${this.sp.flashA * 0.3})`);
    g.addColorStop(1, 'rgba(255,150,0,0)');
    ctx.save();
    ctx.fillStyle = g; ctx.beginPath(); ctx.arc(this.player.x, this.player.y, this.sp.flashR, 0, Math.PI * 2); ctx.fill();
    ctx.strokeStyle = `rgba(255,220,80,${this.sp.flashA})`; ctx.lineWidth = 3;
    ctx.beginPath(); ctx.arc(this.player.x, this.player.y, this.sp.flashR, 0, Math.PI * 2); ctx.stroke();
    ctx.restore();
  }

  // ─── DOM bindings (called once in create) ────────────────────────────────

  _bindDOM() {
    // Expose methods for HTML onclick attributes
    window.hhScene = this;
    window.setDiff     = (d) => this.setDiff(d);
    window.showJournal = () => this.showJournal();
    window.reincarnate = () => this.reincarnate();
    window.resetProgress = () => this.resetProgress();
  }
}
