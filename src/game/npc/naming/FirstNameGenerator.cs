using System;
using System.Collections.Generic;
using System.Linq;

namespace Cathedral.Game.Npc.Naming;

/// <summary>
/// Builds a fantasy first name: draw a gendered base from <see cref="FirstNameData"/>, then apply a
/// handful of <see cref="NameModifiers"/> to twist its spelling.
/// </summary>
public static class FirstNameGenerator
{
    /// <summary>
    /// Generate a first name for the given sex. One to three modifiers are applied (⅓ each), re-filtered
    /// after every application because a rewrite can enable or disable other rules.
    /// </summary>
    public static string Generate(bool male, Random rng)
    {
        var pool = male ? FirstNameData.Male : FirstNameData.Female;
        string name = pool[rng.Next(pool.Length)];
        return ApplyModifiers(name, rng, count: 1 + rng.Next(3));
    }

    /// <summary>
    /// A first name in the way <paramref name="people"/> names its own: the base drawn from the third
    /// of the pool that people uses (chosen by its seed, so two peoples share few names), then one to
    /// three of its own spelling twists (<see cref="Cathedral.Game.Narrative.People.Accent"/>) where they
    /// apply, any other twist only where none of them does. Names of one people therefore sound alike,
    /// and unlike another's.
    /// </summary>
    public static string Generate(bool male, Random rng, Cathedral.Game.Narrative.People people)
    {
        var pool = PoolOf(male, people);
        string name = pool[rng.Next(pool.Length)];
        int count = 1 + rng.Next(3);
        var used = new HashSet<NameModifier>();
        var accent = people.Accent.Select(i => NameModifiers.All[i]).ToList();
        for (int i = 0; i < count; i++)
        {
            var candidates = accent.Where(m => !used.Contains(m) && m.CanApply(name)).ToList();
            if (candidates.Count == 0 && i == 0)
                candidates = NameModifiers.All.Where(m => !used.Contains(m) && m.CanApply(name)).ToList();
            if (candidates.Count == 0) break;
            var mod = candidates[rng.Next(candidates.Count)];
            name = mod.Apply(name, rng);
            used.Add(mod);
        }
        return name;
    }

    private static readonly System.Collections.Concurrent.ConcurrentDictionary<(int Seed, bool Male), string[]> _pools = new();

    private static string[] PoolOf(bool male, Cathedral.Game.Narrative.People people)
        => _pools.GetOrAdd((people.Seed, male), key =>
        {
            var all = key.Male ? FirstNameData.Male : FirstNameData.Female;
            var mine = all.Where(n => Mix(n, key.Seed) % 3 == 0).ToArray();
            return mine.Length >= 8 ? mine : all;
        });

    // FNV-1a over the name, salted with the people's seed: stable across runs and machines.
    private static uint Mix(string s, int salt)
    {
        uint h = 2166136261u ^ (uint)salt;
        foreach (char c in s) { h ^= c; h *= 16777619u; }
        h ^= h >> 15; h *= 0x2c1b3c6du; h ^= h >> 12;
        return h;
    }

    /// <summary>
    /// Generate a name to be reused as a <b>last</b> name: gender-agnostic base (either pool), and as
    /// many modifiers as possible up to three so the surname reads more invented than the given name.
    /// </summary>
    public static string GenerateForLastName(Random rng)
    {
        string name = rng.Next(2) == 0
            ? FirstNameData.Male[rng.Next(FirstNameData.Male.Length)]
            : FirstNameData.Female[rng.Next(FirstNameData.Female.Length)];
        return ApplyModifiers(name, rng, count: 3);
    }

    /// <summary>Apply up to <paramref name="count"/> distinct applicable modifiers, in random order.</summary>
    private static string ApplyModifiers(string name, Random rng, int count)
    {
        var used = new HashSet<NameModifier>();
        for (int i = 0; i < count; i++)
        {
            var candidates = NameModifiers.All.Where(m => !used.Contains(m) && m.CanApply(name)).ToList();
            if (candidates.Count == 0) break;
            var mod = candidates[rng.Next(candidates.Count)];
            name = mod.Apply(name, rng);
            used.Add(mod);
        }
        return name;
    }
}
