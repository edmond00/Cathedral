using System;
using System.Collections.Generic;
using Cathedral.Game.Scene.Verbs;
using static Cathedral.Game.Narrative.Fit.Aspect;
using static Cathedral.Game.Narrative.Fit.Affordance;

namespace Cathedral.Game.Narrative.Fit;

/// <summary>
/// What a verb is, for the fit: the manner of it, how plain it is, and what an implement must be
/// able to do to serve it.
/// </summary>
/// <param name="Aspects">The manner of the act and what it is about, whatever it is done to.</param>
/// <param name="Plainness">
/// 2: what anybody does without a thought (walk on, pick a thing up, look). 1: ordinary, and any
/// mind not averse to it will think of it and do it (talk, buy, gather, wait, a climb that is the
/// way on). 0: takes a bent — violence, theft, stealth, a trade's work — and is thought of only by
/// a mind it suits.
/// </param>
/// <param name="Needs">
/// What an implement may bring to it, each at 1 to 3 (3: this is how the act is done). Empty for a
/// verb no improvised thing serves: only its reference tool, or an item made for it.
/// </param>
public sealed record VerbProfile(AspectProfile Aspects, int Plainness, IReadOnlyDictionary<Affordance, int> Needs)
{
    public static readonly VerbProfile Unknown =
        new(AspectProfile.Empty, 1, new Dictionary<Affordance, int>());
}

/// <summary>
/// Every verb's <see cref="VerbProfile"/>, by type. Seventy rows, written by hand in this file:
/// few enough to read through, and each is a decision about the whole game — a verb's plainness
/// decides whether every body can think of it.
/// </summary>
public static class VerbProfiles
{
    private static readonly Lazy<Dictionary<Type, VerbProfile>> _rows = new(Build);

    /// <summary>The rows as written, for the audits.</summary>
    public static IReadOnlyDictionary<Type, VerbProfile> Rows => _rows.Value;

    /// <summary>The profile of <paramref name="verb"/>, or of its nearest base class with a row.</summary>
    public static VerbProfile Of(Verb verb) => Of(verb.GetType());

    public static VerbProfile Of(Type verbType)
    {
        for (Type? t = verbType; t != null && t != typeof(object); t = t.BaseType)
            if (_rows.Value.TryGetValue(t, out var row)) return row;
        return VerbProfile.Unknown;
    }

    private static Dictionary<Type, VerbProfile> Build()
    {
        var rows = new Dictionary<Type, VerbProfile>();
        void Row<T>(int plainness, (Aspect, int)[] aspects, params (Affordance, int)[] needs) where T : Verb
        {
            var n = new Dictionary<Affordance, int>();
            foreach (var (affordance, weight) in needs) n[affordance] = weight;
            rows[typeof(T)] = new VerbProfile(new AspectProfile(aspects), plainness, n);
        }
        static (Aspect, int)[] A(params (Aspect, int)[] aspects) => aspects;

        // ── Going ────────────────────────────────────────────────────────────────────────────
        Row<MoveToAreaVerb>(2, A((Passage, 3)));
        Row<FollowPathVerb>(2, A((Passage, 3), (Sight, 1)));
        Row<OpenDoorVerb>(2, A((Passage, 2), (Architecture, 1)));
        Row<GoUpStairsVerb>(2, A((Passage, 2), (Architecture, 1)));
        Row<GoDownStairsVerb>(2, A((Passage, 2), (Architecture, 1)));
        Row<VoyageTowardVerb>(1, A((Passage, 3), (Sight, 1)));
        Row<ClimbUpVerb>(1, A((Agility, 3), (Height, 2), (Danger, 1)), (Climb, 3), (Hook, 2), (Bind, 2), (Reach, 1));
        Row<ClimbDownVerb>(1, A((Agility, 3), (Height, 2), (Danger, 1)), (Climb, 3), (Hook, 2), (Bind, 2), (Reach, 1));
        Row<ScaleUpVerb>(1, A((Agility, 3), (Height, 2), (Danger, 1)), (Climb, 3), (Hook, 2), (Bind, 2), (Reach, 1));
        Row<ScaleDownVerb>(1, A((Agility, 3), (Height, 2), (Danger, 1)), (Climb, 3), (Hook, 2), (Bind, 2), (Reach, 1));
        Row<CrossVerb>(1, A((Agility, 2), (Passage, 2), (Danger, 1)), (Reach, 2), (Climb, 2), (Bind, 1), (Float, 1));
        Row<SwimAcrossVerb>(1, A((Agility, 2), (Water, 2), (Danger, 1)));
        Row<SlipIntoVerb>(0, A((Stealth, 3), (Agility, 2), (Secret, 1)), (Lever, 2), (Probe, 2), (Cover, 2));
        Row<UnlockDoorVerb>(1, A((Mechanism, 3), (Deftness, 2), (Secret, 1)), (Probe, 3));

        // ── The senses, and waiting ──────────────────────────────────────────────────────────
        Row<ExamineVerb>(2, A((Sight, 3), (Inquiry, 2)));
        Row<ContemplateVerb>(1, A((Sight, 2), (Beauty, 2), (Stillness, 2)));
        Row<ListenVerb>(1, A((Sound, 3), (Stillness, 1)));
        Row<SmellVerb>(1, A((Scent, 3)));
        Row<SitAndWaitVerb>(2, A((Stillness, 3)));
        Row<HideAndWaitVerb>(0, A((Stealth, 3), (Stillness, 2)));
        Row<RememberVerb>(2, A((Past, 3), (Play, 1)));
        Row<GetUpVerb>(2, A((Body, 2), (Might, 1)));
        Row<IgnoreVerb>(2, A());

        // ── Taking, and the work of the hands ────────────────────────────────────────────────
        Row<GrabVerb>(2, A((Deftness, 2), (Forage, 1)), (Reach, 2), (Hook, 2), (Hold, 1), (Net, 1));
        Row<GatherVerb>(1, A((Forage, 3), (Deftness, 1)), (Edge, 2), (Hold, 2), (Hook, 1), (Reach, 1), (Scoop, 1));
        // Ordinary work, not a bent: at 0 two thinking minds in the whole game thought of cutting meat
        // and none of cutting a hide, so most bodies killed offered nothing to whoever killed them.
        Row<CutVerb>(1, A((Deftness, 2), (Body, 2), (Death, 1), (Food, 1)), (Edge, 3), (Chop, 2));
        Row<FishVerb>(1, A((Fish, 3), (Hunt, 2), (Stillness, 1)), (Hook, 3), (Net, 3), (Point, 2), (Lure, 1), (Reach, 1));
        Row<MineVerb>(1, A((Stone, 2), (Metal, 2), (Might, 2)), (Pick, 3), (Mass, 2), (Lever, 1));
        Row<CutWoodVerb>(1, A((Wood, 3), (Might, 2), (Trees, 1)), (Chop, 3), (Edge, 1));
        Row<DigVerb>(1, A((Earth, 3), (Might, 2)), (Scoop, 3), (Pick, 2), (Lever, 1));
        Row<BreakVerb>(0, A((Might, 3), (Violence, 2)), (Mass, 3), (Lever, 3), (Chop, 2), (Pick, 2));
        Row<Cathedral.Game.Scene.Verbs.UseStationVerb>(1, A((Craft, 3), (Deftness, 1)));
        Row<PlayVerb>(1, A((Play, 3), (Mirth, 2)));

        // ── Creatures ────────────────────────────────────────────────────────────────────────
        Row<CatchVerb>(1, A((Hunt, 3), (Deftness, 2)), (Net, 3), (Hold, 2), (Lure, 2), (Cover, 1));
        Row<CrushVerb>(0, A((Violence, 2), (Might, 1)), (Mass, 2));
        Row<TrackVerb>(0, A((Hunt, 3), (Sight, 2)));
        Row<StalkVerb>(0, A((Hunt, 3), (Stealth, 2)));
        Row<TameVerb>(0, A((Care, 3), (Charm, 1), (Stillness, 1)));
        Row<AppeaseVerb>(0, A((Care, 2), (Comfort, 2), (Danger, 1)));

        // ── Blows and crimes ─────────────────────────────────────────────────────────────────
        Row<AttackVerb>(0, A((Violence, 3), (Danger, 2), (War, 1)));
        Row<SlayVerb>(0, A((Violence, 3), (Death, 2), (Hunt, 1)));
        Row<MurderVerb>(0, A((Violence, 3), (Stealth, 2), (Death, 2)), (Edge, 3), (Point, 3), (Mass, 2), (Bind, 2), (Cover, 1));
        Row<StealVerb>(0, A((Theft, 3), (Stealth, 2)), (Cover, 2), (Hold, 2));
        Row<PickpocketVerb>(0, A((Theft, 3), (Deftness, 2), (Stealth, 2)), (Edge, 2), (Cover, 2), (Probe, 1));

        // ── Conversations ────────────────────────────────────────────────────────────────────
        Row<MeetStrangerVerb>(2, A((Folk, 2), (Charm, 1), (Candor, 1)));
        Row<IntroduceMeVerb>(1, A((Folk, 2), (Charm, 2)));
        Row<StrengthenRelationshipVerb>(1, A((Folk, 2), (Charm, 2), (Comfort, 1)));
        Row<ProposeToBuyVerb>(1, A((Trade, 3), (Wealth, 1)));
        Row<ProposeToSellVerb>(1, A((Trade, 3), (Wealth, 1)));
        Row<RequestJobVerb>(1, A((Might, 1), (Craft, 1), (Plea, 1), (Trade, 1)));
        Row<ReconcileVerb>(0, A((Comfort, 2), (Plea, 2), (Candor, 1)));
        Row<WakeUpVerb>(1, A((Folk, 2), (Sound, 1)));
        Row<AskToUseWorkshopVerb>(1, A((Craft, 2), (Plea, 1), (Folk, 1)));
        Row<ExplainMyselfVerb>(2, A((Candor, 2), (Plea, 2), (Rule, 1)));
        Row<AskToBeLedVerb>(1, A((Passage, 2), (Plea, 1), (Folk, 1)));
        Row<GatherKnowledgeVerb>(1, A((Inquiry, 3), (Folk, 1), (Past, 1)));
        Row<AskOfHistoryVerb>(1, A((Past, 3), (Inquiry, 2), (Folk, 1)));
        Row<HearGossipVerb>(1, A((Folk, 2), (Secret, 2), (Inquiry, 1)));
        Row<AskRemedyVerb>(1, A((Remedy, 3), (Plea, 1), (Body, 1)));
        Row<CommissionWorkVerb>(1, A((Craft, 2), (Trade, 2), (Wealth, 1)));
        Row<AskBlessingVerb>(0, A((Sacred, 3), (Plea, 1)));
        Row<ConfessVerb>(0, A((Candor, 3), (Sacred, 2), (Sorrow, 1)));
        Row<PetitionVerb>(0, A((Plea, 3), (Rule, 2), (Noble, 1)));
        Row<TalkSoldieringVerb>(0, A((War, 3), (Folk, 1), (Pride, 1)));
        Row<TalkOfFarPlacesVerb>(0, A((Passage, 2), (Sea, 1), (Inquiry, 1), (Folk, 1)));
        Row<OfferBribeVerb>(0, A((Wealth, 2), (Deceit, 2), (Outcast, 1)));
        Row<AskTeachingVerb>(0, A((Inquiry, 3), (Letters, 1), (Plea, 1)));
        Row<SingAlongVerb>(0, A((Sound, 2), (Mirth, 2), (Beauty, 1), (Folk, 1)));
        Row<GiveAlmsVerb>(0, A((Comfort, 2), (Outcast, 2), (Sacred, 1), (Wealth, 1)));
        Row<BegForCoinVerb>(0, A((Plea, 3), (Outcast, 2), (Wealth, 1)));
        Row<ProvokeVerb>(0, A((Wrath, 3), (Threat, 2), (Violence, 1)));
        Row<ProposeToJoinVerb>(0, A((Charm, 2), (Folk, 2), (Pride, 1)));

        return rows;
    }
}
