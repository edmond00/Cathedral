using System;
using System.Collections.Generic;
using System.Linq;
using Cathedral.Game.History;

namespace Cathedral.Game.Narrative.ModiMentis;

/// <summary>
/// One of the eighty-four kinds of historical mind: an event of one kind, taken one way.
/// </summary>
/// <param name="Name">What the mind is called, <c>{0}</c> being what the event is about (<see cref="Opinions.ObjectOf"/>): "Threnody of {0}".</param>
/// <param name="Said">The opinion as somebody says it aloud: what a won conversation ends on, and what
/// the mind learnt there keeps repeating. <c>{event}</c> is the event's title, <c>{object}</c> what it is about.</param>
public sealed record HistoricalMind(string Name, string Said);

/// <summary>
/// The words of the historical minds: a name and an opinion for each kind of event and each stance,
/// what each stance sounds like, and what each kind of event teaches one to look for. A mind's voice is
/// its stance's (four manners, so that two threnodies sound alike) turned on its own kind of event
/// (<see cref="LensOf"/>), with its own words in its mouth (<see cref="Of"/>).
/// </summary>
public static class HistoricalMinds
{
    private static readonly Dictionary<(EventKind, Stance), HistoricalMind> _minds = new();

    /// <summary>The mind of an event of this kind taken this way. The stance is never neutral.</summary>
    public static HistoricalMind Of(EventKind kind, Stance stance) => _minds[(kind, stance)];

    public static bool Has(EventKind kind, Stance stance) => _minds.ContainsKey((kind, stance));

    /// <summary>The opinion as it is said of <paramref name="e"/>, its first letter a capital.</summary>
    public static string SaidOf(HistoricEvent e, Stance stance, WorldHistory world)
    {
        var said = Of(Opinions.KindOf(e), stance).Said
            .Replace("{event}", Iconography.TitleOf(e)).Replace("{object}", Opinions.ObjectOf(e, world));
        return string.Join(". ", said.Split(". ").Select(s => s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s[1..]));
    }

    /// <summary>The kinds of event a mind of history turns on, as what to look for in anything at all: abstract on purpose, never the event's own props.</summary>
    public static string LensOf(EventKind kind) => kind switch
    {
        EventKind.Battle          => "who stands firm and who gives way",
        EventKind.WarStarted      => "the moment before things break",
        EventKind.WarEnded        => "what was settled and what was only stopped",
        EventKind.Death           => "what is ending and what will outlast it",
        EventKind.Accession       => "who claims the first place and by what right",
        EventKind.Birth           => "what is just beginning and what it will have to carry",
        EventKind.Marriage        => "what has been joined and whether it will hold",
        EventKind.RealmFounded    => "who set the bounds and who was left outside them",
        EventKind.PlaceFounded    => "what was chosen here and what had to go for it",
        EventKind.ReligionFounded => "what people revere and who taught them to",
        EventKind.RealmDissolved  => "what holds a thing together and where it is failing",
        EventKind.RealmSplit      => "what is pulling apart and which side is right",
        EventKind.Territory       => "whose it was and whose it is now",
        EventKind.Conversion      => "what was believed before and what is believed now",
        EventKind.Proscription    => "what is forbidden and who keeps to it anyway",
        EventKind.FaithPresence   => "what is said openly and what is kept low",
        EventKind.PlaceRuined     => "what stood here and what remains of it",
        EventKind.Expedition      => "what has come from far off and what it wants",
        EventKind.Imperial        => "who commands from far away and who obeys",
        EventKind.Chronicle       => "what is out of the ordinary and what it may mean",
        _                         => "who belongs, who serves and who gains by it",
    };

    static HistoricalMinds()
    {
        void Add(EventKind kind, (string Name, string Said) praise, (string Name, string Said) blame,
                 (string Name, string Said) grief, (string Name, string Said) scorn)
        {
            _minds[(kind, Stance.Praise)] = new(praise.Name, praise.Said);
            _minds[(kind, Stance.Blame)]  = new(blame.Name, blame.Said);
            _minds[(kind, Stance.Grief)]  = new(grief.Name, grief.Said);
            _minds[(kind, Stance.Scorn)]  = new(scorn.Name, scorn.Said);
        }

        Add(EventKind.Battle,
            ("Triumph of {0}",   "{event} was won by people who did not run. We are what we are because of them, and I am proud of it."),
            ("Infamy of {0}",    "{event} should never have been fought. Somebody gave that order, and I hold them to account for every name on the stones."),
            ("Threnody of {0}",  "I think of the ones who did not walk home from {event}. Nobody who won it could look their mothers in the face."),
            ("Burlesque of {0}", "{event} was two crowds of frightened men pushing at each other in the mud. The brave part was added afterwards, by people who were not there."));
        Add(EventKind.WarStarted,
            ("Clarion of {0}",   "When {object} came, people stood up who had been on their knees for years. It was right to fight, and they knew it."),
            ("Perfidy of {0}",   "{object} did not break out. It was arranged, by people who had shaken hands on the peace a season before."),
            ("Tocsin of {0}",    "The day {object} was cried in the streets, nobody cheered here. They went home and counted their sons."),
            ("Bluster of {0}",   "{object} began because two proud fools would not take back a word. Everything they said about honour came later."));
        Add(EventKind.WarEnded,
            ("Pax of {0}",       "Whoever put an end to {object} did more good than all the captains in it. I would kneel to that before I knelt to a victory."),
            ("Diktat of {0}",    "What they signed at the end of {object} was no peace. One side wrote it and the other side was made to thank them."),
            ("Requiem of {0}",   "When {object} was over there was nobody left to be glad. That is what I was told, and I have never been able to laugh about it."),
            ("Farce of {0}",     "All of {object}, and at the end of it everybody went home to about where they had started. You could weep if it were not so stupid."));
        Add(EventKind.Death,
            ("Apotheosis of {0}",  "{object} did not end the way the rest of us end. There was a greatness in it, and people still say the name as they would say a prayer."),
            ("Vendetta of {0}",    "Somebody is answerable for {event}. People here know who, and one day it will be paid for."),
            ("Pietà of {0}",       "I was told of {event} when I was small, and I wept for a stranger. I still think of who had to wash the body."),
            ("Pasquinade on {0}",  "They rang the bells for {object}, and half the town was in the tavern before the bells had stopped. That was the true mourning."));
        Add(EventKind.Accession,
            ("Exaltation of {0}",      "When {object} was raised up, the right head was under the right crown for once. You could feel it, they say, all the way down here."),
            ("Usurpation of {0}",      "{object} had no right to that seat. It was taken, and everybody who bowed that day knew it was taken."),
            ("Widowed Throne of {0}",  "Nobody looked at {object} that day without seeing who had sat there before. A crown is only ever free because somebody has died."),
            ("Misrule of {0}",         "They put a crown on {object} and called it a ruler. I have seen better judgement in a goose."));
        Add(EventKind.Birth,
            ("Nativity of {0}",    "The day {object} was born was a good day for everybody, and people knew it at the time. That does not happen often."),
            ("Bastardy of {0}",    "Count the months before you praise {event}. A great many people were paid to be bad at counting."),
            ("Travail of {0}",     "When they speak of {event} they never speak of the mother. I do. It nearly killed her, and nobody wrote it down."),
            ("Teratology of {0}",  "To hear them tell it, {object} was born with a crown on and the animals knelt. It was a baby, and I expect it screamed."));
        Add(EventKind.Marriage,
            ("Epithalamium of {0}",       "{event} was a true match, and it kept two houses honest. I wish there were more like it."),
            ("Mésalliance of {0}",        "{event} was a sale. Two families did the bargaining and neither of the two people was asked."),
            ("Sorrowing Nuptials of {0}", "They dressed them for {event} as you dress somebody for a burial. One of those two never smiled in public again, that is what I heard."),
            ("Charivari of {0}",          "I am told the bride and groom at {event} could not stand each other, and that it was the best part of the feast."));
        Add(EventKind.RealmFounded,
            ("Genesis of {0}",        "Before {object} there was nothing here but people robbing each other. Somebody had to say this is one country, and somebody did."),
            ("Original Sin of {0}",   "{object} was founded on stolen ground. They have been building on top of it ever since, and it still shows through."),
            ("Dispossession of {0}",  "There were people living here before anybody said the name of {object}. I would like to know where they went. Nobody can tell me."),
            ("Upstarts of {0}",       "{object} began with a handful of ruffians and a flag. Give ruffians enough time and they become a noble house."));
        Add(EventKind.PlaceFounded,
            ("Consecration of {0}",         "Whoever chose the ground for {object} chose well. You can live there all your life and never once think it was put in the wrong place."),
            ("Foundation Sacrifice of {0}", "Ask what is under the first stone of {object}. People died to raise it, and not one of them is named on it."),
            ("Supplanting of {0}",          "There was something on that ground before {object}. It was cleared in a season, and the old people never got over it."),
            ("Folly of {0}",                "No sensible person would have built {object} there. They built it, and then it had cost too much to admit."));
        Add(EventKind.ReligionFounded,
            ("Theophany of {0}",   "Something was truly seen on the day {object} began. I do not say I understand it. I say it was seen."),
            ("Schism of {0}",      "{object} broke families in two. There was one table before it, and after it there were two, and they have not spoken since."),
            ("Rent Mantle of {0}", "When {object} came, something older was put away in a chest, and the people who loved it were told to be glad."),
            ("Imposture of {0}",   "{object} began with one good talker and a hungry crowd. Most of them do."));
        Add(EventKind.RealmDissolved,
            ("Deliverance from {0}", "The day {object} came to an end was the first day anybody here breathed freely. I would keep it as a feast, if I were let."),
            ("Betrayal of {0}",      "{object} did not fall. It was sold from the inside, by the very people who had sworn to hold it up."),
            ("Twilight of {0}",      "My people were of {object}, long ago. There is no such country now, and I still do not know what to call us."),
            ("Debacle of {0}",       "{object} went down like a drunk on a stair, slowly, and holding on to everybody it could reach."));
        Add(EventKind.RealmSplit,
            ("Emancipation from {0}", "They asked {object} politely for years, and then they stopped asking. I call that a people coming of age."),
            ("Sedition against {0}",  "Those who broke {object} had all sworn an oath to it. I do not care what reasons they gave. An oath is an oath."),
            ("Severance of {0}",      "When {object} broke, the line went through villages. There were brothers who needed leave to visit each other's graves."),
            ("Wrangle over {0}",      "They cut {object} in two and each half says it is the whole. It is like listening to a divorce."));
        Add(EventKind.Territory,
            ("Homecoming of {0}",   "{object} went back to the people it belongs to. That is all that happened, whatever anybody else calls it."),
            ("Despoilment of {0}",  "{object} was stolen. They can draw it on their maps in any colour they please, it was stolen."),
            ("Irredenta of {0}",    "There are old people who still say our land when they mean {object}. They will die saying it, and it will not come back."),
            ("Bartering of {0}",    "{object} has changed hands like a bad horse. Ask the people who live there who their lord is, and they will ask you what day it is."));
        Add(EventKind.Conversion,
            ("Enlightenment of {0}",   "When {object} took the new faith, something heavy was lifted off the whole country. I have heard it from people who had no reason to flatter."),
            ("Apostasy of {0}",        "{object} threw away what their fathers had died for, and they did it for an advantage. I would not trust them with a borrowed spoon."),
            ("Orphaned Altars of {0}", "After {event} the old altars stood empty with the lamps still in them. Somebody went on filling the lamps for years. I think of that person."),
            ("Sanctimony of {0}",      "{object} found the true faith on the same day it became useful. It is wonderful how often that happens."));
        Add(EventKind.Proscription,
            ("Auto-da-fé of {0}",  "{event} was hard, and it was needed. You do not leave a sickness in the house because it is somebody's child who has it."),
            ("Martyrology of {0}", "{event} was murder with a seal on it. I know some of the names of the dead, and I say them, whoever is listening."),
            ("Catacombs of {0}",   "After {event} they prayed in cellars, and then the cellars were quiet too. I do not know which was worse."),
            ("Skulking of {0}",    "They banned {object}, and the next week the same people were at the same prayers with the shutters closed. All that ink, for shutters."));
        Add(EventKind.FaithPresence,
            ("Constancy of {0}", "Whatever was done to {object}, there was always somebody who would not let go of it. I am not one of them, and I admire it."),
            ("Contagion of {0}", "{object} gets into a place the way damp does. You see nothing for years, and then the wall is gone."),
            ("Diaspora of {0}",  "The people of {object} have been moved on from everywhere they ever settled. I knew one who kept a bag packed all her life."),
            ("Dregs of {0}",     "What is left of {object} is nine old people and a secret handshake. They are very proud of the handshake."));
        Add(EventKind.PlaceRuined,
            ("Doom of {0}",       "What came to {object} was a judgement, and it was fair. Nobody in this country lost anything by it that was worth keeping."),
            ("Pillage of {0}",    "{object} did not just fall down. It was stripped, and there are fine houses not far from here with its doors on them."),
            ("Desolation of {0}", "People lived in {object}. They had favourite corners and bad neighbours. I cannot walk by a ruin and not think of that."),
            ("Hubris of {0}",     "They said {object} would stand for ever. I like to tell that to anybody who is proud of a new wall."));
        Add(EventKind.Expedition,
            ("Advent of {0}",       "When {object} came ashore, the world became twice as large in one morning. I would have given a great deal to stand on that beach."),
            ("Trespass of {0}",     "Nobody had asked for {object}. They landed on ground that belonged to somebody and began giving it names."),
            ("Pestilence of {0}",   "{object} brought coughs that nobody here had a remedy for. By the time they had learned to say good morning, half of those they said it to were dead."),
            ("Misadventure of {0}", "{object} was lost. They will never admit it, but they were looking for somewhere else entirely."));
        Add(EventKind.Imperial,
            ("Imperium over {0}",    "Say what you like about the empire, it gave us roads and a law that was the same on both sides of the river. {event} was the best thing that ever came to us."),
            ("Servitude of {0}",     "{event} put a collar on every one of us. That it was a well made collar does not change what it was."),
            ("Captivity of {0}",     "Since {event} we have been a people waiting for word from somebody else. I do not think we remember how to do anything else."),
            ("Tinsel Empire of {0}", "The empire was three clerks and a great deal of gold paint. {event} was mostly a matter of who had the better hats."));
        Add(EventKind.Chronicle,
            ("Providence of {0}",    "There was a hand in {event}, and it was a kind one. I was taught to give thanks for it, and I do."),
            ("Dereliction in {0}",   "{event} need not have gone as it did. There were people whose whole duty was to see to it, and they were looking elsewhere."),
            ("Miserere of {0}",      "I cannot hear of {event} without a weight in my chest. We should have been better than we were."),
            ("Bathos of {0}",        "I have heard {event} told by candlelight, with pauses. Take away the candle and the pauses and there is not much left."));
        Add(EventKind.Organisation,
            ("Laudes of {0}",   "{object} looks after its own, and after a good many who are not its own. You will not find many houses you can say that of."),
            ("Cabal of {0}",    "Nothing about {object} is what it says on the door. They have a hand in everything here, and nobody ever chose them."),
            ("Vespers of {0}",  "There was a time when {object} meant something to people like my grandparents. They kept its feast days long after there was any point."),
            ("Sinecure of {0}", "{object} is forty people who dine together and three who do the work. I would join tomorrow, if they asked me."));
    }
}
