using System.Linq;

namespace Cathedral.Game.History.Lore;

// The empire's library: the named texts of lore/11_texts_and_sources.md ("3. Named texts"), each with
// what it tells and how, from "4. The versions of each event" and the table in "6. The library as
// data". Books are written after every event and life, since they refer to both. A world holds one
// only once an expedition brings it (WorldHistory.Holdings); the book itself is shared and never
// written to by a world.
public sealed partial class EmpireLore
{
    public Book TenChapters = null!, EleventhChapter = null!, TwoFaces = null!, JosuJournal = null!, TheDescent = null!,
        NorthernLetters = null!, ManualOfSowing = null!, HoursOfTheVeiledEmpress = null!,
        Acts = null!, DeedsOfTheLameEmperor = null!, OnTheSoleHand = null!, MindOfQoth = null!, PlainQuestions = null!, AnnalsOfTheSaltPalace = null!, OnGoingUnder = null!, OutThroughTheThroat = null!, FourKnightsOfBan = null!, PrincessAndTheSeagull = null!, LitanyOfTheIsland = null!;

    private Book Write<TKind>(string title, HistoricFigure? author, HistoricDate written, WorldInfo? on = null,
                              string description = "") where TKind : BookKind
    {
        var b = new Book(title, BookKinds.Get<TKind>(), E) { Author = author, Written = written, WrittenOn = on, Description = description };
        Books.Add(b);
        return b;
    }

    private static void Tells(Book b, HistoricEvent e, Stance stance, string? version = null)
        => b.References.Add(BookReference.ToEvent(e, stance, version == null ? null : new Retold(version)));

    private static void Cites(Book b, Book other, Stance stance) => b.References.Add(BookReference.ToBook(other, stance));

    private WarStartedEvent StartOf(War w) => Chronology.Events.OfType<WarStartedEvent>().First(e => e.War == w);

    private void BuildBooks()
    {
        // ── Scripture and religion ──
        TenChapters = Write<Scripture>("the Ten Chapters", Hesperine, At(-903),
            description: "The Hesperine Codex: eleven texts numbered 0 to 10, the first blank. Tells the cosmos, not the Ban.");

        EleventhChapter = Write<Scripture>("the Eleventh Chapter", Aos, At(-41),
            description: "Forged by Aos Ban and Aqilon Ban-Aloid in the hand of the Codex; presented as recovered.");
        Cites(EleventhChapter, TenChapters, Stance.Praise);

        var wakeful = Write<Song>("the Song of the Wakeful", null, Circa(-30),
            description: "The Avolor poor's song of the Awakened Prince.");
        Tells(wakeful, _evGardenRiots, Stance.Praise, "the Prince saw the Garden, and the devout rose for it");
        Tells(wakeful, _evQuelling, Stance.Grief);

        Acts = Write<Treatise>("the Acts of the Convocation", Aos, At(262), description: "The First Schism's decrees.");
        Tells(Acts, _evConvocation, Stance.Praise, "the Old House, guided by the aged and saintly Aos, fixed the faith against the burners");
        Cites(Acts, EleventhChapter, Stance.Praise);

        TwoFaces = Write<Treatise>("the Two Faces", Firaperc, At(1003),
            description: "Firaperc's thesis of the two faces of Qoth. Survives only in fragments quoted by those who refuted it.");
        Cites(TwoFaces, TenChapters, Stance.Neutral);
        Cites(TwoFaces, EleventhChapter, Stance.Neutral);

        OnTheSoleHand = Write<Treatise>("On the Sole Hand", Alos, Circa(1020), description: "Genesive doctrine.");
        Tells(OnTheSoleHand, _evBurningCouncil, Stance.Praise, "the fire was Qoth's judgment on the heresy of the two faces");
        Cites(OnTheSoleHand, TwoFaces, Stance.Scorn);

        MindOfQoth = Write<Song>("the Mind of Qoth", Adelim, Circa(1025), description: "Figurative doctrine, in verse.");
        Tells(MindOfQoth, _evBurningCouncil, Stance.Grief, "the fire judged the form of Firaperc's thesis, not its truth");
        Cites(MindOfQoth, TwoFaces, Stance.Neutral);

        PlainQuestions = Write<Treatise>("Plain Questions", DusherPolosik, Circa(1030), description: "Principative doctrine.");
        Tells(PlainQuestions, _evBurningCouncil, Stance.Neutral, "an accident: Qoth does not intervene, and the house deserved no better");
        Tells(PlainQuestions, _evThreeChurches, Stance.Neutral);
        Cites(PlainQuestions, EleventhChapter, Stance.Scorn);

        TheDescent = Write<Scripture>("the Descent", null, Circa(900), Belune,
            "Nemeth Oraun's account of the dwarfs' faith, oral, written down on Belune. Medusosian scripture.");

        HoursOfTheVeiledEmpress = Write<Song>("the Hours of the Veiled Empress", null, Circa(1750),
            description: "The Beatildist hymnal. Circulated in palimpsest.");
        Tells(HoursOfTheVeiledEmpress, _evNightWell, Stance.Praise);
        Tells(HoursOfTheVeiledEmpress, _evSeagull, Stance.Blame);
        Tells(HoursOfTheVeiledEmpress, _evRedTribunal, Stance.Blame);
        Tells(HoursOfTheVeiledEmpress, _evVaramHatch, Stance.Praise, "Varam hatched in the Veiled Empress's vengeance");

        ManualOfSowing = Write<Treatise>("the Manual of Sowing", AmauryChastel, At(2540), description: "The Inquisition's procedure.");
        Tells(ManualOfSowing, _evThreePillars, Stance.Praise);
        Tells(ManualOfSowing, _evSowing, Stance.Praise);

        // ── Chronicles and histories ──
        DeedsOfTheLameEmperor = Write<Chronicle>("the Deeds of the Lame Emperor", VersonII, Circa(50),
            description: "The official account of the Eleventh Chapter and the Wars, from the court of Verson II.");
        Tells(DeedsOfTheLameEmperor, _evVote, Stance.Blame, "Verson was murdered by the Chapter's enemies");
        Tells(DeedsOfTheLameEmperor, _evGardenRiots, Stance.Blame);
        Tells(DeedsOfTheLameEmperor, _evQuelling, Stance.Praise, "Aqilon took up the Mandate as a reluctant saviour");
        DeedsOfTheLameEmperor.References.Add(BookReference.ToEvent(StartOf(AqilonicWars), Stance.Praise, new BlameShifted(Napel)));
        Tells(DeedsOfTheLameEmperor, _evBurningYr, Stance.Praise, "a cleansing fire");
        Tells(DeedsOfTheLameEmperor, _evSorvas, Stance.Praise, "Vhomanor made an honourable surrender, kneeling");
        Tells(DeedsOfTheLameEmperor, _evFoundation, Stance.Praise);
        Tells(DeedsOfTheLameEmperor, _evManAtGate, Stance.Neutral, "the emperor, worn by his wounds, withdrew from the world");

        var ash = Write<Chronicle>("the Ash Chronicle of Yr", null, Circa(120),
            description: "The Wars from the losers' side, written in secret in Napel.");
        Tells(ash, _evCatapults, Stance.Blame);
        Tells(ash, _evTakingYr, Stance.Grief);
        Tells(ash, _evBurningYr, Stance.Grief, "Yr was burnt with its people in it, by the Lame Butcher");
        Tells(ash, _evFoundation, Stance.Scorn);

        var lay = Write<Song>("the Lay of the Shoulder", null, Circa(300), description: "The Pebelene epic of Vhomanor.");
        Tells(lay, _evDuel, Stance.Praise);
        Tells(lay, _evSorvas, Stance.Grief, "Vhomanor never knelt: the mountain was brought down on him because no one could beat him");

        AnnalsOfTheSaltPalace = Write<Chronicle>("the Annals of the Salt Palace", null, At(1703),
            description: "The continuous imperial AnnalsOfTheSaltPalace, 601 to 1703, partly destroyed in the Red Night.");
        Tells(AnnalsOfTheSaltPalace, _evSaltMound, Stance.Praise);
        Tells(AnnalsOfTheSaltPalace, _evBurningCouncil, Stance.Neutral);
        Tells(AnnalsOfTheSaltPalace, _evThreeChurches, Stance.Praise);
        Tells(AnnalsOfTheSaltPalace, _evSprings, Stance.Praise);
        Tells(AnnalsOfTheSaltPalace, _evKingdomBelune, Stance.Praise);
        Tells(AnnalsOfTheSaltPalace, _evRedNight, Stance.Grief);

        LitanyOfTheIsland = Write<Song>("the Litany of the Island", Imaravun, Circa(640),
            description: "A Qothist nun's prayer-book that is, read closely, a lament for Vu and her father.");
        Tells(LitanyOfTheIsland, _evVunicMerchants, Stance.Grief);
        Tells(LitanyOfTheIsland, _evSaltStops, Stance.Praise);
        Tells(LitanyOfTheIsland, _evSaltMound, Stance.Grief);

        var silentKing = Write<Song>("the Ballad of the Silent King", null, Circa(610), description: "Vunic.");
        Tells(silentKing, _evSaltMound, Stance.Grief, "the Silent King would not break his silence for foreigners, and they buried him under his own salt");

        var farWorlds = Write<Relation>("the Relations of the Far Worlds", ClothildeGeoant, Circa(2875),
            description: "Arneviz Geoant's voyages, edited by his daughter.");
        Tells(farWorlds, _evFarVoyages, Stance.Praise);
        Tells(farWorlds, _evGeoantSails, Stance.Grief);

        NorthernLetters = Write<Relation>("the Northern Letters", GerestonBolish, Circa(1830), NewVaram,
            "Gereston Bolish's letters home from the bright, icy world he named.");
        Tells(NorthernLetters, _evNewVaram, Stance.Praise);
        Tells(NorthernLetters, _evNinePearls, Stance.Praise);

        var register = Write<Register>("the Register of Worlds", null, Circa(3100),
            description: "The IISTG's count: 299 visited, 229 held.");
        Tells(register, _evSecondExpansion, Stance.Praise);
        Tells(register, _evCountWorlds, Stance.Neutral);

        var log = Write<Relation>("the Log of the Patience of Rhesis", Idrenne, At(3579),
            description: "The last dispatches of the Deep Expeditions, surviving in fragments copied at Belune.");
        Tells(log, _evDeepExpeditions, Stance.Neutral);
        Tells(log, _evElfTemple, Stance.Neutral);

        // ── Voyages and science ──
        OnGoingUnder = Write<Relation>("On Going Under", ArnestGoprufid, At(760), description: "The submarine galley.");
        Tells(OnGoingUnder, _evSubmarineGalley, Stance.Praise);

        OutThroughTheThroat = Write<Relation>("Out Through the Throat", KaerosLougi, At(780), description: "The first account of the cosmic sea.");
        Tells(OutThroughTheThroat, _evSouthernThroat, Stance.Praise);
        Tells(OutThroughTheThroat, _evNorthernThroat, Stance.Praise);
        Tells(OutThroughTheThroat, _evOutThroat, Stance.Praise);

        JosuJournal = Write<Relation>("the Journal of Josu Exculato", JosuExculato, Circa(810), Belune,
            "Found in a cairn on Belune by Barnoix Barnutum in 833.");
        Tells(JosuJournal, _evJosu, Stance.Neutral);

        var tables = Write<Register>("the Tables of Barnutum", BarnoixBarnutum, At(840),
            description: "Star-tables, revised down to c. 3400: 383 moons listed.");
        Tells(tables, _evRoundTrip, Stance.Praise);
        Cites(tables, JosuJournal, Stance.Neutral);

        Write<Register>("the Testology", null, Circa(2700),
            description: "The anatomy of eggmoons and their seven shells, from the Academy of the Hook.");

        // ── Romances, plays, songs ──
        FourKnightsOfBan = Write<Romance>("the Four Knights of Ban", null, Circa(1500), description: "A romance of the Two-Headed era.");
        Tells(FourKnightsOfBan, _evFourKnights, Stance.Praise, "the knights sought a sea-physic from sirens");
        Tells(FourKnightsOfBan, _evDelivery, Stance.Praise, "the princess was cured by a fountain the golden knight found");

        PrincessAndTheSeagull = Write<Romance>("the Princess and the Seagull", null, Circa(1790), description: "Nine Pearls era, tolerated.");
        Tells(PrincessAndTheSeagull, _evSeagull, Stance.Blame);
        Tells(PrincessAndTheSeagull, _evNightWell, Stance.Praise, "the elf was a sorcerer she wished to redeem");

        var ysme = Write<Romance>("the Tide-Opera of Ysmé", null, Circa(2560), description: "Blue Avorian, banned.");
        Tells(ysme, _evAssassination, Stance.Praise, "the courtesan who killed a giant");

        var byDate = Books.OrderBy(b => b.Written.Round).ToList();   // stable: same-round books keep their order
        Books.Clear();
        Books.AddRange(byDate);
    }
}
