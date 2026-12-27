// Keeps the game on the device, so it opens from its icon without internet and loads fast after the first time.
const CACHE = "happy-herd";

// The page has already been loaded once when this starts, so fetch it again to have it without internet too.
const PAGE = ["./", "launch-logo.png", "launch-pig.png", "manifest.json"];

self.addEventListener("install", event => {
  self.skipWaiting();
  event.waitUntil(caches.open(CACHE).then(cache => cache.addAll(PAGE)).catch(() => {}));
});
self.addEventListener("activate", event => event.waitUntil(self.clients.claim()));

self.addEventListener("fetch", event => {
  const url = new URL(event.request.url);
  if (event.request.method !== "GET" || url.origin !== self.location.origin) return;
  event.respondWith(url.searchParams.has("v") ? kept(event.request, url) : fresh(event.request));
});

// The big files of one build (?v=...) never change: take them from the device, and drop those of the build before.
async function kept(request, url) {
  const cache = await caches.open(CACHE), have = await cache.match(request);
  if (have) return have;
  const answer = await fetch(request);
  if (answer.status === 200) {
    const copy = answer.clone();
    // Not waited for: the game may start while the copy is being stored. A full device only means no copy.
    cache.put(request, copy).then(async () => {
      for (const old of await cache.keys()) {
        const other = new URL(old.url);
        if (other.pathname === url.pathname && other.search !== url.search) await cache.delete(old);
      }
    }).catch(() => {});
  }
  return answer;
}

// The page itself: the newest one, or the one on the device when there is no internet (or hardly any).
async function fresh(request) {
  const cache = await caches.open(CACHE), have = await cache.match(request, { ignoreSearch: true });
  const newest = fetch(request.url, { cache: "no-cache", credentials: "same-origin" }).then(answer => {
    if (answer.status === 200) cache.put(request, answer.clone()).catch(() => {});
    return answer;
  });
  if (!have) return newest;
  const late = new Promise(resolve => setTimeout(() => resolve(have), 4000));
  return Promise.race([newest.catch(() => have), late]);
}
