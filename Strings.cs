// Copyright © 2023 Mike Brown; see LICENSE at the root of this package

namespace CGSM;

public static class Strings {
    public static class UI {
        public static class CGSM_FLEET {
            public static LocString FOUND = "Derelict ship found: {0}";
            public static LocString FOUND_TOOLTIP = "It drifts without a crew, but there is fuel left.\n\nDock with it and send a Duplicant on board to take control of it.";
            public static LocString SEMINA_LOG = "<b>Seed carrier Semina, last entry</b>\n\nThe food ran out three weeks ago. The hold is full of it.\n\nEvery seed Gravitas ever kept is back there. Most of them would boil down to something. We put it to a vote, and nobody raised a hand.\n\nI used the last of our water on the flower upstairs. It will not save anyone. I just wanted to leave something growing.\n\nThey were never ours to eat. They belong to whoever opens this door. Plant them.";
            public static LocString SANITAS_LOG = "<b>Hospital ship Sanitas, doctor's notes</b>\n\nIt is in the air now. I told the others to close the door behind me, and they did.\n\nI have one dose of serum and nine patients. I could not choose. It is still in the machine.\n\nToday I finally read the cargo list. Twenty-seven tons of Bleach Stone, for a hospital we never reached. It would have killed every last spore on this ship. It was two decks below us the whole time.\n\nIf you are reading this without a suit, stop reading.";
            public static LocString FOSSOR_LOG = "<b>Mining ship Fossor, last entry</b>\n\nLockers full of diamonds from Adamas, two days from home. Then there was no home.\n\nA piece of it found us at dinner. It came through the window and got stuck in the hole it made. We laughed about our luck. Then our ears popped.\n\nThe suits are one deck down. We are not going to make it to the ladder.\n\nTake the diamonds. Leave the rock where it is, it is the best part of the hull.";
            public static LocString NIDUS_LOG = "<b>Egg bank Nidus, last entry</b>\n\nThe rare ones are in amber. They will not hatch and they will not spoil, not in a thousand cycles. We were so proud of that.\n\nThe common ones were just in crates. Nobody is coming for them, so this morning I opened the lids.\n\nThe first one hatched an hour ago. It is purple, and it is eating the crate. There is a light bug above the flower now. It is warmer in here than it has been for weeks.\n\nDo not break the amber before you have room for what is inside. And please do not mind the others. It is their ship now.";
            public static LocString AUREA_LOG = "<b>Private yacht Aurea, the director's log</b>\n\nThe pilot was late, so I left without her. How hard can it be?\n\nI have pressed everything twice. The ship keeps asking me for a destination. It will not take <i>away</i> for an answer.\n\nI saved the four finest pieces from my office. There was no time to call anyone else. That is what I will tell them.\n\nSomeone is on the radio again. It is that observation ship, the one I told to stop calling. They only want to know whether I am all right.\n\nI have not answered.";
            public static LocString VIGIL_LOG = "<b>Observation ship Vigil, last entry</b>\n\nWe saw it coming eleven days ahead. We sent the numbers down to Gravis four times. The fourth time they asked us to stop.\n\nAfter the impact we counted the ships that got away. Five. I kept the telescope on them for as long as there was power, and wrote down where each of them went quiet:\n\n<b>Semina</b> had the seeds. <b>Sanitas</b> had the sick. <b>Fossor</b> was late, and still full of diamonds. <b>Nidus</b> had the eggs. <b>Aurea</b> had the director.\n\nNone of them answered. If you can read this, go and look. Someone should.\n\n<i>The positions of the other ships have been added to the starmap.</i>";
        }

        public static class SPACEDESTINATIONS {
            public static class HARVESTABLE_POI {
                public static class CGSMFERTILIZERFIELD {
                    public static LocString NAME = "Fertilizer Asteroid Field";
                    public static LocString DESC = "An asteroid field containing " + global::STRINGS.UI.FormatAsLink("Fertilizer", "FERTILIZER") + ", " + global::STRINGS.UI.FormatAsLink("Dirt", "DIRT") + ", " + global::STRINGS.UI.FormatAsLink("Polluted Water", "DIRTYWATER") + " and " + global::STRINGS.UI.FormatAsLink("Natural Gas", "METHANE") + ".\n\n" + global::STRINGS.UI.FormatAsLink("Space mining", "EXOBASESDLC1") + " requires a rocket equipped with a " + global::STRINGS.UI.FormatAsLink("Drillcone", "NOSECONEHARVEST") + " and a cargo module.";
                }
                public static class CGSMPHOSPHORITEFIELD {
                    public static LocString NAME = "Phosphorite Asteroid Field";
                    public static LocString DESC = "An asteroid field containing " + global::STRINGS.UI.FormatAsLink("Phosphorite", "PHOSPHORITE") + ", " + global::STRINGS.UI.FormatAsLink("Dirt", "DIRT") + ", " + global::STRINGS.UI.FormatAsLink("Polluted Water", "DIRTYWATER") + " and " + global::STRINGS.UI.FormatAsLink("Liquid Phosphorus", "LIQUIDPHOSPHORUS") + ".\n\n" + global::STRINGS.UI.FormatAsLink("Space mining", "EXOBASESDLC1") + " requires a rocket equipped with a " + global::STRINGS.UI.FormatAsLink("Drillcone", "NOSECONEHARVEST") + " and a cargo module.";
                }
                public static class CGSMOXYLITEFIELD {
                    public static LocString NAME = "Oxylite Asteroid Field";
                    public static LocString DESC = "An asteroid field containing " + global::STRINGS.UI.FormatAsLink("Oxylite", "OXYROCK") + ", " + global::STRINGS.UI.FormatAsLink("Ice", "ICE") + ", " + global::STRINGS.UI.FormatAsLink("Oxygen", "OXYGEN") + " and " + global::STRINGS.UI.FormatAsLink("Liquid Oxygen", "LIQUIDOXYGEN") + ".\n\n" + global::STRINGS.UI.FormatAsLink("Space mining", "EXOBASESDLC1") + " requires a rocket equipped with a " + global::STRINGS.UI.FormatAsLink("Drillcone", "NOSECONEHARVEST") + " and a cargo module.";
                }
                public static class CGSMLIMEFIELD {
                    public static LocString NAME = "Chalky Asteroid Field";
                    public static LocString DESC = "An asteroid field containing a little " + global::STRINGS.UI.FormatAsLink("Lime", "LIME") + ", " + global::STRINGS.UI.FormatAsLink("Fossil", "FOSSIL") + ", " + global::STRINGS.UI.FormatAsLink("Sedimentary Rock", "SEDIMENTARYROCK") + " and " + global::STRINGS.UI.FormatAsLink("Salt Water", "SALTWATER") + ".\n\n" + global::STRINGS.UI.FormatAsLink("Space mining", "EXOBASESDLC1") + " requires a rocket equipped with a " + global::STRINGS.UI.FormatAsLink("Drillcone", "NOSECONEHARVEST") + " and a cargo module.";
                }
                public static class CGSMDIAMONDFIELD {
                    public static LocString NAME = "Diamond-Bearing Asteroid Field";
                    public static LocString DESC = "An asteroid field containing a little " + global::STRINGS.UI.FormatAsLink("Diamond", "DIAMOND") + ", " + global::STRINGS.UI.FormatAsLink("Coal", "CARBON") + ", " + global::STRINGS.UI.FormatAsLink("Refined Carbon", "REFINEDCARBON") + " and " + global::STRINGS.UI.FormatAsLink("Natural Gas", "METHANE") + ".\n\n" + global::STRINGS.UI.FormatAsLink("Space mining", "EXOBASESDLC1") + " requires a rocket equipped with a " + global::STRINGS.UI.FormatAsLink("Drillcone", "NOSECONEHARVEST") + " and a cargo module.";
                }
            }
        }

        public static class FRONTEND {
            public static class CGSM {
                public static LocString STARMAP_OPT = "Starmap radius";
                public static LocString STARMAP_OPT_DESC = "Number of hexes from the center to an outermost hex on the starmap. The game's own clusters use 12 to 14.\n\nThe outermost planetoids of a very large starmap need long range rockets or refueling stops.";

                public static LocString NUM_PLANETOIDS_OPT = "Number of additional planetoids";
                public static LocString NUM_PLANETOIDS_OPT_DESC = "Planetoids besides the start and warp ones. Fewer are added if your DLCs do not provide enough different kinds. Individual planetoids can be turned off in the Scramble DLCs menu.\n\nMore planetoids means slower world generation and higher memory use.";

                public static LocString SCALE_POIS_OPT = "More space POIs on larger starmaps";
                public static LocString SCALE_POIS_OPT_DESC = "Repeat the harvestable space POIs selected below so that a starmap with a radius above 17 is not emptier than a smaller one.";

                public static LocString START_OPT = "Start Planetoid";
                public static LocString START_OPT_DESC = "Select your starting planetoid";

                public static LocString WARP_OPT = "Warp Planetoid";
                public static LocString WARP_OPT_DESC = "Select your teleport planetoid";

                public static LocString MINIBASE_FE_WORLDS_OPT = "Use MiniBase FE worlds?";
                public static LocString MINIBASE_FE_WORLDS_OPT_DESC = "Use MiniBase Forever Edition worlds for matching planetoids in the Scramble DLCs menu.";

                public static LocString FLEET_OPT = "Derelict ships";
                public static LocString FLEET_OPT_DESC = "Six rockets without a crew drift through space, waiting to be found. You dock with them, so this needs the Rocketry Expanded mod and does nothing without it.";

                public static LocString ADDITIONAL_PLANET_CAT = "Additional Planetoids";
                public static LocString SPACE_POIS_CAT = "Space POIs";
                public static LocString FIELDS_OPT = "New asteroid fields";
                public static LocString FIELDS_OPT_DESC = "Adds harvestable space POIs with oxylite, lime, phosphorite, diamond and fertilizer, which none of the others have. Larger starmaps get more of them.";

                public static LocString NUM_ARTIFACT_OPT = "Number of Artifact Only POIs";
                public static LocString NUM_ARTIFACT_OPT_DESC = "(Russell's Teapot, Gravitas Space Station, etc.)";
            }
        }
    }

    public static class CLUSTER_NAMES {
        public static class CGSM_CLUSTER {
            public static LocString NAME = "Cluster Generation Settings Manager";
            public static LocString DESCRIPTION = "CGSM generated cluster. To change planetoids please go back to the Mods menu and click CGSM's Options button.";
        }
    }

    public static class CREATURES {
        public static class SPECIES {
            public static class GEYSER {
                public static class MOLTEN_CARBON {
                    public static LocString NAME = "Carbon Volcano";
                    public static LocString DESC = "A large volcano that periodically erupts with Liquid Carbon.";
                }
                public static class MOLTEN_IRIDIUM {
                    public static LocString NAME = "Iridium Volcano";
                    public static LocString DESC = "A large volcano that rarely erupts, with a lot of Molten Iridium.";
                }
            }
        }
    }

    public static class WORLDS {
        public static class CGSM {
            public static LocString MARSHYMOONLET_NAME = "Marshy Asteroid(cgsm)";
            public static LocString MARSHYMOONLET_DESC = "A small location with an abundance of marshland.\n\n<smallcaps>While Marshy Asteroids offer an abundance of organic resources like Slime Mold and Algae, their air quality poses a significant disease risk for Duplicants.</smallcaps>. (customized by CGSM)";

            public static LocString TUNDRAMOONLET_NAME = "Tundra Asteroid(cgsm)";
            public static LocString TUNDRAMOONLET_DESC = "A small frozen planetoid with sub-zero temperatures.\n\n<smallcaps>Duplicants that travel to Tundra Asteroids will need to wear protective gear due to its harsh environment.</smallcaps>. (customized by CGSM)";

            public static LocString OLDHOME_NAME = "Veterra";
            public static LocString OLDHOME_DESC = "A mild, forested planetoid with two moons.\n\n<smallcaps>Someone ran experiments here. A silo with a working rocket platform leads down to an abandoned habitat, with everything a small crew needs once its broken wires are repaired. The test subjects are still asleep below it. The moons Calis and Gelis circle Veterra on opposite sides, moving on by one hex every 10 cycles and taking 180 cycles for a full turn. Rockets that land on a moon or wait in its orbit travel along with it.</smallcaps>";

            public static LocString LIMEMOON_NAME = "Calis";
            public static LocString LIMEMOON_DESC = "A small, dusty moon of Veterra that moves on by one hex every 10 cycles.\n\n<smallcaps>Regolith and sand all the way down to an old sea bed, which holds a limited deposit of Lime.</smallcaps>";

            public static LocString RIMEMOON_NAME = "Gelis";
            public static LocString RIMEMOON_DESC = "A small, frozen moon of Veterra that moves on by one hex every 10 cycles.\n\n<smallcaps>Oxylite froze into the center of this moon a long time ago. There is only so much of it.</smallcaps>";

            public static LocString DIAMONDSTRAIT_NAME = "Adamas";
            public static LocString DIAMONDSTRAIT_DESC = "A distant planetoid with a carbon volcano deep below a crater lake.\n\n<smallcaps>Gravitas pressed the volcano's carbon into diamonds here, with radbolts from a nuclear reactor. The carbon was free, the uranium came by rocket. When the rockets stopped, the reactor went cold and the crew left, all but one. The factory is broken, but not beyond repair. Bring Steel, Super Coolant and Enriched Uranium.</smallcaps>";

            public static LocString IRIDIUMMOONLET_NAME = "Iridia";
            public static LocString IRIDIUMMOONLET_DESC = "A small, distant planetoid covered by a sea of magma.\n\n<smallcaps>Iridium withstands the heat of magma, so spires of it rise out of the lava. More lies in the shielded islands below, next to a volcano that erupts with Molten Iridium. Only Duplicants with the best digging skills can mine it.</smallcaps>";

            public static LocString GRAVITASHOME_NAME = "Gravis";
            public static LocString GRAVITASHOME_DESC = "The planetoid Gravitas called home, built over from rim to rim.\n\n<smallcaps>A meteor hit the city and nobody got out. It is still stuck in the main street, below a field of shattered Solar Panels. The only way in is a small airlock at the edge. At the very bottom, behind two doors that lock from offices far above, Gravitas kept mutant seeds of its most important plants.</smallcaps>";

            public static LocString BAATOR_OILYSWAMPY_NAME = "Baator Oily Swampy Asteroid";
            public static LocString BAATOR_OILYSWAMPY_DESC = "The Oily Swampy Asteroid from the Baator mod";

            public static LocString BAATOR_COLDTERRA_NAME = "Baator Cold Terra Asteroid";
            public static LocString BAATOR_COLDTERRA_DESC = "The Cold Terra Asteroid from the Baator mod";

            public static LocString MARSHYSNAKES_NAME = "Marshy (Roller Snakes)";
            public static LocString MARSHYSNAKES_DESC = "The Marshy Asteroid customized by the Roller Snakes mod";

            public static LocString FIRESNAKES_NAME = "Superconductive (Roller Snakes)";
            public static LocString FIRESNAKES_DESC = "The Superconductive Asteroid customized by the Roller Snakes mod";

            public static LocString WATERSNAKES_NAME = "Water (Roller Snakes)";
            public static LocString WATERSNAKES_DESC = "The Water Asteroid customized by the Roller Snakes mod";

            public static LocString VANILLATETRAMENT_NAME = "Vanilla Tetrament Asteroid (Roller Snakes)";
            public static LocString VANILLATETRAMENT_DESC = "The large Tetrament Asteroid by the Roller Snakes mod";

            public static LocString TETRAMENT_NAME = "Tetrament Moonlet Asteroid (Roller Snakes)";
            public static LocString TETRAMENT_DESC = "The small Tetrament Asteroid by the Roller Snakes mod";

            public static LocString MINIBASE_NAME = "MiniBase";
            public static LocString MINIBASE_DESC = "The customizable starting asteroid from MiniBase Forever Edition.";

            public static LocString MINIBASEOILY_NAME = "MiniBase Oily Moonlet";
            public static LocString MINIBASEOILY_DESC = "An oil-rich moonlet from MiniBase Forever Edition. Enable Oil mini-moonlet in that mod's options to generate its teleporters.";

            public static LocString MINIBASEMARSHY_NAME = "MiniBase Marshy Moonlet";
            public static LocString MINIBASEMARSHY_DESC = "A MiniBase Forever Edition moonlet with the Experiment 52B resin tree.";

            public static LocString MINIBASENIOBIUM_NAME = "MiniBase Niobium Moonlet";
            public static LocString MINIBASENIOBIUM_DESC = "A MiniBase Forever Edition moonlet with magma and niobium.";

            public static LocString MINIBASEBADLANDS_NAME = "MiniBase FE Badlands Moonlet";
            public static LocString MINIBASERADIOACTIVEOCEAN_NAME = "MiniBase FE Radioactive Ocean Moonlet";
        }
    }
}
