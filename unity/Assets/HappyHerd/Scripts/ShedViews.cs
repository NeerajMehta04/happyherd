using System.Collections.Generic;
using UnityEngine;

namespace HappyHerd
{
    /// <summary>
    /// The dark of a dark place: a dim layer over the field with soft holes of light around her, the troughs,
    /// visitors and friends, the farmer's lantern and the warm beam of his torch. The glowing door pulses
    /// while she can break out. Worked out on a small texture each frame, which is cheap enough for phones.
    /// </summary>
    public class DarkView : MonoBehaviour
    {
        const int Res = 96;
        static readonly Color Night = Painter.Hex("#0E1224"), Warm = Painter.Hex("#FFD27A");

        GameConfig config;
        Texture2D texture;
        Color32[] pixels;
        SpriteRenderer overlay;
        float fieldSize, shown = -1f;   // below 0: take the new place's light at once
        readonly List<Vector4> glows = new List<Vector4>();   // x, y, radius, strength
        readonly List<(Vector2 at, Vector2 facing)> beams = new List<(Vector2, Vector2)>();

        public void Init(GameConfig config)
        {
            this.config = config;
            fieldSize = config.fieldSize;
            texture = new Texture2D(Res, Res, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp,
            };
            pixels = new Color32[Res * Res];
            float unitsAcross = fieldSize / HappyHerdGame.PixelsPerUnit;
            var sprite = Sprite.Create(texture, new Rect(0, 0, Res, Res), new Vector2(0f, 1f), Res / unitsAcross);
            // Above everyone on the field, below the interface.
            overlay = HappyHerdGame.Make("Darkness", sprite, 45, transform).GetComponent<SpriteRenderer>();
            overlay.transform.position = HappyHerdGame.ToWorld(Vector2.zero, fieldSize);
            overlay.enabled = false;
        }

        public void Sync(HerdSim sim)
        {
            // Fades in and out, so the break-out opens into daylight instead of snapping.
            float target = sim.Place.dark ? 1f : 0f;
            shown = shown < 0f ? target : Mathf.MoveTowards(shown, target, Time.deltaTime / 0.8f);
            overlay.enabled = shown > 0.001f;
            if (!overlay.enabled) return;

            Gather(sim);
            float darkness = config.darkness * shown, half = config.sightAngle, range = config.sightRange;
            float cell = fieldSize / Res;
            for (int j = 0; j < Res; j++)
            {
                float y = fieldSize - (j + 0.5f) * cell;
                for (int i = 0; i < Res; i++)
                {
                    var p = new Vector2((i + 0.5f) * cell, y);
                    float light = 0f, beam = 0f;
                    foreach (var g in glows)
                    {
                        float d = Vector2.Distance(p, new Vector2(g.x, g.y));
                        if (d < g.z) light = Mathf.Max(light, g.w * (1f - Smooth(g.z * 0.4f, g.z, d)));
                    }
                    foreach (var (at, facing) in beams)
                    {
                        var to = p - at;
                        float d = to.magnitude;
                        if (d > range || d < 1f) continue;
                        float angle = Vector2.Angle(facing, to);
                        if (angle > half) continue;
                        beam = Mathf.Max(beam, (1f - Smooth(half * 0.6f, half, angle)) * (1f - Smooth(range * 0.5f, range, d)));
                    }
                    light = Mathf.Max(light, beam * 0.95f);
                    float dim = darkness * (1f - light), warm = beam * 0.22f * shown, alpha = dim + warm;
                    var colour = alpha > 0f ? (Night * dim + Warm * warm) / alpha : Night;
                    pixels[j * Res + i] = new Color(colour.r, colour.g, colour.b, Mathf.Clamp01(alpha));
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false);
        }

        /// <summary>A new life starts in its place's light, without fading in.</summary>
        public void Snap() => shown = -1f;

        static float Smooth(float from, float to, float x)
        {
            float t = Mathf.Clamp01((x - from) / (to - from));
            return t * t * (3f - 2f * t);
        }

        void Glow(Vector2 at, float radius, float strength) => glows.Add(new Vector4(at.x, at.y, radius, strength));

        void Gather(HerdSim sim)
        {
            glows.Clear();
            beams.Clear();
            Glow(sim.CrateStage == CrateStage.None ? sim.PlayerPosition : sim.CratePosition, config.sowLight, 1f);
            foreach (var trough in sim.Map.SquaresOf(MapGrid.Trough)) Glow(sim.Map.Centre(trough), 50f, 0.8f);
            // A little light on each pig still shut in a crate, so the player can see who is waiting; a freed pig's
            // open crate is lit warmly for good, so the Shed grows kinder with each one.
            foreach (var crate in sim.CratedSows)
                Glow(crate.centre, crate.length * (sim.IsFree(crate) ? 0.95f : 0.7f), sim.IsFree(crate) ? 0.85f : 0.55f);
            foreach (var farmer in sim.Farmers)
            {
                Glow(farmer.position, 38f, 0.9f);   // his lantern
                if (farmer.state == HunterState.Patrolling || farmer.state == HunterState.Chasing)
                    beams.Add((farmer.position, farmer.facing));
            }
            foreach (var butcher in sim.Butchers) Glow(butcher.position, 34f, 0.7f);
            if (sim.Visitor != null) Glow(sim.Visitor.position, 62f, 1f);
            foreach (var orb in sim.Orbs) Glow(orb.position, 34f, 0.9f);
            if (sim.Visitor != null && !sim.Visitor.leaving && sim.Visitor.quest.action == QuestAction.Fetch)
                foreach (var mark in sim.Marks) if (!mark.done) Glow(mark.position, 34f, 0.9f);
            foreach (var friend in sim.Friends) Glow(friend.position, 42f, 0.9f);
            foreach (var food in sim.Foods)
                if (food.type == FoodType.Golden) Glow(food.position, 30f, 0.9f);
            if (sim.BreakingOut && sim.Door is Vector2 door)
                Glow(door, 70f + 22f * Mathf.Sin(Time.time * 6f), 1f);
        }
    }
}
