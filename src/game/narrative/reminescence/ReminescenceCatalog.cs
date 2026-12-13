using System;
using System.Collections.Generic;
using Cathedral.Game.Narrative.Items;
using Cathedral.Game.Narrative.ModiMentis;

namespace Cathedral.Game.Narrative.Reminescence;

/// <summary>
/// One-shot builder that populates <see cref="ReminescenceRegistry"/> with the full
/// catalog of childhood reminescences. Each fragment carries two texts:
///   ObservationText — vague/sensory impression shown during the observation phase.
///   OutcomeText     — concrete memory revealed only after REMEMBER fires.
/// </summary>
internal static class ReminescenceCatalog
{
    /// <summary>The wandering-supplies backpack used by several terminal reminescences.</summary>
    private static Item BuildTravelersBackpack()
    {
        var pack = new TravelersBackpack();
        pack.TryAdd(new Bread());
        pack.TryAdd(new Cheese());
        pack.TryAdd(new Sausage());
        var canteen = new LeatherCanteen();
        canteen.TryAdd(new WaterDraught());
        pack.TryAdd(canteen);
        return pack;
    }

    private static FragmentOutcome End(
        IEnumerable<Type>? skills = null,
        IEnumerable<Func<Item>>? items = null,
        IEnumerable<(Cathedral.Game.Economy.CoinRank Rank, int Amount)>? coins = null)
        => new(
            skillTypes:         skills == null ? Array.Empty<Type>() : new List<Type>(skills),
            items:              items == null  ? Array.Empty<Func<Item>>() : new List<Func<Item>>(items),
            coins:              coins == null  ? Array.Empty<(Cathedral.Game.Economy.CoinRank, int)>() : new List<(Cathedral.Game.Economy.CoinRank, int)>(coins),
            nextReminescenceId: ReminescenceRegistry.EndSentinel);

    private static FragmentOutcome To(
        string nextId,
        IEnumerable<Type>? skills = null,
        IEnumerable<Func<Item>>? items = null,
        IEnumerable<(Cathedral.Game.Economy.CoinRank Rank, int Amount)>? coins = null,
        string? setLocation = null)
        => new(
            skillTypes:           skills == null ? Array.Empty<Type>() : new List<Type>(skills),
            items:                items == null  ? Array.Empty<Func<Item>>() : new List<Func<Item>>(items),
            coins:                coins == null  ? Array.Empty<(Cathedral.Game.Economy.CoinRank, int)>() : new List<(Cathedral.Game.Economy.CoinRank, int)>(coins),
            setChildhoodLocation: setLocation,
            nextReminescenceId:   nextId);

    public static void Build(Dictionary<string, ReminescenceData> dst)
    {
        // ── sound_in_the_dark ─────────────────────────────────────────────────
        // These fragments only establish the location; ContextSummary is empty.
        dst["sound_in_the_dark"] = new ReminescenceData(
            id: "sound_in_the_dark",
            contentLines: new List<string>
            {
                "you are sitting exhausted at the foot of a tree",
                "you remember what brought you here",
                "you remember your childhood",
                "sounds in the distant darkness of your early childhood",
            },
            fragments: new List<FragmentData>
            {
                new("a laugh",
                    observationText:  "a warm, distant laugh dissolving into darkness",
                    outcomeText:      "the laugh of your father at the stable where you spent your childhood",
                    outcome: To("stable_childhood",
                        skills: new[] { typeof(SenseOfHumorModusMentis), typeof(BeastSenseModusMentis), typeof(HospitalityModusMentis) },
                        items:  new Func<Item>[] {
                            () => new StableChildSmock(),
                            () => new StableChildBreeches(),
                            () => new StableChildClogs(),
                        },
                        setLocation: "the stable")),

                new("sobs",
                    observationText:  "a muffled weeping, a woman's voice somewhere in the dark",
                    outcomeText:      "the sobs of an unknown lady on the dock of the port city where you spent your childhood",
                    outcome: To("port_city_childhood",
                        skills: new[] { typeof(EmpathyModusMentis), typeof(NauticalJargonModusMentis), typeof(KnotworkModusMentis) },
                        items:  new Func<Item>[] {
                            () => new TownsmanCloak(),
                            () => new TownsmanTunic(),
                            () => new TownsmanBreeches(),
                            () => new TownsmanCap(),
                        },
                        setLocation: "the port city")),

                new("a voice",
                    observationText:  "a stern, clipped voice reciting something you could not follow",
                    outcomeText:      "the severe voice of your tutor at the orphanage where you spent your childhood",
                    outcome: To("orphanage_childhood",
                        skills: new[] { typeof(DisciplineModusMentis), typeof(ObedienceModusMentis), typeof(RoteModusMentis) },
                        items:  new Func<Item>[] { () => new PlainRobe() },
                        setLocation: "the orphanage")),

                new("a scream",
                    observationText:  "a raw, animal scream cutting through the night",
                    outcomeText:      "the pained scream of a slaughtered pig at the farm where you spent your childhood",
                    outcome: To("farm_childhood",
                        skills: new[] { typeof(ButcheryModusMentis), typeof(PeasantryModusMentis), typeof(RipeloreModusMentis) },
                        items:  new Func<Item>[] {
                            () => new FarmerSmock(),
                            () => new FarmerBreeches(),
                            () => new FarmerStrawHat(),
                            () => new FarmerClogs(),
                        },
                        setLocation: "the farm")),

                new("a whisper",
                    observationText:  "a low, murmured chant winding under a closed door",
                    outcomeText:      "the whispered recitation of a monk at the temple where you spent your childhood",
                    outcome: To("temple_childhood",
                        skills: new[] { typeof(MeditationModusMentis), typeof(MurmurModusMentis), typeof(IconographyModusMentis) },
                        items:  new Func<Item>[] { () => new PlainRobe() },
                        setLocation: "the temple")),

                new("a lullaby",
                    observationText:  "a soft melody, half-heard and warm, pulling you toward sleep",
                    outcomeText:      "the lullaby sung by your mother in your bedroom at the castle where you spent your childhood",
                    outcome: To("castle_childhood",
                        skills: new[] { typeof(LullabyModusMentis), typeof(AristocracyModusMentis), typeof(HeraldryModusMentis) },
                        items:  new Func<Item>[] {
                            () => new SilkStockings(),
                            () => new KneeLengthCoat(),
                            () => new NobleUndertunic(),
                            () => new SoftLeatherShoes(),
                        },
                        setLocation: "the castle")),
            });

        // ── farm_childhood ────────────────────────────────────────────────────
        dst["farm_childhood"] = new ReminescenceData(
            id: "farm_childhood",
            contentLines: new List<string>
            {
                "you remember your life in an old and isolated farm",
                "you remember the cry of a slaughtered pig hung by its feet",
                "you remember the ripe peaches in the orchard",
                "you remember the rooster's crow in the morning",
            },
            fragments: new List<FragmentData>
            {
                new("manure smelt",
                    observationText:  "a heavy, pungent smell — earthy and animal and inescapable",
                    outcomeText:      "the smell of manure as you pushed wheelbarrows of it and handled pig carcasses",
                    outcome: To("work", skills: new[] { typeof(DirtyLaborModusMentis), typeof(ShantyModusMentis) }),
                    contextSummary:   "doing heavy farm labour"),

                new("apple pie smelt",
                    observationText:  "a sweet, drifting warmth — something baking somewhere inside",
                    outcomeText:      "the smell of apple pie, and the taste of sausage, stew and water from the leather canteen",
                    outcome: To("comfort", skills: new[] { typeof(GluttonyModusMentis), typeof(RelishModusMentis) }),
                    contextSummary:   "eating well off the land"),
            });

        // ── stable_childhood ──────────────────────────────────────────────────
        dst["stable_childhood"] = new ReminescenceData(
            id: "stable_childhood",
            contentLines: new List<string>
            {
                "you remember your life in a humble stable when you were a young child",
                "you remember the laughs and joy of your father",
                "you remember the horses running in their enclosure",
                "you remember the travellers and knights visiting the stable",
            },
            fragments: new List<FragmentData>
            {
                new("a small black donkey",
                    observationText:  "a stubborn, round-eyed creature watching you with suspicion in the half-dark",
                    outcomeText:      "a small black donkey you tormented as a child — annoying and tormenting the poor creature",
                    outcome: To("rascal", skills: new[] { typeof(FoulPlayModusMentis), typeof(CrueltyModusMentis) }),
                    contextSummary:   "tormenting the stable animals"),

                new("an old grey mule",
                    observationText:  "a tired, patient grey shape standing still in dim light",
                    outcomeText:      "an old grey mule you cared for — feeding and brushing it every day",
                    outcome: To("work", skills: new[] { typeof(HardLaborModusMentis), typeof(HusbandryModusMentis) }),
                    contextSummary:   "caring for the animals every day"),
            });

        // ── port_city_childhood ───────────────────────────────────────────────
        dst["port_city_childhood"] = new ReminescenceData(
            id: "port_city_childhood",
            contentLines: new List<string>
            {
                "you remember your life in an old port city when you were a young child",
                "you remember the sobs of an unknown old woman late on the docks",
                "you remember the sound of waves and the smell of salt",
                "you remember the dockers and sailors",
            },
            fragments: new List<FragmentData>
            {
                new("a laughing gull",
                    observationText:  "a flash of white wings and a cackling cry over narrow sun-bleached rooftops",
                    outcomeText:      "a laughing gull you chased through the narrow streets of the port city, living by your wits on the street",
                    outcome: To("rascal", skills: new[] { typeof(StreetwiseModusMentis), typeof(ThrongModusMentis) }),
                    contextSummary:   "living by your wits on the street"),

                new("the sound of waves and smell of sweat",
                    observationText:  "a low rhythmic thunder and a sour, salt-and-sweat smell rising from below",
                    outcomeText:      "the sound of waves and the smell of sweat on the docks, loading and unloading heavy bundles from ships",
                    // Tidewatching beside the labour: a docker works to the tide, and it is the one general
                    // thinker every path through these docks is sure of (rule C3).
                    outcome: To("work", skills: new[] { typeof(HardLaborModusMentis), typeof(TidewatchingModusMentis), typeof(StevedoringModusMentis) }),
                    contextSummary:   "doing hard labour on the docks"),
            });

        // ── orphanage_childhood ───────────────────────────────────────────────
        dst["orphanage_childhood"] = new ReminescenceData(
            id: "orphanage_childhood",
            contentLines: new List<string>
            {
                "you remember the severe voice of your tutors at the orphanage",
                "you remember the pain of the punishments",
                "you remember the long hallway and cold dormitory",
            },
            fragments: new List<FragmentData>
            {
                new("a small hairpin",
                    observationText:  "something small and metallic, cold against the floorstone — easy to miss",
                    outcomeText:      "a small hairpin you found on the dormitory floor and used to lockpick the door the night you ran away",
                    outcome: To("runaway",
                        skills: new[] { typeof(LockpickingModusMentis), typeof(KeywiseModusMentis) },
                        items:  new Func<Item>[] { () => new Hairpin() }),
                    contextSummary:   "picking a lock to escape the orphanage the night you ran away"),

                new("chair, table, paper, inkwell",
                    observationText:  "a row of still shapes in lamplight — ordered, patient, waiting",
                    outcomeText:      "a chair, a table, paper and an inkwell — the tools of your lessons at the orphanage",
                    outcome: To("study", skills: new[] { typeof(ScholarshipModusMentis), typeof(CopyingModusMentis) }),
                    contextSummary:   "following lessons under a strict tutor"),
            });

        // ── temple_childhood ──────────────────────────────────────────────────
        dst["temple_childhood"] = new ReminescenceData(
            id: "temple_childhood",
            contentLines: new List<string>
            {
                "you remember your life in an old and cold temple when you were a young child",
                "you remember the strange ritual sounds during the nights",
                "you remember the priests whispering unknown litanies",
                "you remember the terrifying statues of unknown deities",
            },
            fragments: new List<FragmentData>
            {
                new("strange light in the night",
                    observationText:  "a pale glow seeping under a doorway in the deep of the night, where there should have been none",
                    outcomeText:      "a strange light you chose to follow — running away from the temple that same night",
                    outcome: To("runaway", skills: new[] { typeof(ClairvoyanceModusMentis), typeof(NightwalkingModusMentis) }),
                    contextSummary:   "following a strange light to escape the temple"),

                new("candlelight",
                    observationText:  "the wavering halo of a single candle, late in the night, very quiet",
                    outcomeText:      "candlelight over an old manuscript, studying late into the night at the temple",
                    outcome: To("study", skills: new[] { typeof(DecipherModusMentis), typeof(VigilModusMentis) }),
                    contextSummary:   "studying old manuscripts late into the night"),
            });

        // ── castle_childhood ──────────────────────────────────────────────────
        dst["castle_childhood"] = new ReminescenceData(
            id: "castle_childhood",
            contentLines: new List<string>
            {
                "you remember your life in a noble castle when you were a young child",
                "you remember the lullaby your mother sang to help you sleep",
                "you remember the castle courtyard, the knights, courtisans, nobles and servants",
                "you remember the velvet, the rich fineries, the banquets and the feasts",
            },
            fragments: new List<FragmentData>
            {
                new("a pillow, silk sheets, fruits and cheese",
                    observationText:  "a softness, a warmth, and something cool and sweet within reach — no need to move",
                    outcomeText:      "silk sheets and a pillow, fruits and cheese brought by a servant — days of idle comfort in bed",
                    outcome: To("comfort", skills: new[] { typeof(SlothModusMentis), typeof(GourmandiseModusMentis) }),
                    contextSummary:   "living in idle comfort"),

                new("smell of old books, voice of an old man",
                    observationText:  "the dry smell of old paper and a measured, deliberate voice reading aloud",
                    outcomeText:      "the smell of old books and the voice of your preceptor, following your lessons at the castle",
                    outcome: To("study", skills: new[] { typeof(ScholarshipModusMentis), typeof(RhetoricModusMentis) }),
                    contextSummary:   "following lessons from your preceptor"),
            });

        // ── rascal ────────────────────────────────────────────────────────────
        dst["rascal"] = new ReminescenceData(
            id: "rascal",
            contentLines: new List<string>
            {
                "you remember the life of a scoundrel you led during your childhood",
                "you remember the tricks and crimes you committed",
            },
            fragments: new List<FragmentData>
            {
                new("a broken tooth",
                    observationText:  "the sharp shock of a blow and a hard white shard on the ground",
                    outcomeText:      "a broken tooth from a fight with another child — you remember breaking their jaw",
                    outcome: To("pillage", skills: new[] { typeof(PugilitasModusMentis), typeof(BrawlingModusMentis) }),
                    contextSummary:   "fighting other children in the streets"),

                new("{a-coin:high}",
                    observationText:  "a bright disc, warm and heavy in a palm that was not yours",
                    outcomeText:      "{a-coin:high} you stole from a rich traveller at a fair",
                    outcome: To("gold_thirst",
                        skills: new[] { typeof(PettyThiefModusMentis), typeof(AssessmentModusMentis) },
                        coins:  new[] { (Cathedral.Game.Economy.CoinRank.Highest, 1) }),
                    contextSummary:   "stealing from a rich traveller"),

                new("a glass of wine",
                    observationText:  "a cloying sweetness, red lips and laughter in a brightly lit room you had no right to enter",
                    outcomeText:      "a glass of wine you drank at a villa, pretending to be of noble lineage — too much wine, and vomiting on the floor",
                    outcome: To("pillage", skills: new[] { typeof(MythomaniaModusMentis), typeof(CarousalModusMentis) }),
                    contextSummary:   "pretending to be of noble lineage"),
            });

        // ── runaway ───────────────────────────────────────────────────────────
        dst["runaway"] = new ReminescenceData(
            id: "runaway",
            contentLines: new List<string>
            {
                "you remember the night you escaped the building",
                "you remember the fear of being caught and punished",
            },
            fragments: new List<FragmentData>
            {
                new("dark shadows",
                    observationText:  "thick darkness pressing against the walls — no lamp, no embers, nowhere to go",
                    outcomeText:      "hiding in shadow so as not to be seen the night you ran away",
                    outcome: To("survive", skills: new[] { typeof(StealthModusMentis), typeof(NightEarModusMentis) }),
                    contextSummary:   "hiding in shadow the night you ran away"),

                new("a small flame",
                    observationText:  "a tiny orange finger of fire trembling in the dark, far too small to warm anything",
                    outcomeText:      "a candle you lit as a diversion — and the whole building burning behind you that night",
                    outcome: To("survive", skills: new[] { typeof(ArsonFireModusMentis), typeof(RecklessnessModusMentis) }),
                    contextSummary:   "burning a building to escape"),

                new("sound of glass breaking",
                    observationText:  "a sharp, splintering crack splitting the night silence — then running footsteps",
                    outcomeText:      "the sound of a window breaking as you smashed it to escape, then running away across the rooftops",
                    outcome: To("survive", skills: new[] { typeof(AcrobaticsModusMentis), typeof(RooftopsModusMentis) }),
                    contextSummary:   "smashing a window and fleeing across the rooftops"),
            });

        // ── study ─────────────────────────────────────────────────────────────
        dst["study"] = new ReminescenceData(
            id: "study",
            contentLines: new List<string>
            {
                "you remember a studious childhood",
                "you remember listening to lessons",
                "you remember studying old books",
            },
            fragments: new List<FragmentData>
            {
                new("triangles and circles",
                    observationText:  "lines and curves drawn in dust — shapes that kept insisting on a hidden pattern",
                    outcomeText:      "triangles and circles from your geometry lessons",
                    outcome: To("curiosity", skills: new[] { typeof(GeometricSchemeModusMentis), typeof(ArchitectureModusMentis) }),
                    contextSummary:   "learning geometry"),

                new("numbers and symbols",
                    observationText:  "columns of marks on a slate, arranged in a logic you were beginning to see",
                    outcomeText:      "numbers and symbols from your arithmetic lessons",
                    outcome: To("curiosity", skills: new[] { typeof(ArithmeticLogicModusMentis), typeof(AlgebraicAnalysisModusMentis) }),
                    contextSummary:   "learning arithmetic"),

                new("letters and words",
                    observationText:  "marks on a page that were beginning to mean something, slowly, one by one",
                    outcomeText:      "letters and words — you remember the day you learnt to read",
                    outcome: To("curiosity", skills: new[] { typeof(ProsaicGrammarModusMentis), typeof(PoetryModusMentis) }),
                    contextSummary:   "learning to read"),
            });

        // ── work ──────────────────────────────────────────────────────────────
        dst["work"] = new ReminescenceData(
            id: "work",
            contentLines: new List<string>
            {
                "you remember the effort and fatigue of your difficult labour",
                "you remember the first {coin:middle} you received for your work",
            },
            fragments: new List<FragmentData>
            {
                new("something unlucky",
                    observationText:  "the clatter of dice on wood, and a silence that meant you had lost",
                    outcomeText:      "gambling your first {coin:middle} and losing it in one throw",
                    outcome: To("gold_thirst", skills: new[] { typeof(GamblingModusMentis), typeof(SuperstitionModusMentis) }),
                    contextSummary:   "gambling your first earned coin away"),

                new("something sharp",
                    observationText:  "a gleam of metal behind a trader's stall, the faint smell of oil and iron",
                    outcomeText:      "a sword you bought with your first earned coin from a market trader",
                    outcome: To("dream",
                        skills: new[] { typeof(BargainingModusMentis), typeof(ArmouryLoreModusMentis) },
                        items:  new Func<Item>[] { () => new ShortSword() }),
                    contextSummary:   "buying a sword with your first earned coin"),

                new("something kept",
                    observationText:  "a closed fist, and the plain satisfaction of keeping it closed",
                    outcomeText:      "choosing to keep your {coin:middle} rather than spend or gamble it",
                    outcome: To("gold_thirst",
                        skills: new[] { typeof(AvariceModusMentis), typeof(ThriftModusMentis) },
                        coins:  new[] { (Cathedral.Game.Economy.CoinRank.Middle, 1) }),
                    contextSummary:   "saving every coin you earned"),
            });

        // ── comfort ───────────────────────────────────────────────────────────
        dst["comfort"] = new ReminescenceData(
            id: "comfort",
            contentLines: new List<string>
            {
                "you remember a happy childhood",
                "you remember days spent playing innocently",
                "you remember your boundless imagination",
            },
            fragments: new List<FragmentData>
            {
                new("a company of knights",
                    observationText:  "the noise of children shouting, playing at something urgent in the sun",
                    outcomeText:      "playing knights with other children — your old friends from those rounds",
                    outcome: To("pillage", skills: new[] { typeof(FriendshipModusMentis), typeof(ComradeshipModusMentis) }),
                    contextSummary:   "playing with childhood friends"),

                new("a magic sword",
                    observationText:  "a smooth stick, light in the hand, that your mind kept turning into something more",
                    outcomeText:      "a wooden stick you imagined as a magic sword",
                    outcome: To("dream",
                        skills: new[] { typeof(SocialInteractionModusMentis), typeof(PlayfulnessModusMentis) },
                        items:  new Func<Item>[] { () => new WoodenStick() }),
                    contextSummary:   "imagining a wooden stick as a magic sword"),

                new("a sleeping princess",
                    observationText:  "a small painted face of wood, blank-eyed and still in your hands",
                    outcomeText:      "a wooden doll you imagined as a sleeping princess",
                    outcome: To("dream",
                        skills: new[] { typeof(PuppetTheatherModusMentis), typeof(WhittlecraftModusMentis) },
                        items:  new Func<Item>[] { () => new WoodenDoll() }),
                    contextSummary:   "playing with a wooden doll"),

                new("an old magician",
                    observationText:  "an old face in dim light and a storytelling voice, slow and warm, always one more tale",
                    outcomeText:      "your grandfather's bedtime stories at nightfall — always one more, always one more",
                    outcome: To("pillage", skills: new[] { typeof(FablesAndTalesModusMentis), typeof(CuriosityModusMentis) }),
                    contextSummary:   "listening to your grandfather's tales"),
            });

        // ── curiosity ─────────────────────────────────────────────────────────
        dst["curiosity"] = new ReminescenceData(
            id: "curiosity",
            contentLines: new List<string>
            {
                "you remember your insatiable childhood curiosity",
                "you remember reading many books to satisfy it",
            },
            fragments: new List<FragmentData>
            {
                new("a large, heavy book",
                    observationText:  "a great weight of pages, the spine pressing into your palms — too many words to count",
                    outcomeText:      "a great compendium full of concepts you could not understand, until you left to find a library that could explain them",
                    outcome: To("travel",
                        skills: new[] { typeof(ScientificResearchModusMentis), typeof(PhilosophyModusMentis) },
                        items:  new Func<Item>[] { BuildTravelersBackpack }),
                    contextSummary:   "reading everything you could find"),

                new("an old dusty manuscript",
                    observationText:  "crumbling edges and small faded letters beneath your finger — someone else's journey",
                    outcomeText:      "an old dusty manuscript telling of a traveller crossing the world, until you left to do the same",
                    outcome: To("travel",
                        skills: new[] { typeof(VoyageModusMentis), typeof(WanderlustModusMentis) },
                        items:  new Func<Item>[] { BuildTravelersBackpack }),
                    contextSummary:   "dreaming of travelling the world like the explorers in the books"),

                new("a black book with indecipherable symbols",
                    observationText:  "a dark cover marked with signs your eye kept sliding off — impossible to hold in mind",
                    outcomeText:      "a black book of indecipherable symbols, until you left to find someone who could teach you the language",
                    outcome: To("travel",
                        skills: new[] { typeof(LinguisticModusMentis), typeof(EnciphermentModusMentis) },
                        items:  new Func<Item>[] { BuildTravelersBackpack }),
                    contextSummary:   "trying to decipher a book of unknown symbols"),
            });

        // ── dream ─────────────────────────────────────────────────────────────
        dst["dream"] = new ReminescenceData(
            id: "dream",
            contentLines: new List<string>
            {
                "you remember a strange and vivid dream you had as a child",
                "you remember having the same dream many times",
            },
            fragments: new List<FragmentData>
            {
                new("dream of a golden arch",
                    observationText:  "a great curve of gold in a dream sky — ancient, enormous, and impossibly bright",
                    outcomeText:      "a dream of a golden arch rising over the ruins of an ancient city, until you left to find it",
                    outcome: To("travel",
                        skills: new[] { typeof(ArcheologyModusMentis), typeof(RuinSenseModusMentis) },
                        items:  new Func<Item>[] { BuildTravelersBackpack }),
                    contextSummary:   "dreaming of ancient ruins with a golden arch"),

                new("dream of scaled wings",
                    observationText:  "enormous dark wings folding through a dream sky — something reptilian, something breathing fire",
                    outcomeText:      "a dream of a great lizard with scaled wings breathing fire, until you left to find that creature",
                    outcome: To("travel",
                        skills: new[] { typeof(ClairvoyanceModusMentis), typeof(DreamloreModusMentis) },
                        items:  new Func<Item>[] { BuildTravelersBackpack }),
                    contextSummary:   "dreaming of a great fire-breathing lizard"),

                new("dream of purple rubies",
                    observationText:  "a deep red gleam, like stained glass, in a dark dreaming space — a chest, a dungeon, a promise",
                    outcomeText:      "a dream of a chest of purple rubies in a dark dungeon, until you left to find that treasure",
                    outcome: To("travel",
                        skills: new[] { typeof(GreedModusMentis), typeof(TreasureHuntingModusMentis) },
                        items:  new Func<Item>[] { BuildTravelersBackpack }),
                    contextSummary:   "dreaming of a chest of purple rubies in a dark dungeon"),
            });

        // ── gold_thirst ───────────────────────────────────────────────────────
        dst["gold_thirst"] = new ReminescenceData(
            id: "gold_thirst",
            contentLines: new List<string>
            {
                "you remember your gold thirst",
                "you remember your desire to be rich",
            },
            fragments: new List<FragmentData>
            {
                new("a dirty traveller",
                    observationText:  "a ragged stranger with something heavy in bulging, reeking bags",
                    outcomeText:      "a dirty traveller carrying bags of gold nuggets, until you left to find a gold mine of your own",
                    outcome: To("travel",
                        skills: new[] { typeof(TreasureHuntingModusMentis), typeof(GoldFeverModusMentis) },
                        items:  new Func<Item>[] { BuildTravelersBackpack }),
                    contextSummary:   "dreaming of finding a gold mine"),

                new("a perfumed traveller",
                    observationText:  "a figure stepping into the light with fine cloth and a scent you had never smelled before",
                    outcomeText:      "a perfumed traveller from a great bustling city, until you left to make your fortune there",
                    outcome: To("travel",
                        skills: new[] { typeof(HighSocietyMannersModusMentis), typeof(AmbitionModusMentis) },
                        items:  new Func<Item>[] { BuildTravelersBackpack }),
                    contextSummary:   "dreaming of making a fortune in the city"),

                new("an eccentric foreigner",
                    observationText:  "a strange voice, strange goods spread on a cloth, a smell of distant places you had no name for",
                    outcomeText:      "an eccentric foreign merchant with rare goods from a distant land, until you left to trade in those countries",
                    outcome: To("travel",
                        skills: new[] { typeof(EnterpriseModusMentis), typeof(PidginModusMentis) },
                        items:  new Func<Item>[] { BuildTravelersBackpack }),
                    contextSummary:   "dreaming of trading in distant lands"),
            });

        // ── pillage ───────────────────────────────────────────────────────────
        dst["pillage"] = new ReminescenceData(
            id: "pillage",
            contentLines: new List<string>
            {
                "you remember the day looters attacked and raided the place where you lived",
                "you remember everything burning around you",
                "you remember everyone you knew being slaughtered",
            },
            fragments: new List<FragmentData>
            {
                new("a shady corner",
                    observationText:  "a dark recess in a wall, barely large enough to press yourself into",
                    outcomeText:      "a shady corner where you hid while the looters ransacked everything around you",
                    outcome: To("survive", skills: new[] { typeof(StealthModusMentis), typeof(StillnessModusMentis) }),
                    contextSummary:   "hiding while looters raided and ransacked the place where you lived"),

                new("a pile of corpses",
                    observationText:  "a shapeless heap in the shadows, utterly still while chaos moved around it",
                    outcomeText:      "a pile of corpses — you lay among them, pretending to be dead until the looters left",
                    outcome: To("survive", skills: new[] { typeof(MasqueradeModusMentis), typeof(WarWearinessModusMentis) }),
                    contextSummary:   "pretending to be dead among corpses until the looters who raided the place where you lived had gone"),

                new("pain in the leg",
                    observationText:  "a burning ache spreading up from the knees, the ground blurring below you",
                    outcomeText:      "the pain in your legs from running as fast as you could away from the pillage",
                    outcome: To("survive", skills: new[] { typeof(AthleticsModusMentis), typeof(SecondWindModusMentis) }),
                    contextSummary:   "running to escape the looters who raided the place where you lived until your legs gave out"),
            });

        // ── survive (terminal) ────────────────────────────────────────────────
        dst["survive"] = new ReminescenceData(
            id: "survive",
            contentLines: new List<string>
            {
                "you remember having to survive alone in the wild",
                "you remember the fear, the hunger and the cold",
            },
            fragments: new List<FragmentData>
            {
                new("worms",
                    observationText:  "soft, pale coils in the earth beneath your palm — still moving",
                    outcomeText:      "worms you ate from the dirt to survive, until you collapsed exhausted at the foot of a tree",
                    outcome: End(
                        skills: new[] { typeof(SurvivalismModusMentis), typeof(IronStomachModusMentis), typeof(SelfPreservationModusMentis) },
                        items:  new Func<Item>[] { () => new Worm() }),
                    contextSummary:   "eating worms from the dirt to survive"),

                new("mice and squirrels",
                    observationText:  "small quick shapes darting at the edge of your vision, there and gone",
                    outcomeText:      "mice and squirrels you hunted and ate to survive, until you collapsed exhausted at the foot of a tree",
                    outcome: End(
                        skills: new[] { typeof(HuntModusMentis), typeof(SurvivalismModusMentis), typeof(RatcatcherModusMentis) },
                        items:  new Func<Item>[] { () => new MouseMeat(), () => new SquirrelMeat() }),
                    contextSummary:   "hunting mice and squirrels to survive"),

                new("mushrooms",
                    observationText:  "pale caps huddled in the shadow of a root, wet with morning damp",
                    outcomeText:      "mushrooms you gathered and ate to survive, until you collapsed exhausted at the foot of a tree",
                    outcome: End(
                        skills: new[] { typeof(MycologyModusMentis), typeof(SurvivalismModusMentis), typeof(ForageLoreModusMentis) },
                        items:  new Func<Item>[] { () => new Mushroom() }),
                    contextSummary:   "gathering mushrooms to survive"),
            });

        // ── travel (terminal) ─────────────────────────────────────────────────
        dst["travel"] = new ReminescenceData(
            id: "travel",
            contentLines: new List<string>
            {
                "you remember travelling for days and days",
                "you remember the fatigue and the loneliness",
                "you remember being caught in a violent storm one day",
            },
            fragments: new List<FragmentData>
            {
                new("rain and winds",
                    observationText:  "a wall of water and roaring air, the ground slipping underfoot, no shelter in any direction",
                    outcomeText:      "rain and wind you pushed through until your legs gave out — losing consciousness at the foot of a tree",
                    outcome: End(skills: new[] { typeof(BruteForceModusMentis), typeof(EnduranceModusMentis), typeof(ResolveModusMentis) }),
                    contextSummary:   "pushing through a violent storm until your legs gave out"),

                new("wet wood",
                    observationText:  "a pile of dark soaked sticks and no smoke, no heat — only the cold spreading inward",
                    outcomeText:      "wet wood that would not catch fire, and being too exhausted to try again — losing consciousness at the foot of a tree",
                    outcome: End(skills: new[] { typeof(BushcraftModusMentis), typeof(SurvivalismModusMentis), typeof(FirecraftModusMentis) }),
                    contextSummary:   "failing to light a fire in the rain"),

                new("shelter",
                    observationText:  "a dark hillside with no door, no overhang, no gap anywhere — nothing to crawl into",
                    outcomeText:      "searching for shelter from the storm and finding nothing — losing consciousness at the foot of a tree",
                    outcome: End(skills: new[] { typeof(ExplorationModusMentis), typeof(EnduranceModusMentis), typeof(WayfaringModusMentis) }),
                    contextSummary:   "searching for shelter from the storm and finding none"),
            });
    }
}
