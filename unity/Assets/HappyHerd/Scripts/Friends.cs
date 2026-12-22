using System;
using System.Collections.Generic;
using UnityEngine;

namespace HappyHerd
{
    /// <summary>A pig freed this life, wandering the field. Walking up to her gives the super Oink.</summary>
    public class Friend
    {
        public string name;
        public Color color;
        public Vector2 position, target;
        public float pause, age;
        /// <summary>The way she was facing last, for the view.</summary>
        public float facing = 1f;
    }

    /// <summary>
    /// A freed pig comes to the farm. When the sow meets her she becomes a super pig for
    /// <c>superSeconds</c>: the Oink Blast reaches further and is ready again almost at once.
    /// </summary>
    public partial class HerdSim
    {
        readonly List<Friend> friends = new List<Friend>();

        public IReadOnlyList<Friend> Friends => friends;
        public float SuperLeft { get; private set; }
        public bool IsSuper => SuperLeft > 0f;
        public float SuperSeconds => config.superSeconds;

        public event Action<Friend> FriendArrived;
        /// <summary>The friend she just met; super time starts.</summary>
        public event Action<Friend> FriendMet;
        public event Action SuperEnded;

        string BlastName => IsSuper ? "SUPER OINK" : "OINK BLAST";

        public Friend AddFriend(string name, Color color, Vector2 at)
        {
            var friend = new Friend { name = name, color = color, position = at, target = at, pause = 0.6f };
            // She first trots away from the sow, so meeting her is something you go and do.
            for (int tries = 0; tries < 10 && (friend.target - PlayerPosition).magnitude < 130f; tries++)
                friend.target = RandomFieldPoint();
            friends.Add(friend);
            FriendArrived?.Invoke(friend);
            var breed = book?.quests.Find(q => q.pigName == name)?.breed;
            string who = string.IsNullOrEmpty(breed) ? name : $"{name} the {breed}";
            Message?.Invoke($"{who} came to the {Place.name}! Walk up to her for a SUPER OINK.", 4f);
            return friend;
        }

        void UpdateFriends(float dt)
        {
            for (int i = friends.Count - 1; i >= 0; i--)
            {
                var friend = friends[i];
                friend.age += dt;
                var toTarget = friend.target - friend.position;
                if (friend.pause > 0f) friend.pause -= dt;
                else if (toTarget.magnitude < 3f)
                {
                    friend.target = RandomFieldPoint();
                    friend.pause = 0.8f + Next() * 1.6f;
                }
                else
                {
                    var move = Map.Toward(friend.position, friend.target) * (config.friendSpeed * dt);
                    var from = friend.position;
                    friend.position = Map.Slide(from, from + move, Body);
                    if (Mathf.Abs(toTarget.x) > 1f) friend.facing = Mathf.Sign(toTarget.x);
                    // Blocked by a wall: she picks somewhere else to trot to.
                    if ((friend.position - from).magnitude < move.magnitude * 0.2f) friend.target = RandomFieldPoint();
                }

                if (friend.age < config.friendGraceSeconds) continue;
                if ((friend.position - PlayerPosition).magnitude > config.friendMeetRadius) continue;
                friends.RemoveAt(i);
                StartSuper(friend);
            }

            if (SuperLeft <= 0f) return;
            SuperLeft -= dt;
            if (SuperLeft > 0f) return;
            SuperLeft = 0f;
            SuperEnded?.Invoke();
            Message?.Invoke("The super Oink faded.", 2.5f);
        }

        Vector2 RandomFieldPoint()
        {
            float min = config.fenceMargin + 16f, max = config.fieldSize - config.fenceMargin - 16f;
            return Map.RandomPoint(Next, min, max, Body);
        }

        void StartSuper(Friend friend)
        {
            SuperLeft = config.superSeconds;
            BlastCooldown = 0f;
            FriendMet?.Invoke(friend);
            Message?.Invoke($"SUPER PIG! {friend.name} gives you a super Oink for {Mathf.RoundToInt(config.superSeconds)}s!", 4f);
        }
    }
}
