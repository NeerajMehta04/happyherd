export function loadProgress() {
  try {
    return {
      freedPigs:       JSON.parse(localStorage.getItem('hh_freed') || '[]'),
      triggeredEvents: new Set(JSON.parse(localStorage.getItem('hh_trig') || '[]')),
      livesLived:      parseInt(localStorage.getItem('hh_lives') || '0'),
    };
  } catch {
    return { freedPigs: [], triggeredEvents: new Set(), livesLived: 0 };
  }
}

export function saveProgress({ freedPigs, triggeredEvents, livesLived }) {
  localStorage.setItem('hh_freed', JSON.stringify(freedPigs));
  localStorage.setItem('hh_trig',  JSON.stringify([...triggeredEvents]));
  localStorage.setItem('hh_lives', livesLived);
}

export function clearProgress() {
  localStorage.removeItem('hh_freed');
  localStorage.removeItem('hh_trig');
  localStorage.removeItem('hh_lives');
}
