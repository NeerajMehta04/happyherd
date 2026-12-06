export const ALL_PIGS = [
  // Original 12 — freed via the original quests
  { name: 'Bella',       story: "A child's bond began a lifetime of advocacy",                     event: 'child-bond' },
  { name: 'Oink',        story: 'A viral photo reached millions of hearts',                        event: 'photographer' },
  { name: 'Milo',        story: 'A cognition paper changed how science saw pigs',                  event: 'scientist' },
  { name: 'Rosie',       story: 'Hidden-camera footage exposed factory conditions',                event: 'journalist' },
  { name: 'Clover',      story: "A chef's plant-based menu changed 10,000 meals",                 event: 'chef' },
  { name: 'Pip',         story: 'Lab-grown meat startup launched after witnessing survival',       event: 'tech-founder' },
  { name: 'Sage',        story: 'Animal personhood lawsuit filed and won',                         event: 'lawyer' },
  { name: 'Fern',        story: "A sanctuary opened after one pig's story moved a nation",        event: 'sanctuary-founder' },
  { name: 'Bramble',     story: 'Millions of children grew up knowing pigs have feelings',        event: 'author' },
  { name: 'Acorn',       story: 'A national welfare law passed — first of its kind',              event: 'politician' },
  { name: 'Storm',       story: "A butcher who'd seen thousands — this one had a story",         event: 'butcher-redemption' },
  { name: 'Nova',        story: 'An international treaty signed as the world watched',            event: 'news-crew' },
  // 8 new pigs — freed via new quests
  { name: 'Maya',        story: 'Undercover footage from a farrowing crate changed everything',   event: 'investigator' },
  { name: 'Hazel',       story: "A vet's refusal to dock tails sparked an industry debate",       event: 'kind-vet' },
  { name: 'River',       story: 'A documentary seen by 50 million revealed pigs feel grief',      event: 'filmmaker' },
  { name: 'Cedar',       story: "A whistleblower's testimony led to the first criminal farm case", event: 'whistleblower' },
  { name: 'Willow',      story: 'A generation grew up learning pigs score higher than dogs in IQ tests', event: 'schoolteacher' },
  { name: 'Ash',         story: 'An environmental lawsuit shut down the state\'s largest hog farm', event: 'env-lawyer' },
  { name: 'Pearl',       story: 'The ballot measure passed — gestation crates banned statewide',  event: 'ballot-organizer' },
  { name: 'Bruno',       story: 'A retailer pledge to go crate-free shifted 10 million purchases', event: 'corp-ethics' },
];

export const EVENT_POOL = [
  // ── Original events (ages 0.5 – 3) ──────────────────────────────────────
  { id: 'child-bond',       age: 0.5, label: 'A child',               hint: '💕 Walk close — stay near them for 3 seconds!',          action: 'approach',        approachSecs: 3 },
  { id: 'photographer',     age: 1,   label: 'A photographer',         hint: '📸 Eat food while nearby!',                              action: 'eat_near' },
  { id: 'investigator',     age: 2,   label: 'An investigator',        hint: '🎥 Use Oink Blast while they film the cruelty!',         action: 'blast' },
  { id: 'scientist',        age: 3,   label: 'A scientist',            hint: '🔬 Collect the 3 glowing orbs in order!',                action: 'sequence' },

  // ── Mid-game events (ages 4 – 10) ────────────────────────────────────────
  { id: 'journalist',       age: 4,   label: 'A journalist',           hint: '📰 Use Oink Blast near them — make the front page!',    action: 'blast' },
  { id: 'kind-vet',         age: 5,   label: 'A caring vet',           hint: '🩺 Walk close and stay near them for 4 seconds!',        action: 'approach',        approachSecs: 4 },
  { id: 'chef',             age: 6,   label: 'A plant-based chef',     hint: '🌿 Eat the golden food near the chef!',                  action: 'eat_golden' },
  { id: 'filmmaker',        age: 7,   label: 'A documentary filmmaker',hint: '🎬 Collect the 3 glowing orbs for your close-up!',       action: 'sequence' },
  { id: 'tech-founder',     age: 8,   label: 'A tech founder',         hint: '💡 Get hit by a hunter while they watch!',               action: 'survive_attack' },
  { id: 'whistleblower',    age: 9,   label: 'A whistleblower',        hint: '📢 Survive 15 seconds — they need solid evidence!',      action: 'survive',         surviveSecs: 15 },
  { id: 'schoolteacher',    age: 10,  label: 'A school teacher',       hint: '🎓 Press all 4 direction keys while nearby — perform!',  action: 'spin' },

  // ── Late-game events (ages 11 – 19) ──────────────────────────────────────
  { id: 'lawyer',           age: 11,  label: 'A lawyer',               hint: '⚖️ Avoid hunters for 15 seconds!',                      action: 'survive',         surviveSecs: 15 },
  { id: 'ballot-organizer', age: 12,  label: 'A ballot organizer',     hint: '🗳️ Get hit by a hunter while they witness the fight!',   action: 'survive_attack' },
  { id: 'sanctuary-founder',age: 13,  label: 'A sanctuary founder',    hint: '🌸 Walk close — stay near them for 3 seconds!',          action: 'approach',        approachSecs: 3 },
  { id: 'env-lawyer',       age: 14,  label: 'An env. lawyer',         hint: '🌊 Avoid hunters for 20 seconds while the case builds!', action: 'survive',         surviveSecs: 20 },
  { id: 'author',           age: 15,  label: "A children's author",    hint: '🎵 Press all 4 direction keys while nearby!',            action: 'spin' },
  { id: 'corp-ethics',      age: 16,  label: 'A corporate exec',       hint: '💼 Walk close and stay near them for 3 seconds!',        action: 'approach',        approachSecs: 3, minLives: 1 },
  { id: 'politician',       age: 17,  label: 'A politician',           hint: '🏛️ Avoid hunters for 20 seconds!',                      action: 'survive',         surviveSecs: 20 },
  { id: 'butcher-redemption',age: 18, label: 'The butcher (hesitating)',hint: '🤝 Walk toward them slowly — no Oink Blast!',           action: 'approach_butcher',approachSecs: 3, minLives: 2 },
  { id: 'news-crew',        age: 19,  label: 'A global news crew',     hint: '📡 Simply be alive — survival IS the story!',           action: 'alive' },
];
