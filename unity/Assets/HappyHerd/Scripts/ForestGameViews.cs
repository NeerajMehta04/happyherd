using System.Collections.Generic;
using UnityEngine;

namespace HappyHerd
{
    /// <summary>Draws the Forest's games: the lost piglet, the murky water and its bottles, the scientist's stones and the author's heart.</summary>
    public partial class QuestGameViews
    {
        SpriteRenderer piglet, pigletShadow, pigletRing, pencil, heart;
        readonly SpriteRenderer[] stones = new SpriteRenderer[4], stoneLights = new SpriteRenderer[4], stoneSigns = new SpriteRenderer[4];
        readonly List<SpriteRenderer> murk = new List<SpriteRenderer>(), ink = new List<SpriteRenderer>();
        SpriteRenderer stoneSure, bottle;
        Sprite soft, pigletSprite;
        float pigletStep, stoneShown;
        Vector2 bottleFrom;
        float bottleAt = -10f;
        int bottles;
        Visitor sampled;

        /// <summary>The colours of the four stones; each has a sign of its own too.</summary>
        public static readonly string[] StoneColours = { "#F2564B", "#3E9BE6", "#F5B301", "#3DBB6A" };

        void ClearForest()
        {
            foreach (var r in new[] { piglet, pigletShadow, pigletRing, pencil, heart, stoneSure, bottle }) if (r != null) r.enabled = false;
            foreach (var set in new[] { stones, stoneLights, stoneSigns }) foreach (var r in set) if (r != null) r.enabled = false;
            foreach (var r in murk) r.enabled = false;
            foreach (var r in ink) r.enabled = false;
        }

        /// <summary>A soft round light, <paramref name="wide"/> field pixels across.</summary>
        void PutSoft(SpriteRenderer r, Vector2 at, float wide, float high, Color colour)
        {
            r.color = colour;
            Put(r, at);
            var size = r.sprite.bounds.size;
            r.transform.localScale = new Vector3(wide / HappyHerdGame.PixelsPerUnit / size.x, high / HappyHerdGame.PixelsPerUnit / size.y, 1f);
        }

        void SyncForestGame(HerdSim sim, Visitor v)
        {
            if (soft == null) soft = UiKit.Glow;
            if (v.quest.action == QuestAction.Guide) SyncPiglet(sim);
            else if (v.quest.action == QuestAction.Samples) SyncSamples(sim, v);
            else if (v.quest.action == QuestAction.Lights) SyncStones(sim, v);
            else SyncDrawing(sim, v);
        }

        void SyncPiglet(HerdSim sim)
        {
            var p = sim.Piglet;
            if (p == null) return;
            float ppu = HappyHerdGame.PixelsPerUnit, time = Time.time;
            if (pigletSprite == null) pigletSprite = CharacterArt.Load("piglet", 27f, 9f) ?? PlaceholderArt.Piglet(ppu);
            Once(ref pigletShadow, "Piglet Shadow", PlaceholderArt.Shadow(10, 4, ppu), 8);
            Once(ref piglet, "Lost Piglet", pigletSprite, 28);
            bool runs = p.run.magnitude > 8f;
            pigletStep = runs ? pigletStep + Time.deltaTime * p.run.magnitude * 0.2f : 0f;
            // Little hops as she runs, a tremble when she is scared, looking about when she is lost.
            float hop = runs ? Mathf.Abs(Mathf.Sin(pigletStep)) * 4f : p.found || p.scared ? 0f : Mathf.Max(0f, Mathf.Sin(time * 5f)) * 3f;
            var at = p.position + new Vector2(p.scared ? Mathf.Sin(time * 55f) * 0.9f : 0f, 0f);
            Put(pigletShadow, p.position + new Vector2(0f, 9f));
            Put(piglet, at - new Vector2(0f, hop));
            float crouch = p.scared ? 0.86f : 1f;
            piglet.transform.localScale = new Vector3((2f - crouch) * (1f - hop * 0.008f), crouch * (1f + hop * 0.012f), 1f);
            // The picture looks left.
            if (Mathf.Abs(p.run.x) > 8f) piglet.flipX = p.run.x > 0f;
            else if (!runs) piglet.flipX = sim.PlayerPosition.x > p.position.x;
            piglet.transform.rotation = Quaternion.Euler(0f, 0f, runs ? (piglet.flipX ? -1f : 1f) * 4f * Mathf.Cos(pigletStep) : 0f);
            if (p.found && !p.left) return;
            // Where she waits: a gold ring that calls.
            Once(ref pigletRing, "Piglet Ring", QuestGameArt.CueRing(), 7);
            float t = time * 0.8f % 1f;
            pigletRing.color = new Color(Gold.r, Gold.g, Gold.b, 1f - t);
            Put(pigletRing, p.position + new Vector2(0f, 4f), 0.35f + t * 0.5f);
        }

        void SyncSamples(HerdSim sim, Visitor v)
        {
            if (v != sampled) { sampled = v; bottles = 0; bottleAt = -10f; }
            int used = 0;
            float time = Time.time;
            for (int i = 0; i < sim.Marks.Count; i++)
            {
                var mark = sim.Marks[i];
                var at = mark.position;
                if (mark.done)
                {
                    if (bottles < v.count && i == LastDone(sim)) { bottles = v.count; bottleFrom = at; bottleAt = time; }
                    continue;
                }
                // It thins out at the river's ends and where it runs under the log.
                float alpha = Mathf.Clamp01((at.x - sim.RiverEnds.x) / 26f) * Mathf.Clamp01((sim.RiverEnds.y - at.x) / 26f) * (sim.UnderTheLog(at) ? 0f : 1f);
                if (!sim.UnderTheLog(at))
                    foreach (float side in new[] { -1f, 1f }) if (sim.UnderTheLog(at + new Vector2(side * 14f, 0f))) alpha *= 0.5f;
                for (int k = 0; k < 5; k++)
                {
                    if (used == murk.Count) murk.Add(Piece("Murky Water", soft, 3));
                    var blob = murk[used++];
                    float turn = k * 2.4f + i, wave = Mathf.Sin(time * 1.3f + turn);
                    var off = k == 0 ? Vector2.zero : new Vector2(Mathf.Cos(turn) * 15f, Mathf.Sin(turn) * 7f);
                    PutSoft(blob, at + off + new Vector2(wave * 2f, Mathf.Cos(time + turn)), k == 0 ? 62f : 34f, k == 0 ? 44f : 24f,
                        new Color(k % 2 == 0 ? 0.29f : 0.37f, k % 2 == 0 ? 0.2f : 0.28f, 0.07f, alpha * (k == 0 ? 0.95f : 0.8f)));
                }
                // Bubbles of foam on it.
                for (int k = 0; k < 4; k++)
                {
                    if (used == murk.Count) murk.Add(Piece("Murky Water", soft, 3));
                    var foam = murk[used++];
                    float life = (time * 0.5f + k * 0.27f + i * 0.4f) % 1f, turn = k * 1.9f + i * 1.1f;
                    PutSoft(foam, at + new Vector2(Mathf.Cos(turn) * 15f, Mathf.Sin(turn) * 8f), 4f + life * 7f, 3f + life * 5f, new Color(0.9f, 0.86f, 0.66f, alpha * (1f - life)));
                }
                var view = marks[i];
                float bob = Mathf.Sin(time * 3f + i * 1.3f) * 2f;
                if (alpha < 0.1f) continue;
                view.back.sprite = QuestGameArt.Badge();
                view.icon.sprite = QuestGameArt.Bottle(mark.progress > 0.66f ? 2 : mark.progress > 0.2f ? 1 : 0);
                view.back.color = view.icon.color = new Color(1f, 1f, 1f, alpha);
                view.icon.transform.rotation = Quaternion.identity;
                var above = at - new Vector2(0f, 34f) + new Vector2(0f, bob);
                Put(view.back, above, 0.95f);
                Put(view.icon, above, 0.85f);
                if (mark.progress <= 0f) continue;
                view.ring.sprite = HunterArt.Ring(14, mark.progress, Painter.Hex("#34D399"), HappyHerdGame.PixelsPerUnit);
                Put(view.ring, above);
            }
            // The full bottle flies to the lawyer.
            float since = time - bottleAt;
            if (since > 1.1f) return;
            Once(ref bottle, "Full Bottle", QuestGameArt.Bottle(2), Order + 3);
            float way = Mathf.SmoothStep(0f, 1f, (since - 0.3f) / 0.8f);
            Put(bottle, Vector2.Lerp(bottleFrom - new Vector2(0f, 34f), v.position - new Vector2(0f, 24f), way) - new Vector2(0f, 26f * Mathf.Sin(way * Mathf.PI)), 1.5f - way * 0.7f);
            bottle.transform.rotation = Quaternion.Euler(0f, 0f, 14f * Mathf.Sin(since * 9f));
        }

        int lastDone = -1;
        readonly HashSet<int> wasDone = new HashSet<int>();

        /// <summary>The bottle that was filled last.</summary>
        int LastDone(HerdSim sim)
        {
            if (bottles == 0) wasDone.Clear();
            for (int i = 0; i < sim.Marks.Count; i++) if (sim.Marks[i].done && wasDone.Add(i)) lastDone = i;
            return lastDone;
        }

        void SyncStones(HerdSim sim, Visitor v)
        {
            float time = Time.time;
            bool watch = sim.LightsAre == LightPhase.Show, turn = sim.LightsAre == LightPhase.Repeat;
            for (int i = 0; i < 4; i++)
            {
                if (stones[i] == null)
                {
                    stones[i] = Piece("Stone", QuestGameArt.Stone(i), 4);
                    stoneLights[i] = Piece("Stone Light", soft, Order - 2);
                    stoneSigns[i] = Piece("Lit Stone", QuestGameArt.Stone(i), Order - 1);
                }
                bool lit = sim.LitStone == i, here = turn && sim.AtStone == i && sim.StoneSure >= 0f;
                // Dull while they are dark, so that the lit one can't be missed.
                float shade = sim.LightsAre == LightPhase.Wrong ? 0.5f : turn ? 0.85f : 0.62f;
                stones[i].color = new Color(shade, shade, shade, 1f);
                Put(stones[i], sim.Stones[i], here ? 0.94f : 1f);
                if (!lit) continue;
                var colour = Painter.Hex(StoneColours[i]);
                PutSoft(stoneLights[i], sim.Stones[i], 104f, 92f, new Color(colour.r, colour.g, colour.b, 0.9f));
                stoneSigns[i].color = Color.white;
                Put(stoneSigns[i], sim.Stones[i], 1.14f + 0.03f * Mathf.Sin(time * 20f));
            }
            if (turn && sim.AtStone >= 0 && sim.StoneSure > 0f)
            {
                Once(ref stoneSure, "Stone Sure", null, Order);
                stoneSure.sprite = HunterArt.Ring(22, Mathf.Clamp01(sim.StoneSure), Color.white, HappyHerdGame.PixelsPerUnit);
                Put(stoneSure, sim.Stones[sim.AtStone]);
            }
            // How long the pattern is and how much of it is done: a row of dots under the scientist's feet.
            for (int i = 0; i < sim.Pattern.Count; i++)
            {
                if (i == ink.Count) ink.Add(Piece("Ink", QuestGameArt.Dot(), 5));
                (ink[i].sprite, ink[i].sortingOrder) = (QuestGameArt.Dot(), Order + 1);
                ink[i].transform.rotation = Quaternion.identity;
                bool done = i < sim.PatternDone;
                ink[i].color = done ? Painter.Hex("#34D399") : watch ? new Color(1f, 1f, 1f, 0.55f) : Color.white;
                Put(ink[i], v.position + new Vector2((i - (sim.Pattern.Count - 1) / 2f) * 13f, 31f), done ? 1f : 0.8f);
            }
        }

        void SyncDrawing(HerdSim sim, Visitor v)
        {
            int n = sim.Marks.Count, used = 0;
            float time = Time.time;
            bool whole = sim.Drawn >= 1f;
            var (back, on) = sim.LineEnds;
            void Dab(Vector2 at, float size, Color colour, int order = 5, Vector2 ahead = default)
            {
                if (used == ink.Count) ink.Add(Piece("Ink", QuestGameArt.Dot(), 5));
                var dab = ink[used++];
                dab.sprite = order == 5 ? QuestGameArt.Dot() : QuestGameArt.Blot();
                // Over the leaves where a fern would hide it, and under her feet everywhere else.
                dab.sortingOrder = order + (sim.Covered(at) || ahead != default && (sim.Covered(at + ahead) || sim.Covered(at - ahead)) ? 28 : 0);
                dab.color = colour;
                Put(dab, at, size);
            }
            Color pink = Painter.Hex("#FF5C8A"), chalk = new Color(1f, 1f, 1f, 0.95f);
            for (int i = 0; i < n; i++)
            {
                var mark = sim.Marks[i];
                var next = sim.Marks[(i + 1) % n];
                bool end = !whole && !mark.done && (sim.Drawn <= 0f ? i == 0 : i == back || i == on);
                if (!mark.done) { Dab(mark.position, end ? 1.25f + 0.3f * Mathf.Sin(time * 7f) : 0.85f, end ? Painter.Hex("#FFD84A") : chalk); continue; }
                // One smooth line: round spots close together, the dark edge under all of them.
                // Its pink goes a little further over the leaves than its edge, so no seam shows where a fern begins.
                var step = (next.position - mark.position) / 2f;
                for (int k = 0; k < (next.done ? 6 : 1); k++)
                {
                    var at = Vector2.Lerp(mark.position, next.position, k / 6f);
                    Dab(at, 1.25f, PlaceholderArt.Ink, 6);
                    Dab(at, 0.92f, pink, 7, step);
                }
            }
            if (whole)
            {
                Once(ref heart, "Heart", QuestGameArt.Heart(), Order + 1);
                float t = Mathf.Clamp01(1f - v.pause / sim.HeartSeconds), pop = Mathf.Clamp01(t * 4f);
                heart.color = new Color(1f, 1f, 1f, 0.9f * pop);
                Put(heart, sim.HeartMiddle);
                float beat = (0.7f + 0.3f * pop) * (1f + 0.05f * Mathf.Sin(t * 18f));
                heart.transform.localScale = new Vector3(sim.HeartSize.x, sim.HeartSize.y, 1f) * (beat / QuestGameArt.HeartHalf);
                return;
            }
            // The author's pencil shows where the line goes on.
            Once(ref pencil, "Pencil", QuestGameArt.Pencil(), Order + 1);
            var tip = sim.NextGoal is Vector2 goal && sim.Drawn > 0f ? goal : sim.Marks[0].position;
            Put(pencil, tip + new Vector2(0f, -2f * Mathf.Abs(Mathf.Sin(time * 5f))), 1.1f);
        }
    }
}
