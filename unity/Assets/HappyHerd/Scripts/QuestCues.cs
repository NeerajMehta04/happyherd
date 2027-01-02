using System.Collections.Generic;
using UnityEngine;

namespace HappyHerd
{
    /// <summary>
    /// What a visitor shows so their task is understood at a glance: a short verb-first cue, an icon in a bubble over
    /// their head, and the line they say when their task is done.
    /// </summary>
    public static class QuestCues
    {
        /// <summary>The task in five words or fewer, verb first.</summary>
        public static string Verb(Quest quest)
        {
            int s = Mathf.RoundToInt(quest.seconds);
            return quest.action switch
            {
                QuestAction.Approach => $"Stay close {s}s",
                QuestAction.ApproachButcher => "Walk up slowly - no Oink!",
                QuestAction.EatNear => "Eat near them",
                QuestAction.EatGolden => "Eat the golden food",
                QuestAction.Blast => "Oink near them!",
                QuestAction.Sequence => "Collect orbs 1, 2, 3",
                QuestAction.SurviveAttack => "Let a hunter reach you",
                QuestAction.Survive => $"Dodge hunters {s}s",
                QuestAction.Spin => "Wiggle all 4 ways",
                QuestAction.Alive => "Just be alive",
                QuestAction.Getaway => "Push 3 bales off",
                QuestAction.LeadCamera => "Lead them to 3 crates",
                QuestAction.OinkOnCue => "Oink when it turns gold!",
                QuestAction.Fetch => "Bring back 3 papers",
                QuestAction.Tag => "Tag! Catch them 3 times",
                QuestAction.Race => "Race the robot!",
                QuestAction.Sniff => "Sniff out 3 files",
                QuestAction.Votes => "Win 5 votes",
                QuestAction.WalkAlong => "Walk beside them",
                QuestAction.Posters => "Pull down 3 posters",
                QuestAction.Creep => "Creep up, then freeze!",
                QuestAction.Photos => "Pose for 3 photos",
                QuestAction.Recipe => "Bring 3 vegetables",
                QuestAction.Buckets => "Where is the apple?",
                QuestAction.Guide => "Lead the piglet home",
                QuestAction.Samples => "Catch the murky water",
                QuestAction.Lights => "Repeat the lights",
                QuestAction.Drawing => "Draw a heart",
                _ => quest.hint,
            };
        }

        /// <summary>What each visitor says as their task is done: what their deed will change.</summary>
        public static readonly IReadOnlyDictionary<string, string> Lines = new Dictionary<string, string>
        {
            ["child-bond"] = "You're my friend now! I'll tell everyone.",
            ["photographer"] = "Got the shot! Everyone will see how clever you are.",
            ["investigator"] = "I filmed it all. The world will see these crates.",
            ["scientist"] = "The data is clear: pigs think, feel and remember.",
            ["journalist"] = "Front page tomorrow! Now people will know.",
            ["kind-vet"] = "No more cutting tails. I'll speak up for you.",
            ["chef"] = "My whole menu changes today!",
            ["filmmaker"] = "That's the shot that will change minds!",
            ["tech-founder"] = "I'll fund sanctuaries with everything I have.",
            ["whistleblower"] = "That's the evidence. I'm taking it to court.",
            ["schoolteacher"] = "My class will learn all about pigs like you.",
            ["lawyer"] = "Case closed. The law is on your side now.",
            ["ballot-organizer"] = "We have the votes. Crates are on the ballot!",
            ["sanctuary-founder"] = "There's a field waiting for you. I promise.",
            ["env-lawyer"] = "The river is protected. The farm must change.",
            ["author"] = "I'll write a book about you, for every child.",
            ["corp-ethics"] = "Our company goes crate-free, starting now.",
            ["politician"] = "I'll vote for the new law. You have my word.",
            ["butcher-redemption"] = "I'm putting the cleaver down. For good.",
            ["news-crew"] = "Your story is going around the world!",
        };

        /// <summary>Gives a quest its default line when it has none (or always, with <paramref name="overwrite"/>).</summary>
        public static void Apply(Quest quest, bool overwrite = false)
        {
            if ((overwrite || string.IsNullOrEmpty(quest.thanks)) && Lines.TryGetValue(quest.id, out var line)) quest.thanks = line;
        }

        static readonly Dictionary<QuestAction, Sprite> icons = new();
        static Sprite bubble;

        /// <summary>The white speech bubble the icon sits in, its tail pointing down at the visitor.</summary>
        public static Sprite Bubble()
        {
            if (bubble != null) return bubble;
            var p = new Painter(new Rect(-17, -17, 34, 40));
            p.Outlined(PlaceholderArt.Ink, 2f, () =>
            {
                p.RoundRect(-15, -15, 30, 28, 9, Color.white);
                p.Triangle(new Vector2(-5, 12), new Vector2(5, 12), new Vector2(0, 20), Color.white);
            });
            p.RoundRect(-3.5f, 10, 7, 5, 1, Color.white);   // hides the outline where the tail joins
            return bubble = p.ToSprite(HappyHerdGame.PixelsPerUnit);
        }

        /// <summary>A picture of the task, about 20 px across, for the bubble.</summary>
        public static Sprite Icon(QuestAction action)
        {
            if (icons.TryGetValue(action, out var icon) && icon != null) return icon;
            return icons[action] = Drawn(action) ?? Painted(action);
        }

        /// <summary>The drawn food and effects, where a task has one.</summary>
        static Sprite Drawn(QuestAction action)
        {
            string name = action switch
            {
                QuestAction.EatNear => "Food/apple",
                QuestAction.EatGolden => "Food/golden",
                QuestAction.Guide => "Characters/piglet-face",
                _ => null,
            };
            var texture = name != null ? Resources.Load<Texture2D>(name) : null;
            if (texture == null) return null;
            float side = Mathf.Max(texture.width, texture.height);
            return Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f),
                side / (20f / HappyHerdGame.PixelsPerUnit));
        }

        static Sprite Painted(QuestAction action)
        {
            var ink = PlaceholderArt.Ink;
            var p = new Painter(new Rect(-12, -12, 24, 24));
            Color gold = Painter.Hex("#F5B301"), red = Painter.Hex("#E2483D"), green = Painter.Hex("#34A065"), blue = Painter.Hex("#3B7DB8");
            void Heart(float x, float y, float s, Color c) => p.Outlined(ink, 1.4f, () =>
            {
                p.Circle(x - 3f * s, y - 2f * s, 3.6f * s, c);
                p.Circle(x + 3f * s, y - 2f * s, 3.6f * s, c);
                p.Triangle(new Vector2(x - 6.4f * s, y - 0.2f * s), new Vector2(x + 6.4f * s, y - 0.2f * s), new Vector2(x, y + 6.5f * s), c);
            });
            switch (action)
            {
                case QuestAction.Approach:
                    // A heart inside a ring: be close.
                    p.Arc(0, 0, 10, 2f, 0f, Mathf.PI * 2f, gold);
                    Heart(0, 0.5f, 0.85f, Painter.Hex("#F472B6"));
                    break;
                case QuestAction.ApproachButcher:
                    // A ring, and the Oink crossed out: slowly, no Oink.
                    p.Arc(0, 0, 10, 2f, 0f, Mathf.PI * 2f, gold);
                    for (int i = 0; i < 3; i++) p.Arc(-4, 0, 3f + i * 3f, 1.6f, -0.8f, 0.8f, blue);
                    p.Line(-8, 8, 8, -8, 2.4f, red);
                    break;
                case QuestAction.Blast:
                    // Sound waves from a mouth: Oink.
                    p.Outlined(ink, 1.2f, () => p.Circle(-6, 0, 4, Painter.Hex("#F6A5B5")));
                    for (int i = 0; i < 3; i++) p.Arc(-6, 0, 7f + i * 4f, 2f, -0.75f, 0.75f, gold);
                    break;
                case QuestAction.Sequence:
                    // Three orbs, in order.
                    string[] orbs = { "#FFD166", "#34D399", "#A78BFA" };
                    for (int i = 0; i < 3; i++) { int k = i; p.Outlined(ink, 1.2f, () => p.Circle(-7 + k * 7, k == 1 ? -3 : 3, 3.6f, Painter.Hex(orbs[k]))); }
                    break;
                case QuestAction.Survive:
                case QuestAction.SurviveAttack:
                    // A shield: hold out.
                    p.Outlined(ink, 1.4f, () => p.Polygon(action == QuestAction.Survive ? blue : green,
                        new Vector2(-8, -9), new Vector2(8, -9), new Vector2(8, 0), new Vector2(0, 10), new Vector2(-8, 0)));
                    p.Polygon(new Color(1, 1, 1, 0.45f), new Vector2(-6, -7), new Vector2(0, -7), new Vector2(0, 7), new Vector2(-6, 0));
                    break;
                case QuestAction.Spin:
                    // Four arrows: wiggle every way.
                    p.Outlined(ink, 1.2f, () =>
                    {
                        p.Triangle(new Vector2(0, -11), new Vector2(-4, -5), new Vector2(4, -5), gold);
                        p.Triangle(new Vector2(0, 11), new Vector2(-4, 5), new Vector2(4, 5), gold);
                        p.Triangle(new Vector2(-11, 0), new Vector2(-5, -4), new Vector2(-5, 4), gold);
                        p.Triangle(new Vector2(11, 0), new Vector2(5, -4), new Vector2(5, 4), gold);
                    });
                    p.Circle(0, 0, 2f, ink);
                    break;
                case QuestAction.LeadCamera: QuestGameArt.DrawCamera(p); break;
                case QuestAction.OinkOnCue: QuestGameArt.DrawCue(p); break;
                case QuestAction.Fetch: QuestGameArt.DrawPaper(p, 1.1f); break;
                case QuestAction.Tag: QuestGameArt.DrawHand(p); break;
                case QuestAction.Race: QuestGameArt.DrawRobot(p, 0.8f); break;
                case QuestAction.Sniff: QuestGameArt.DrawNose(p); break;
                case QuestAction.Votes: QuestGameArt.DrawVote(p); break;
                case QuestAction.WalkAlong: QuestGameArt.DrawSteps(p); break;
                case QuestAction.Posters: QuestGameArt.DrawPoster(p); break;
                case QuestAction.Creep: QuestGameArt.DrawEye(p, false); break;
                case QuestAction.Photos: QuestGameArt.DrawFrame(p, 9f); break;
                case QuestAction.Recipe: QuestGameArt.DrawPlate(p, 0.7f); break;
                case QuestAction.Buckets: QuestGameArt.DrawBucket(p, 0.6f); break;
                case QuestAction.Samples: QuestGameArt.DrawBottle(p, 0.9f); break;
                case QuestAction.Lights: QuestGameArt.DrawLights(p); break;
                case QuestAction.Drawing: QuestGameArt.DrawDottedHeart(p); break;
                case QuestAction.EatNear:
                    p.Outlined(ink, 1.4f, () => p.Circle(0, 1, 8, red));
                    p.Line(0, -6, 2, -10, 2f, ink);
                    break;
                case QuestAction.EatGolden:
                    p.Outlined(ink, 1.4f, () => p.Circle(0, 1, 8, gold));
                    break;
                default:
                    Heart(0, 0.5f, 1.1f, red);
                    break;
            }
            return p.ToSprite(HappyHerdGame.PixelsPerUnit);
        }
    }
}
