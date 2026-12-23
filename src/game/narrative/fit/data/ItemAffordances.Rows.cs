namespace Cathedral.Game.Narrative.Fit;

using Cathedral.Game.Narrative.Items;
using Cathedral.Game.Narrative.World.Items;
using A = Cathedral.Game.Narrative.Fit.Affordance;

public static partial class ItemAffordances
{
    static partial void Fill(Table t)
    {
        t.Add<Abacus>((A.Lure, 1));                                              // beads that click and slide; nothing else in it
        t.Add<ArmingSword>((A.Edge, 3), (A.Point, 2), (A.Chop, 1), (A.Lever, 1));
        t.Add<Aspergillum>((A.Mass, 1), (A.Lure, 1));                            // a short silver rod with a ball on it
        t.Add<Astrolabe>((A.Mass, 1), (A.Lure, 1));                              // a bright brass disc with some weight
        t.Add<Awl>((A.Point, 3), (A.Probe, 2));
        t.Add<Axe>((A.Chop, 3), (A.Mass, 2), (A.Edge, 1), (A.Lever, 1));         // the poll is a hammer
        t.Add<BakersPeel>((A.Reach, 3), (A.Scoop, 1));                           // the handle is long to reach the oven's back; the blade is thin wood
        t.Add<BattleAxe>((A.Chop, 3), (A.Mass, 1), (A.Hook, 1));
        t.Add<BeardedAxe>((A.Chop, 3), (A.Hook, 2), (A.Edge, 1));                // the long beard hooks and drags
        t.Add<BelayingPin>((A.Mass, 2), (A.Lever, 1));
        t.Add<BoneDice>((A.Lure, 1));                                            // a rattle in the hand, no more
        t.Add<BoneNeedle>((A.Point, 3), (A.Probe, 3));                           // the lock's own reference pick
        t.Add<Branch>((A.Reach, 2), (A.Mass, 1), (A.Lever, 1));
        t.Add<BrandingIron>((A.Reach, 2), (A.Lever, 2), (A.Mass, 1));            // a long iron bar, whatever is on its end
        t.Add<Bridle>((A.Bind, 2));
        t.Add<Buckler>((A.Mass, 1), (A.Scoop, 1));
        t.Add<Burnisher>((A.Lever, 1), (A.Probe, 1));
        t.Add<Candle>((A.Light, 3));
        t.Add<CandleMould>((A.Hold, 1));
        t.Add<CarpentersPlane>((A.Edge, 1), (A.Mass, 1));                        // the iron is shut in its block
        t.Add<CastingLadle>((A.Scoop, 3), (A.Hold, 1));
        t.Add<CavalrySaber>((A.Edge, 3), (A.Point, 1), (A.Lever, 1));
        t.Add<Censer>((A.Hold, 2), (A.Mass, 1));
        t.Add<CharcoalRake>((A.Reach, 3), (A.Hook, 1), (A.Scoop, 1), (A.Lever, 1));
        t.Add<Chart>((A.Cover, 1));                                              // a sheet: held up before a face, and that is all
        t.Add<Chisel>((A.Pick, 3), (A.Edge, 1), (A.Lever, 1));
        t.Add<ChurnPaddle>((A.Reach, 2), (A.Scoop, 1));
        t.Add<Cleaver>((A.Chop, 3), (A.Edge, 2), (A.Mass, 1));
        t.Add<Clover>((A.Lure, 2));
        t.Add<Compass>((A.Hold, 1));                                             // a small bowl of water
        t.Add<CompositeBow>((A.Point, 2), (A.Reach, 1), (A.Bind, 1));            // the arrow it looses; a stave; a string
        t.Add<Cowbell>((A.Lure, 2), (A.Bind, 1));                                // the sound a herd follows, on a leather collar
        t.Add<Cudgel>((A.Mass, 3), (A.Lever, 1));
        t.Add<Currycomb>((A.Scoop, 1));                                          // short teeth that drag loose dirt, clumsily
        t.Add<Cutlass>((A.Edge, 3), (A.Chop, 2), (A.Lever, 1));
        t.Add<DaneAxe>((A.Chop, 3), (A.Reach, 2), (A.Lever, 1));
        t.Add<Diagram>((A.Cover, 1));
        t.Add<Dice>((A.Lure, 1));
        t.Add<Dividers>((A.Point, 2), (A.Probe, 2));
        t.Add<DrawPlate>((A.Lever, 1));                                          // a small hard plate to slip into a crack
        t.Add<Drawknife>((A.Edge, 3));
        t.Add<DroversSwitch>((A.Reach, 1));
        t.Add<Falchion>((A.Edge, 3), (A.Chop, 2), (A.Lever, 1));
        t.Add<FarriersRasp>((A.Lever, 1), (A.Mass, 1));                          // abrading is no affordance: what is left is a flat steel bar
        t.Add<FishHooks>((A.Hook, 3), (A.Bind, 1));
        t.Add<FishingLine>((A.Bind, 2));
        t.Add<FishingNet>((A.Net, 3), (A.Hold, 1), (A.Bind, 1));
        t.Add<FishingRod>((A.Hook, 3), (A.Reach, 2), (A.Lure, 1));
        t.Add<Flail>((A.Mass, 2), (A.Reach, 2));                                 // a threshing flail: it beats, it does not break
        t.Add<FlangedMace>((A.Mass, 3), (A.Lever, 1));
        t.Add<FleshingKnife>((A.Edge, 2));                                       // made to scrape, held at both ends
        t.Add<Flint>((A.Edge, 2), (A.Mass, 1));
        t.Add<Fuller>((A.Pick, 1), (A.Mass, 1));                                 // a round-nosed set: a blunt wedge
        t.Add<Glaive>((A.Edge, 3), (A.Chop, 2), (A.Reach, 2), (A.Point, 1));
        t.Add<GraftingKnife>((A.Edge, 3), (A.Point, 1), (A.Probe, 1));
        t.Add<GraveSpade>((A.Scoop, 3), (A.Lever, 2), (A.Chop, 1), (A.Reach, 1));
        t.Add<Graver>((A.Point, 2), (A.Probe, 2));
        t.Add<Grub>((A.Lure, 3));
        t.Add<Hairpin>((A.Probe, 3), (A.Point, 1));
        t.Add<Hammer>((A.Mass, 3), (A.Lever, 1));
        t.Add<HandCrossbow>((A.Point, 2));
        t.Add<Hatchet>((A.Chop, 3), (A.Edge, 1), (A.Mass, 1));
        t.Add<Hay>((A.Lure, 3));
        t.Add<HeavyCrossbow>((A.Point, 2), (A.Mass, 1));
        t.Add<HeavyPick>((A.Pick, 3), (A.Lever, 2), (A.Mass, 2), (A.Point, 1));
        t.Add<Hoe>((A.Scoop, 2), (A.Reach, 2), (A.Chop, 1));
        t.Add<HoofPick>((A.Hook, 2), (A.Point, 2), (A.Probe, 1));
        t.Add<Hook>((A.Hook, 3));                                                // a fish-hook, not a meat hook
        t.Add<HorsemansPick>((A.Point, 3), (A.Pick, 2), (A.Mass, 1));
        t.Add<HuntingBow>((A.Point, 2), (A.Reach, 1), (A.Bind, 1));
        t.Add<HuntingKnife>((A.Edge, 3), (A.Point, 2), (A.Lever, 1));            // thick-bladed: it pries where a knife probes
        t.Add<HuntingSpear>((A.Point, 3), (A.Reach, 2), (A.Lever, 1));
        t.Add<Icon>((A.Lure, 1));
        t.Add<InkHorn>((A.Hold, 1));
        t.Add<IronDagger>((A.Edge, 3), (A.Point, 3), (A.Probe, 1));
        t.Add<Javelin>((A.Point, 3), (A.Reach, 2));
        t.Add<KeyRing>((A.Probe, 3));
        t.Add<KiteShield>((A.Cover, 2), (A.Scoop, 1), (A.Float, 1), (A.Mass, 1)); // a board is a board
        t.Add<Knife>((A.Edge, 3), (A.Point, 2), (A.Probe, 1));
        t.Add<Lancet>((A.Edge, 3), (A.Point, 2), (A.Probe, 1));
        t.Add<Lantern>((A.Light, 3));
        t.Add<Lariat>((A.Bind, 3), (A.Climb, 2), (A.Net, 2), (A.Reach, 1));      // the running noose is a snare
        t.Add<Ledgerbook>((A.Cover, 1));
        t.Add<Letter>((A.Cover, 1));
        t.Add<LightCrossbow>((A.Point, 2));
        t.Add<LongPike>((A.Point, 3), (A.Reach, 3), (A.Lever, 1));
        t.Add<Longbow>((A.Point, 2), (A.Reach, 2), (A.Bind, 1));
        t.Add<Longsword>((A.Edge, 3), (A.Point, 2), (A.Lever, 2), (A.Chop, 1));
        t.Add<Mace>((A.Mass, 3));
        t.Add<Machete>((A.Edge, 3), (A.Chop, 2));
        t.Add<Mallet>((A.Mass, 3));
        t.Add<Mandrel>((A.Mass, 2), (A.Lever, 1), (A.Pick, 1));                  // a tapered iron cone that fills the hand
        t.Add<Marlinspike>((A.Point, 3), (A.Lever, 1), (A.Probe, 1));
        t.Add<MashPaddle>((A.Scoop, 2), (A.Reach, 2), (A.Lever, 1));
        t.Add<Mattock>((A.Pick, 3), (A.Chop, 2), (A.Scoop, 2), (A.Lever, 2));    // pick one side, adze the other
        t.Add<MeatHook>((A.Hook, 3), (A.Point, 2), (A.Climb, 1));
        t.Add<MendingKit>((A.Point, 2), (A.Probe, 2), (A.Bind, 1), (A.Cover, 1)); // needles, waxed thread, rags
        t.Add<MillPick>((A.Pick, 3));
        t.Add<MinersLamp>((A.Light, 3));
        t.Add<MorningStar>((A.Mass, 3), (A.Point, 1), (A.Lever, 1));
        t.Add<Net>((A.Net, 3), (A.Hold, 1), (A.Bind, 1));
        t.Add<Pen>((A.Probe, 1));
        t.Add<Pestle>((A.Mass, 2));
        t.Add<Pick>((A.Pick, 3), (A.Lever, 2), (A.Mass, 1));
        t.Add<PickingBasket>((A.Hold, 3), (A.Net, 1));
        t.Add<Pitchfork>((A.Point, 3), (A.Reach, 2), (A.Scoop, 2), (A.Lever, 1));
        t.Add<PottersRib>((A.Scoop, 1), (A.Probe, 1));                           // a thin stiff slip of horn
        t.Add<PrayerBook>((A.Cover, 1));
        t.Add<Primer>((A.Cover, 1));
        t.Add<PromissoryNote>((A.Cover, 1));
        t.Add<PruningHook>((A.Edge, 3), (A.Chop, 2), (A.Hook, 1));
        t.Add<Quill>((A.Probe, 1));
        t.Add<Rake>((A.Reach, 3), (A.Hook, 1), (A.Scoop, 1));
        t.Add<Razor>((A.Edge, 3));
        t.Add<ReadingLenses>((A.Lure, 1));                                       // glass that glints
        t.Add<Relic>((A.Lure, 1));
        t.Add<Rod>((A.Reach, 1));                                                // a schoolmaster's thin birch rod
        t.Add<RondelDagger>((A.Point, 3), (A.Edge, 1), (A.Lever, 1));            // a stiff thrusting spike, hardly edged
        t.Add<Rope>((A.Bind, 3), (A.Climb, 3), (A.Net, 1));
        t.Add<RoundShield>((A.Cover, 1), (A.Hold, 1), (A.Scoop, 1), (A.Mass, 1));
        t.Add<Saw>((A.Chop, 2), (A.Edge, 1));                                    // teeth, not a hewing edge: it severs wood all the same, slower
        t.Add<Scales>((A.Hold, 1), (A.Mass, 1));
        t.Add<Scimitar>((A.Edge, 3), (A.Lever, 1));
        t.Add<Scroll>((A.Cover, 1));
        t.Add<Scythe>((A.Edge, 3), (A.Reach, 2));
        t.Add<Seal>((A.Mass, 1));                                                // a lump of bronze in the fist
        t.Add<Seax>((A.Edge, 3), (A.Point, 2), (A.Chop, 1), (A.Lever, 1));
        t.Add<SewingNeedles>((A.Point, 3), (A.Probe, 3));
        t.Add<Shears>((A.Edge, 3), (A.Point, 1));
        t.Add<ShepherdsCrook>((A.Hook, 3), (A.Reach, 3), (A.Lever, 1));
        t.Add<ShoeLast>((A.Mass, 1));
        t.Add<ShortBow>((A.Point, 2), (A.Bind, 1));
        t.Add<ShortSword>((A.Edge, 3), (A.Point, 2), (A.Lever, 1));
        t.Add<Shovel>((A.Scoop, 3), (A.Lever, 2), (A.Chop, 1), (A.Reach, 1));
        t.Add<Sickle>((A.Edge, 3), (A.Hook, 1));
        t.Add<Signet>((A.Lure, 1));
        t.Add<SmithTongs>((A.Reach, 2), (A.Lever, 2), (A.Mass, 1));
        t.Add<SmithsFile>((A.Lever, 1), (A.Probe, 1));
        t.Add<SmithsPunch>((A.Pick, 2), (A.Lever, 1));
        t.Add<Spindle>((A.Bind, 1), (A.Point, 1));                               // the thread on it, and the tip of the shaft
        t.Add<Spokeshave>((A.Edge, 1));
        t.Add<Stiletto>((A.Point, 3), (A.Probe, 2));                             // no edge at all
        t.Add<StockWhip>((A.Bind, 2), (A.Reach, 1), (A.Climb, 1));
        t.Add<Straw>((A.Lure, 1));
        t.Add<SwageBlock>((A.Mass, 2));
        t.Add<TailorsChalk>((A.Lure, 1));                                        // a white cake of chalk: nothing in it serves a hand
        t.Add<TallyStick>((A.Reach, 1));
        t.Add<Thimble>((A.Hold, 1));
        t.Add<ThrowingAxe>((A.Chop, 2), (A.Mass, 1));
        t.Add<Tome>((A.Mass, 1));                                                // boards and calf, heavy
        t.Add<Tongs>((A.Reach, 2), (A.Lever, 2), (A.Mass, 1));
        t.Add<Torch>((A.Light, 3), (A.Mass, 1));
        t.Add<TowerShield>((A.Cover, 2), (A.Mass, 1));
        t.Add<VineKnife>((A.Edge, 3), (A.Chop, 1), (A.Hook, 1));                 // hooked blade, hatchet back
        t.Add<VotiveCandle>((A.Light, 3));
        t.Add<WalkingStaff>((A.Reach, 3), (A.Lever, 2), (A.Mass, 1), (A.Climb, 1));
        t.Add<WarAxe>((A.Chop, 3), (A.Mass, 1), (A.Lever, 1));                   // double-bitted: no poll to hammer with
        t.Add<WarPick>((A.Point, 3), (A.Pick, 2), (A.Mass, 2), (A.Lever, 1));    // hammerhead back
        t.Add<WarSpear>((A.Point, 3), (A.Reach, 2), (A.Lever, 2));               // heavy shaft, steel-shod butt
        t.Add<Warhammer>((A.Mass, 3), (A.Pick, 1), (A.Lever, 1));
        t.Add<WashBeetle>((A.Mass, 2));
        t.Add<WaterYoke>((A.Hook, 2), (A.Bind, 1), (A.Lever, 1), (A.Reach, 1));  // a beam with a chain and hook at each end
        t.Add<WateringCan>((A.Hold, 3), (A.Scoop, 1));
        t.Add<WaxTablet>((A.Cover, 1));
        t.Add<Whetstone>((A.Mass, 1));
        t.Add<Whistle>((A.Lure, 1), (A.Bind, 1));                                // a signal horn on a cord
        t.Add<WinnowingFan>((A.Scoop, 2), (A.Hold, 2), (A.Net, 1));              // a broad shallow basket
        t.Add<WoodChisel>((A.Pick, 2), (A.Edge, 2), (A.Lever, 1));
        t.Add<WoodenCrutch>((A.Reach, 2), (A.Lever, 1), (A.Hook, 1));            // a forked branch
        t.Add<WoodenDoll>((A.Lure, 1));
        t.Add<WoodenMallet>((A.Mass, 3));
        t.Add<WoodenPipe>((A.Lure, 1));                                          // a tune, to whatever comes to one
        t.Add<WoodenSpoon>((A.Scoop, 2), (A.Reach, 1));
        t.Add<WoodenStick>((A.Reach, 2), (A.Mass, 1));
        t.Add<WoolShears>((A.Edge, 3), (A.Point, 1));
        t.Add<Writ>((A.Cover, 1));
    }
}
