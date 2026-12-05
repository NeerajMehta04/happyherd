export const W = 480;
export const H = 480;
export const FM = 44; // fence margin

export const BABY_DEATH_HP_LOSS = 15;
export const BABY_DEATH_HAPPY_LOSS = 10;
export const MIN_MAX_HEALTH = 30;
export const MIN_MAX_HAPPINESS = 20;
export const BABY_TIMER_SECS = 90;
export const FARMER_SPAWN_MIN_AGE = 0.25;
export const FARMER_SPAWN_MAX_AGE = 5;

export const DAY_LEN = 30;
export const YEAR_DAYS = 1;

export const DIFF = {
  easy:   { spdMult: 0.5, cd: 8,  respawn: 20, maxDmg: 8,  maxFarmers: 1, foodInit: 7, foodLo: 4, foodHi: 6, raidChance: 0.12 },
  medium: { spdMult: 0.5, cd: 15, respawn: 12, maxDmg: 15, maxFarmers: 2, foodInit: 5, foodLo: 3, foodHi: 5, raidChance: 0.25 },
  hard:   { spdMult: 0.5, cd: 22, respawn: 7,  maxDmg: 22, maxFarmers: 3, foodInit: 4, foodLo: 2, foodHi: 4, raidChance: 0.45 },
};

export const TREES = [
  {x:28,y:28},{x:452,y:28},{x:28,y:452},{x:452,y:452},
  {x:240,y:24},{x:24,y:240},{x:456,y:240},{x:240,y:456},
  {x:120,y:24},{x:360,y:24},{x:24,y:120},{x:456,y:120},
  {x:24,y:360},{x:456,y:360},{x:120,y:456},{x:360,y:456},
];
