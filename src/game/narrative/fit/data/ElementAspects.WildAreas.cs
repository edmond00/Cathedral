namespace Cathedral.Game.Narrative.Fit;

using Cathedral.Game.Scene;
using static Cathedral.Game.Narrative.Fit.Aspect;

public static partial class ElementAspects
{
    static partial void FillWildAreas(ProfileTable<Element> t)
    {
        t.Add<BarrensArea>((Waste, 3), (Stone, 2), (Fungi, 2));                    // frost-split stone crusted with lichen
        t.Add<BergArea>((Ice, 3), (Height, 3), (Sea, 1));
        t.Add<BurnArea>((Fire, 3), (Waste, 2), (Plants, 1));                       // ash, and green already pricking
        t.Add<ChuteArea>((Danger, 3), (Ice, 2), (Height, 2));                      // an avalanche's path, loaded
        t.Add<CorniceArea>((Height, 3), (Ice, 3), (Danger, 2));
        t.Add<CrevasseArea>((Ice, 3), (Danger, 3), (Dark, 1));
        t.Add<DriftArea>((Ice, 3), (Sky, 2), (Waste, 1));                          // snow as the wind heaped it
        t.Add<DuneArea>((Waste, 3), (Earth, 2), (Sky, 1));
        t.Add<EskerArea>((Stone, 3), (Passage, 2), (Earth, 1));                    // a gravel ridge, the dry way over wet country
        t.Add<FloeArea>((Ice, 3), (Sea, 2), (Waste, 2));
        t.Add<GapArea>((Plants, 3), (Sky, 2), (Trees, 1));                         // a hole in the jungle's roof, young growth under the sun
        t.Add<GrottoArea>((Dark, 3), (Ice, 2), (Beauty, 1));                       // a small glowing hollow: ice in five of seven, crystal in one
        t.Add<HummockArea>((Ice, 3), (Sea, 2), (Height, 1));                       // a pressure ridge of sea ice
        t.Add<IcefallArea>((Ice, 3), (Danger, 3), (Height, 2));
        t.Add<KopjeArea>((Stone, 3), (Height, 3), (Sight, 1));                     // an outcrop's crown, the country spread beneath
        t.Add<KrummholzArea>((Trees, 3), (Sky, 2), (Ice, 1));                      // trees the wind crippled into a mat
        t.Add<LeadArea>((Sea, 3), (Ice, 2), (Fish, 1));                            // a lane of open water in the pack
        t.Add<MangroveArea>((Trees, 3), (Sea, 2), (Earth, 1), (Fish, 1));
        t.Add<MesaArea>((Height, 3), (Stone, 2), (Waste, 1));
        t.Add<MoraineArea>((Stone, 3), (Earth, 2), (Ice, 1));
        t.Add<NunatakArea>((Stone, 3), (Height, 2), (Ice, 2));
        t.Add<OasisArea>((Water, 3), (Trees, 2), (Birds, 1));
        t.Add<PanArea>((Waste, 3), (Earth, 3));                                    // a salt pan
        t.Add<PingoArea>((Height, 3), (Ice, 2), (Sight, 1));                       // the only height for a day's walk
        t.Add<PolynyaArea>((Sea, 3), (Ice, 2), (Birds, 2), (Beasts, 1));
        t.Add<RegArea>((Waste, 3), (Stone, 3));                                    // a desert of packed pebbles
        t.Add<RimArea>((Height, 3), (Stone, 2), (Trees, 1));
        t.Add<RiverbankArea>((Water, 3), (Earth, 2), (Trees, 1));
        t.Add<RuinArea>((Past, 3), (Architecture, 2), (Stone, 2));
        t.Add<SavannaArea>((Plants, 3), (Beasts, 2), (Trees, 1));
        t.Add<SeepArea>((Water, 3), (Plants, 2), (Stone, 1));                      // water weeping from rock, a hanging garden under it
        t.Add<SlotArea>((Stone, 3), (Dark, 2), (Passage, 1));                      // a slot canyon a shoulder wide
        t.Add<SnowpackArea>((Ice, 3), (Waste, 2));
        t.Add<SwampArea>((Water, 3), (Rot, 2), (Trees, 2), (Danger, 1));
        t.Add<TablelandArea>((Stone, 3), (Waste, 2), (Height, 1));
        t.Add<TarnArea>((Water, 3), (Height, 2), (Ice, 1));
        t.Add<ThawArea>((Water, 3), (Birds, 2), (Plants, 1), (Ice, 1));            // a meltwater lake on the tundra
        t.Add<ThornbrushArea>((Plants, 3), (Trees, 2), (Waste, 1));
        t.Add<TundraArea>((Waste, 3), (Plants, 2), (Ice, 2));
        t.Add<TussockArea>((Plants, 3), (Waste, 2), (Sky, 1));
        t.Add<UnderstoreyArea>((Trees, 3), (Dark, 2), (Fungi, 1));
        t.Add<WadiArea>((Waste, 3), (Earth, 2), (Water, 1), (Plants, 1));          // a dry riverbed, rippled by its last flood
        t.Add<WashArea>((Earth, 3), (Stone, 2), (Passage, 1));                     // the canyon's floor, which is the way along it
        t.Add<WaterholeArea>((Water, 3), (Beasts, 3), (Earth, 1));
        t.Add<AmphitheatreArea>((Stone, 3), (Height, 2), (Birds, 1));              // a box canyon's head, walls all round, swallows in them
        t.Add<BadlandsArea>((Waste, 3), (Earth, 3), (Stone, 1));
        t.Add<BarrowArea>((Death, 3), (Past, 3), (Earth, 1), (Uncanny, 1));
        t.Add<BivouacArea>((Stone, 3), (Stillness, 2), (Height, 2));               // a walled nook made for sitting out a night
        t.Add<BrashArea>((Ice, 3), (Sea, 3), (Danger, 2));
        t.Add<CarrArea>((Trees, 3), (Water, 3), (Plants, 1));
        t.Add<CenoteArea>((Water, 3), (Stone, 2), (Sacred, 1));                    // pale things lie on its floor: a well offerings went into
        t.Add<ChasmArea>((Dark, 3), (Height, 3), (Stone, 2));
        t.Add<CleftArea>((Stone, 3), (Dark, 2), (Secret, 1));                      // a space inside the rock, entered by a crack
        t.Add<ColArea>((Height, 3), (Passage, 2), (Sky, 2));                       // a pass, and the gate the weather comes through
        t.Add<ColonyArea>((Dark, 3), (Rot, 3), (Beasts, 2));                       // bats, and a floor of their droppings
        t.Add<CommonArea>((Plants, 3), (Livestock, 2), (Folk, 1));                 // gorse and bracken where anyone may graze
        t.Add<CoppiceArea>((Trees, 3), (Wood, 2), (Farming, 1));                   // woodland cropped for rods
        t.Add<CouloirArea>((Height, 3), (Stone, 2), (Ice, 2), (Danger, 1));
        t.Add<EyrieArea>((Birds, 3), (Height, 3), (Danger, 1));
        t.Add<FalseSummitArea>((Height, 3), (Stone, 2));
        t.Add<FenArea>((Water, 3), (Plants, 3), (Sky, 1));
        t.Add<FlowstoneArea>((Stone, 3), (Dark, 2), (Water, 1), (Beauty, 1));
        t.Add<FordArea>((Passage, 3), (Water, 3), (Stone, 1));
        t.Add<FrostfieldArea>((Stone, 3), (Ice, 3), (Waste, 1));                   // stones the frost sorted into rings
        t.Add<HauloutArea>((Ice, 3), (Beasts, 3), (Sea, 2));                       // seals by their breathing holes
        t.Add<HengeArea>((Stone, 3), (Past, 3), (Uncanny, 1), (Sky, 1));           // set by somebody who knew where the sun would rise
        t.Add<HollowayArea>((Passage, 3), (Past, 2), (Trees, 2), (Dark, 1));
        t.Add<IcefootArea>((Sea, 3), (Ice, 3));                                    // the shore's own shelf of ice, tide-broken
        t.Add<InselbergArea>((Stone, 3), (Height, 2), (Waste, 1), (Past, 1));      // always carved: petroglyphs on its rock
        t.Add<IsletArea>((Stone, 3), (Birds, 2), (Sea, 1));
        t.Add<LakeArea>((Water, 3), (Birds, 1), (Ice, 1));                         // both lakes built are cold-country ones
        t.Add<LickArea>((Earth, 3), (Beasts, 2), (Birds, 1));
        t.Add<MudflatArea>((Earth, 3), (Sea, 3), (Birds, 1), (Fish, 1));
        t.Add<MuskegArea>((Plants, 3), (Water, 2), (Danger, 2), (Ice, 1));         // moss that quakes and swallows a step
        t.Add<NeveArea>((Ice, 3), (Height, 2), (Waste, 2));
        t.Add<OutwashArea>((Stone, 3), (Water, 2), (Waste, 2));
        t.Add<OverhangArea>((Stone, 3), (Past, 2), (Home, 1));                     // a rock shelter: old hearths, paintings, a hermit's bed
        t.Add<OxbowArea>((Water, 3), (Plants, 2), (Birds, 1));
        t.Add<PitArea>((Death, 3), (Dark, 2), (Earth, 1));                         // a bone pit, a charnel pit, a burial's boat pit
        t.Add<PondArea>((Water, 3), (Fish, 2), (Plants, 1));
        t.Add<RavineArea>((Trees, 3), (Height, 2), (Water, 2), (Dark, 1));
        t.Add<RiverArea>((Water, 3), (Danger, 1), (Fish, 1));                      // too deep to wade
        t.Add<RiverwoodArea>((Trees, 3), (Water, 2), (Birds, 2));
        t.Add<RookeryArea>((Birds, 3), (Sea, 2), (Height, 2), (Rot, 1));
        t.Add<RunoutArea>((Ice, 3), (Trees, 2), (Danger, 1));                      // where the avalanche stopped, snapped trees in it
        t.Add<SaltmarshArea>((Sea, 3), (Plants, 2), (Livestock, 1));               // grazing marsh the tide floods
        t.Add<SandbarArea>((Earth, 3), (Water, 3), (Beasts, 1));
        t.Add<SeaCaveArea>((Sea, 3), (Dark, 3), (Stone, 1));
        t.Add<ShielingArea>((Livestock, 3), (Height, 2), (Plants, 1), (Home, 1));  // summer grazing, its hut and folds
        t.Add<ShingleArea>((Stone, 3), (Sea, 3));
        t.Add<SinkholeArea>((Stone, 3), (Dark, 2), (Sky, 2), (Plants, 1));         // a cave's fallen roof: daylight on ferns
        t.Add<SnoutArea>((Ice, 3), (Water, 2), (Danger, 2));
        t.Add<TermitaryArea>((Vermin, 3), (Earth, 3), (Plants, 1));
        t.Add<WallowArea>((Earth, 3), (Beasts, 3), (Water, 1));
        t.Add<WaterMeadowArea>((Plants, 3), (Water, 2), (Farming, 2));             // flooded on purpose for the grass
        t.Add<WaterfallArea>((Water, 3), (Height, 3), (Stone, 1));
        t.Add<WellspringArea>((Water, 3), (Earth, 2), (Plants, 1));
        t.Add<YardangArea>((Stone, 3), (Sky, 2), (Waste, 2));                      // rock the wind carved into hulls
    }
}
