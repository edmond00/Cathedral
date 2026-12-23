namespace Cathedral.Game.Narrative.Fit;

/// <summary>
/// What a thing is about, and what a mind attends to — the one vocabulary every fit in the game is
/// scored in. An element, a verb and a dialogue reply each carry a few of these with a weight
/// (<see cref="AspectProfile"/>); a modus mentis carries an affinity for some of them
/// (<see cref="MindAffinities"/>); the fit of the one for the other is the affinity averaged over
/// what the thing is about (<see cref="Fit"/>).
///
/// <para>The comment on each member is its definition, and the only one: the tables are filled
/// against these sentences, and a profile that stretches one to make a thing fit is a wrong
/// profile. An aspect is a subject or a manner, never a judgement — nothing here says a thing is
/// good, useful or interesting.</para>
///
/// <para>Adding an aspect is cheap in code and dear in data: every table has to be read again for
/// the things that should now carry it. Merge before adding.</para>
/// </summary>
public enum Aspect
{
    // ── Living nature ────────────────────────────────────────────────────────────────────────
    /// <summary>Herbs, flowers, grasses, bushes, reeds, undergrowth: what grows green and low, wild or in a bed.</summary>
    Plants,
    /// <summary>Standing trees and woodland: trunks, canopy, groves, deadwood where it fell.</summary>
    Trees,
    /// <summary>Mushrooms, moulds, lichens, truffles: what grows without leaf.</summary>
    Fungi,
    /// <summary>Wild four-footed animals, from a hare to a bear, and their dens and sign.</summary>
    Beasts,
    /// <summary>Kept animals and their keeping: herd, flock, poultry, horse, byre, pen, fodder.</summary>
    Livestock,
    /// <summary>Birds wild or kept as birds: nests, roosts, flight, song, feathers.</summary>
    Birds,
    /// <summary>Fish, shellfish and what lives in water; nets and lines as fishing.</summary>
    Fish,
    /// <summary>Insects, spiders, worms, snakes, rats and mice: what creeps, swarms and infests.</summary>
    Vermin,

    // ── Ground, weather, the lie of the land ─────────────────────────────────────────────────
    /// <summary>Rock as it lies and as it is worked: boulders, cliffs, scree, quarried and dressed stone.</summary>
    Stone,
    /// <summary>Soil, clay, mud, sand as ground: what is dug, ploughed, sunk into.</summary>
    Earth,
    /// <summary>Ore and worked metal: iron, bronze, the forge's product, metal fittings.</summary>
    Metal,
    /// <summary>Timber as material: logs, planks, firewood, carved and joined wood.</summary>
    Wood,
    /// <summary>Fresh water: streams, pools, wells, rain, marsh water, washing.</summary>
    Water,
    /// <summary>Salt water and what belongs to it: shore, tide, ships, harbour, sailing.</summary>
    Sea,
    /// <summary>Flame and heat: hearth, forge fire, oven, candle, smoke, ash, burning.</summary>
    Fire,
    /// <summary>Cold: ice, snow, frost, glacier.</summary>
    Ice,
    /// <summary>Weather and the heavens: wind, cloud, storm, sun, moon, stars, open air.</summary>
    Sky,
    /// <summary>Darkness and the underground: caves, cellars, tunnels, night, the unlit.</summary>
    Dark,
    /// <summary>Empty land: desert, dune, barrens, badlands, tundra, the place nothing is kept.</summary>
    Waste,
    /// <summary>High places and the drop from them: cliff, ledge, summit, roof, rampart, ladder.</summary>
    Height,

    // ── Sustenance and the body ──────────────────────────────────────────────────────────────
    /// <summary>What is eaten and its making: bread, meat, kitchen, oven, larder, a meal.</summary>
    Food,
    /// <summary>What is drunk for pleasure and its making: ale, wine, cider, tea, brewhouse, alehouse.</summary>
    Drink,
    /// <summary>Healing: medicinal herbs, salves, the infirmary, the apothecary's stock, nursing.</summary>
    Remedy,
    /// <summary>Decay and foulness: rot, dung, midden, stench, mould, poison, the tainted.</summary>
    Rot,
    /// <summary>The living body as flesh: anatomy, wounds, washing, grooming, a face read for what it shows.</summary>
    Body,

    // ── Made things ──────────────────────────────────────────────────────────────────────────
    /// <summary>Fibre and fabric: wool, flax, thread, weaving, garments, sail and rope as cordage.</summary>
    Cloth,
    /// <summary>Skins and leather: hides, tanning, saddles, harness, shoes.</summary>
    Hide,
    /// <summary>Things that hold other things, and what is kept: barrel, chest, sack, shelf, cellar, store.</summary>
    Stores,
    /// <summary>Making and the tools of it: workbench, workshop, a tool as a tool, a trade at work.</summary>
    Craft,
    /// <summary>Contrivances with moving parts: wheel, lock, crane, mill gear, sluice, an instrument.</summary>
    Mechanism,
    /// <summary>Built structure: walls, halls, towers, arches, the plan and fabric of a building.</summary>
    Architecture,
    /// <summary>The household: bed, table, hearthside, cradle, the rooms people live in.</summary>
    Home,
    /// <summary>Writing: books, ledgers, signs, inscriptions, maps, the desk and the library.</summary>
    Letters,
    /// <summary>Number and measure: tally, account, weight, geometry, reckoning.</summary>
    Measure,
    /// <summary>What is made or held to be looked at or heard: image, statue, tapestry, music, a fine thing.</summary>
    Beauty,
    /// <summary>Money and what is worth it: coin, treasure, plate, gems, a strongbox.</summary>
    Wealth,
    /// <summary>Buying and selling: market, stall, counter, wares, a bargain struck.</summary>
    Trade,
    /// <summary>Ways and going: road, lane, gate, bridge, ford, a marker, a journey.</summary>
    Passage,
    /// <summary>Cultivation: field, furrow, crop, orchard, vineyard, harvest, the farm's year.</summary>
    Farming,

    // ── The order of people ──────────────────────────────────────────────────────────────────
    /// <summary>The holy: altar, shrine, relic, rite, prayer, clergy, a consecrated place.</summary>
    Sacred,
    /// <summary>The dead and their keeping: corpse, bones, grave, tomb, burial, mourning.</summary>
    Death,
    /// <summary>Law and command: rank obeyed, court, toll, gaol, stocks, punishment, office.</summary>
    Rule,
    /// <summary>Arms and soldiering: weapons, armour, drill, guard, fortification, battle.</summary>
    War,
    /// <summary>What is old and gone: ruins, relics of former times, lineage, memory, history.</summary>
    Past,
    /// <summary>What is hidden or kept from others: a hiding place, a cipher, a locked thing, a plot.</summary>
    Secret,
    /// <summary>The unearthly: omens, spirits, dreams, curses, the thing that should not be so.</summary>
    Uncanny,
    /// <summary>Games, toys and childhood: play for its own sake.</summary>
    Play,
    /// <summary>People as people: common folk, a crowd, company, faces and manners.</summary>
    Folk,
    /// <summary>High rank and its world: lord, court, heraldry, fine manners, precedence.</summary>
    Noble,
    /// <summary>The low and the lawless: beggars, thieves, vagrants, the alley, the gutter.</summary>
    Outcast,
    /// <summary>Threat to life or limb: a predator, a hazard, an enemy, a risk run knowingly.</summary>
    Danger,

    // ── Manners of doing ─────────────────────────────────────────────────────────────────────
    /// <summary>Hurting and killing: a blow, a fight, a slaughter, breaking a thing in anger.</summary>
    Violence,
    /// <summary>Going unseen and unheard: sneaking, hiding, slipping past.</summary>
    Stealth,
    /// <summary>Taking what is another's: stealing, looting, robbing, poaching.</summary>
    Theft,
    /// <summary>Falsehood: lying, disguise, forgery, cheating, a false face.</summary>
    Deceit,
    /// <summary>Strength and heavy labour: lifting, hauling, forcing, breaking by main force.</summary>
    Might,
    /// <summary>The whole body moving well: climbing, leaping, balancing, swimming, running.</summary>
    Agility,
    /// <summary>The hands working finely: picking, tying, cutting close, sleight, a careful touch.</summary>
    Deftness,
    /// <summary>Looking: the close look, the far look, reading a thing by eye.</summary>
    Sight,
    /// <summary>Listening and what is heard: a noise, a voice, music as sound, silence.</summary>
    Sound,
    /// <summary>Smelling and tasting: a scent followed, a flavour judged.</summary>
    Scent,
    /// <summary>Finding out: questioning, studying, reasoning, testing a thing to know it.</summary>
    Inquiry,
    /// <summary>Tending what lives: nursing, feeding, taming, rearing, sparing.</summary>
    Care,
    /// <summary>Being still: waiting, resting, sleeping, keeping watch, patience.</summary>
    Stillness,
    /// <summary>Pursuit of a quarry: tracking, stalking, trapping, catching, the chase.</summary>
    Hunt,
    /// <summary>Gathering what is there to be had: picking, foraging, gleaning, collecting.</summary>
    Forage,

    // ── Manners of speaking ──────────────────────────────────────────────────────────────────
    /// <summary>Pleasing to win: courtesy, flattery, warmth, seduction, a friendly word.</summary>
    Charm,
    /// <summary>Asking from below: begging, petitioning, deferring, apologising, humility.</summary>
    Plea,
    /// <summary>Pressing from above: threat, command, intimidation, extortion.</summary>
    Threat,
    /// <summary>Laughter: jest, banter, teasing, play in words, merriment.</summary>
    Mirth,
    /// <summary>Kindness spoken: consolation, sympathy, reassurance, mercy.</summary>
    Comfort,
    /// <summary>Plain truth: honesty, confession, bluntness, a thing said as it is.</summary>
    Candor,
    /// <summary>Self-regard: boasting, standing on dignity, refusing to bend.</summary>
    Pride,
    /// <summary>Grief: lament, regret, melancholy, a loss spoken of.</summary>
    Sorrow,
    /// <summary>Anger: insult, defiance, a quarrel picked, contempt shown.</summary>
    Wrath,
}
