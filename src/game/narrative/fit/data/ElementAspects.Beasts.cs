namespace Cathedral.Game.Narrative.Fit;

using Cathedral.Game.Npc;
using Cathedral.Game.Npc.Archetypes;
using static Cathedral.Game.Narrative.Fit.Aspect;

public static partial class ElementAspects
{
    static partial void FillBeasts(ProfileTable<NpcArchetype> t)
    {
        t.Add<BearArchetype>((Beasts, 3), (Danger, 3), (Might, 2));
        t.Add<BlackBearArchetype>((Beasts, 3), (Danger, 3), (Trees, 1), (Might, 1));      // met at a torn log
        t.Add<BoarArchetype>((Beasts, 3), (Danger, 2), (Hunt, 2), (Might, 1));            // game that charges
        t.Add<ChickenArchetype>((Livestock, 3), (Food, 2), (Farming, 1), (Birds, 1));
        t.Add<HyenaArchetype>((Beasts, 3), (Danger, 2), (Rot, 2), (Waste, 1));            // a scavenger first
        t.Add<JaguarArchetype>((Beasts, 3), (Danger, 3), (Stealth, 2));                   // the ambusher: bank, bough, leaf-shadow
        t.Add<LionArchetype>((Beasts, 3), (Danger, 3), (Hunt, 1), (Might, 1));
        t.Add<PumaArchetype>((Beasts, 3), (Danger, 2), (Height, 2), (Stealth, 1));        // wary, on the ledge above
        t.Add<SnowLeopardArchetype>((Beasts, 3), (Danger, 3), (Ice, 1), (Stealth, 1));
        t.Add<TigerArchetype>((Beasts, 3), (Danger, 3), (Might, 1), (Plants, 1));         // the largest cat, out of the green and the cane
        t.Add<WarthogArchetype>((Beasts, 3), (Danger, 2), (Earth, 1), (Hunt, 1));         // the hot country's boar, out of a burrow
        t.Add<WhiteBearArchetype>((Beasts, 3), (Danger, 3), (Ice, 1), (Might, 1));
        t.Add<WhiteWolfArchetype>((Beasts, 3), (Danger, 3), (Ice, 1), (Hunt, 1));
        t.Add<FoxArchetype>((Beasts, 3), (Stealth, 2), (Hunt, 1));                        // not hostile: it slips away
        t.Add<PigArchetype>((Livestock, 3), (Food, 3), (Earth, 1));                       // kept for pork and nothing else; the mire
        t.Add<RabbitArchetype>((Livestock, 3), (Food, 2), (Hide, 1));                     // the farm rabbit: meat and pelt
        t.Add<AnkylosaurusArchetype>((Beasts, 3), (Danger, 2), (Might, 2), (Stone, 1));   // armour and a tail-club among the rocks
        t.Add<CarnotaurusArchetype>((Beasts, 3), (Danger, 3), (Agility, 1), (Hunt, 1));   // the runner
        t.Add<CaveLizardArchetype>((Beasts, 3), (Danger, 2), (Dark, 2), (Sound, 1));      // near-blind, it hunts by ear
        t.Add<CrocodileArchetype>((Beasts, 3), (Danger, 3), (Water, 2));
        t.Add<GiantMonitorArchetype>((Beasts, 3), (Danger, 3), (Scent, 1), (Waste, 1));   // it tastes the air for you
        t.Add<HornedLizardArchetype>((Beasts, 3), (Danger, 2), (Waste, 2), (Stealth, 1)); // a spiny boulder until it moves
        t.Add<StegosaurusArchetype>((Beasts, 3), (Danger, 2), (Plants, 2), (Might, 1));   // a browser, hostile when crowded
        t.Add<TriceratopsArchetype>((Beasts, 3), (Danger, 2), (Might, 2), (Plants, 1));   // a grazer heavy as a hut
        t.Add<StrayCatArchetype>((Beasts, 3), (Home, 2), (Stealth, 1));
        t.Add<StrayDogArchetype>((Beasts, 3), (Danger, 2), (Home, 1));                    // a house animal gone feral
        t.Add<BeeArchetype>((Vermin, 3), (Plants, 2), (Sound, 1));                        // at the flowers; one of the two tiny things with a voice
        t.Add<BeetleArchetype>((Vermin, 3), (Earth, 2));
        t.Add<ButterflyArchetype>((Vermin, 3), (Beauty, 2), (Sky, 1));                    // the one insect looked at for its own sake
        t.Add<CockroachArchetype>((Vermin, 3), (Dark, 2), (Home, 2));                     // skirting and floorboards
        t.Add<CricketArchetype>((Vermin, 3), (Sound, 3));                                 // heard, seldom found
        t.Add<DragonflyArchetype>((Vermin, 3), (Water, 2), (Agility, 1));
        t.Add<GardenSpiderArchetype>((Vermin, 3), (Hunt, 2), (Cloth, 1));                 // its web is a snare, and spun thread
        t.Add<HouseMouseArchetype>((Vermin, 3), (Home, 3));
        t.Add<LizardArchetype>((Vermin, 3), (Stone, 2), (Agility, 1));                    // finger-length: underfoot life, not game
        t.Add<MothArchetype>((Vermin, 3), (Dark, 2), (Fire, 1));                          // it batters itself against the light
        t.Add<SnailArchetype>((Vermin, 3), (Stillness, 2));
        t.Add<BeaverArchetype>((Beasts, 3), (Water, 2), (Wood, 2));                       // it fells and hauls timber
        t.Add<BitternArchetype>((Birds, 3), (Water, 2), (Sound, 2), (Stealth, 1));        // booms unseen, sways with the reeds
        t.Add<CaimanArchetype>((Beasts, 3), (Water, 2), (Stealth, 1), (Hide, 1));         // shallow wildlife: no Danger, the crocodile has it
        t.Add<ChoughArchetype>((Birds, 3), (Height, 2), (Sky, 1), (Sound, 1));
        t.Add<DesertMonitorArchetype>((Beasts, 3), (Waste, 2), (Stone, 1));
        t.Add<DipperArchetype>((Birds, 3), (Water, 3), (Agility, 1));                     // walks into the current and under it
        t.Add<HoneyguideArchetype>((Birds, 3), (Forage, 2), (Sound, 1));                  // it waits to be followed to what can be gathered
        t.Add<KingfisherArchetype>((Birds, 3), (Water, 2), (Beauty, 2), (Fish, 1));
        t.Add<LapwingArchetype>((Birds, 3), (Sound, 2), (Deceit, 1));                     // feigns a broken wing to draw you from its nest
        t.Add<MacawArchetype>((Birds, 3), (Beauty, 2), (Sound, 2), (Trees, 1));
        t.Add<NarwhalArchetype>((Fish, 3), (Sea, 2), (Ice, 2));                           // never out of the water, so Fish, not Beasts
        t.Add<OlmArchetype>((Fish, 3), (Dark, 3), (Water, 2));                            // lives wholly in the cave's black water
        t.Add<OystercatcherArchetype>((Birds, 3), (Sea, 2), (Sound, 2), (Fish, 1));       // hammers shellfish open
        t.Add<SnowFinchArchetype>((Birds, 3), (Ice, 2), (Height, 1));
        t.Add<WolverineArchetype>((Beasts, 3), (Ice, 2), (Might, 1));                     // shallow wildlife: unafraid, but it does not fight
        t.Add<AdderArchetype>((Vermin, 3), (Danger, 2), (Stone, 1));                      // a snake is Vermin by definition; the bite
        t.Add<BadgerArchetype>((Beasts, 3), (Earth, 2), (Trees, 1));                      // the sett
        t.Add<BatArchetype>((Vermin, 3), (Dark, 3));                                      // tiny and no bird: what infests a roof or a cave
        t.Add<CaveSpiderArchetype>((Vermin, 3), (Dark, 3), (Stone, 1));
        t.Add<CowArchetype>((Livestock, 3), (Food, 2), (Hide, 1), (Farming, 1));
        t.Add<CrabArchetype>((Fish, 3), (Sea, 3), (Stone, 1));
        t.Add<CrowArchetype>((Birds, 3), (Rot, 1), (Sound, 1));
        t.Add<DeerArchetype>((Beasts, 3), (Hunt, 2), (Agility, 1), (Trees, 1));
        t.Add<EagleArchetype>((Birds, 3), (Sky, 2), (Hunt, 2), (Height, 1));
        t.Add<FrogArchetype>((Vermin, 3), (Water, 2), (Fish, 1));                         // tiny life underfoot, and half a thing of the water
        t.Add<HareArchetype>((Beasts, 3), (Agility, 2), (Hunt, 2));
        t.Add<HeronArchetype>((Birds, 3), (Water, 2), (Stillness, 2));                    // motionless at the water's edge
        t.Add<LarkArchetype>((Birds, 3), (Sound, 2), (Sky, 1));
        t.Add<LynxArchetype>((Beasts, 3), (Height, 2), (Hunt, 2));                        // shallow wildlife: a hunter that does not fight
        t.Add<MarmotArchetype>((Beasts, 3), (Stone, 2), (Sound, 1), (Height, 1));         // the warning whistle
        t.Add<MountainGoatArchetype>((Beasts, 3), (Height, 3), (Agility, 2));
        t.Add<OwlArchetype>((Birds, 3), (Dark, 2), (Hunt, 1), (Stillness, 1));
        t.Add<RatArchetype>((Vermin, 3), (Dark, 2), (Rot, 2));
        t.Add<RavenArchetype>((Birds, 3), (Height, 2), (Rot, 1), (Uncanny, 1));           // the omen bird: it watches "with grave attention"
        t.Add<RobinArchetype>((Birds, 3), (Trees, 2));
        t.Add<SandpiperArchetype>((Birds, 3), (Sea, 2), (Agility, 1));
        t.Add<SeagullArchetype>((Birds, 3), (Sea, 3), (Sky, 1), (Sound, 1));
        t.Add<SealArchetype>((Beasts, 3), (Sea, 3), (Fish, 1));                           // hauls out on rock, so Beasts; the rest of it is the water's
        t.Add<SheepArchetype>((Livestock, 3), (Cloth, 2), (Food, 1));                     // wool first
        t.Add<SnowHareArchetype>((Beasts, 3), (Ice, 2), (Stealth, 1), (Hunt, 1));         // all but lost against the snow
        t.Add<SparrowArchetype>((Birds, 3), (Plants, 1), (Sound, 1));                     // the hedge
        t.Add<SquirrelArchetype>((Beasts, 3), (Trees, 3), (Agility, 2));
        t.Add<ToadArchetype>((Vermin, 3), (Earth, 2), (Stillness, 1));
        t.Add<WoodMouseArchetype>((Vermin, 3), (Trees, 2), (Beasts, 1));                  // a mouse, but the wood's and not the house's
        t.Add<WoodpeckerArchetype>((Birds, 3), (Trees, 2), (Sound, 2));
        t.Add<WolfArchetype>((Beasts, 3), (Danger, 3), (Hunt, 1));
    }
}
