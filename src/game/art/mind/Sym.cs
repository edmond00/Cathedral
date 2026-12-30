#nullable disable
namespace Cathedral.Game.MindArt;

/// <summary>
/// The symbols a mind's sigil is made of. An enum and not names, so a table entry naming one that
/// does not exist is a build error; <c>--mind-art-audit</c> fails one that has no drawing.
/// </summary>
public enum Sym
{
    None,

    // The body and its figures (Symbols.Body.cs)
    Eye, Ear, Nose, Lips, Hand, Fist, Praying, Footprint, Heart, Skull, Bone, Tooth, Mask,
    Figure, Kneeler, Runner, Leaper, Crowd, Pair, Swimmer, Babe, Draped, Rider, Laureate, Fallen,

    // What grows and what falls from the sky (Symbols.Nature.cs)
    Tree, Leaf, Flower, Herb, Mushroom, Wheat, Grapes, Apple, Acorn, Sprout, Reed, Thorn, Thorns,
    Sun, Moon, Star, Cloud, Rain, Bolt, Snowflake, Wave, Drop, Peak, Rock, Flame, Wind, Egg, Shell,
    Spiral, Dune, Furrow, Muck, Smoke, Ice, Cave,

    // Beasts and their parts (Symbols.Beasts.cs)
    Bird, Owl, Hen, Feather, Fish, Hound, Cat, Horse, Ox, Ram, Pig, Bee, Hive, Rat, Snake,
    Paw, Claw, Horn, Fang, Tail, Bull, Boar,

    // Tools of the trades (Symbols.Tools.cs)
    Hammer, Anvil, Tongs, Saw, Axe, Chisel, Needle, Spindle, Shuttle, Shears, Knife, Spade, Sickle,
    Plough, Fork, Flail, Rope, Knot, Net, Pick, Hook, Bucket, Yoke, Ladle, Mortar, Brush, Lens, Cleaver, Thimble,
    Mirror, Comb, Whip, Trap, Pillory, Sluice, Lever, Brand, Gear, Dividers, Hourglass, Scales, Abacus, Wheel,
    Millstone, Staff, Crook, Lantern, Candle, Key, Lock, Bell,

    // Things made, kept and given (Symbols.Things.cs)
    Purse, Sack, Coin, Coins, Gem, Ring, Crown, Seal, Quill, Book, Initial, Scroll, Rune, Map, Dice, Cards,
    Puppet, Top, Ball, Lute, Pipe, Bugle, Drum, Sound, Scent, Cup, Tankard, Flask, Bowl, Bread, Jug,
    Pot, Cauldron, Barrel, Basket, Chest, Censer, Halo, Banner, Chain, Boot, Glove, Horseshoe,
    Saddle, Pillow,

    // Arms (Symbols.Arms.cs)
    Sword, Dagger, Spear, Bow, Arrow, Target, Mace, Helm, Shield, Mail, Gauntlet,

    // Places and what stands in them (Symbols.Places.cs)
    Tower, Door, Wall, Arch, House, Window, Road, Cairn, Signpost, Stairs, Gate, Bridge, Grave, Ship, Anchor,
    Column, Well, Throne, Altar, Tent, Hearth, Windmill,
}
