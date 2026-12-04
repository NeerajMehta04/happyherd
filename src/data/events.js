export const ALL_PIGS = [
  { name: 'Bella',   story: "A child's bond began a lifetime of advocacy",          event: 'child-bond' },
  { name: 'Oink',    story: 'A viral photo reached millions of hearts',              event: 'photographer' },
  { name: 'Milo',    story: 'A cognition paper changed how science saw pigs',        event: 'scientist' },
  { name: 'Rosie',   story: 'Hidden-camera footage exposed factory conditions',      event: 'journalist' },
  { name: 'Clover',  story: "A chef's plant-based menu changed 10,000 meals",        event: 'chef' },
  { name: 'Pip',     story: 'Lab-grown meat startup launched after witnessing survival', event: 'tech-founder' },
  { name: 'Sage',    story: 'Animal personhood lawsuit filed and won',               event: 'lawyer' },
  { name: 'Fern',    story: "A sanctuary opened after one pig's story moved a nation", event: 'sanctuary-founder' },
  { name: 'Bramble', story: 'Millions of children grew up knowing pigs have feelings', event: 'author' },
  { name: 'Acorn',   story: 'A national welfare law passed — first of its kind',     event: 'politician' },
  { name: 'Storm',   story: "A butcher who'd seen thousands — this one had a story", event: 'butcher-redemption' },
  { name: 'Nova',    story: 'An international treaty signed as the world watched',   event: 'news-crew' },
];

export const EVENT_POOL = [
  { id: 'child-bond',         age: 0.5, label: 'A child',                   hint: '💕 Walk close — stay near them for 3 seconds!',          action: 'approach',        approachSecs: 3  },
  { id: 'photographer',       age: 1,   label: 'A photographer',             hint: '📸 Eat food while nearby!',                              action: 'eat_near'                           },
  { id: 'scientist',          age: 2,   label: 'A scientist',                hint: '🔬 Collect the 3 glowing orbs in order!',                action: 'sequence'                           },
  { id: 'journalist',         age: 3,   label: 'A journalist',               hint: '📰 Use Oink Blast near them!',                           action: 'blast'                              },
  { id: 'chef',               age: 5,   label: 'A chef',                     hint: '🌿 Eat the golden food near the chef!',                  action: 'eat_golden'                         },
  { id: 'tech-founder',       age: 7,   label: 'A tech founder',             hint: '💪 Get hit by a hunter while they watch!',               action: 'survive_attack'                     },
  { id: 'lawyer',             age: 9,   label: 'A lawyer',                   hint: '⚖️ Avoid hunters for 15 seconds!',                       action: 'survive',         surviveSecs: 15  },
  { id: 'sanctuary-founder',  age: 11,  label: 'A sanctuary founder',        hint: '🌸 Walk close — stay near them for 3 seconds!',          action: 'approach',        approachSecs: 3  },
  { id: 'author',             age: 13,  label: "A children's author",        hint: '🎵 Press all 4 direction keys while nearby!',             action: 'spin'                               },
  { id: 'politician',         age: 15,  label: 'A politician',               hint: '🏛️ Avoid hunters for 20 seconds!',                       action: 'survive',         surviveSecs: 20  },
  { id: 'butcher-redemption', age: 17,  label: 'The butcher (hesitating)',   hint: '🤝 Walk toward them slowly — no Oink Blast!',            action: 'approach_butcher', approachSecs: 3, minLives: 2 },
  { id: 'news-crew',          age: 19,  label: 'A global news crew',         hint: '📡 Simply be alive — survival IS the story!',            action: 'alive'                              },
];
