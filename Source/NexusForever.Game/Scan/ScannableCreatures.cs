using NexusForever.Game.Abstract.Entity;
using NexusForever.GameTable;
using NexusForever.GameTable.Model;

namespace NexusForever.Game.Scan
{
    /// <summary>
    /// The creatures that a Scientist scans for the scan missions of the Everstar Grove: which scan information (<c>PathScientistCreatureInfo</c>) each one
    /// has and how much of their mission each scan gives.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The client data does not link a creature to its scan information, the link is the mission: its ObjectId is the scan information and Jabbithole lists the
    /// creatures that it asks for ("BOTANY: Thrasher Ferns" 1516 asks for the Thrasher Fern, "BIOLOGY: Barkblight Eggs" 1517 for the Barkblight Egg and
    /// "ANALYSIS: Firestorm Fuel" 1518 for the Firestorm Fuel). The creature ids are the ones of the client with these names.
    /// </para>
    /// <para>
    /// The client data does not say how much a scan gives, the numbers are the percentages that the mission tracker of a video of the Scientist path of the
    /// Everstar Grove shows after each scan: the ferns 68% after two scans, the eggs 43%, 64%, 85% then complete, the fuel 28%, 56%, 83% then complete (so 3,
    /// 5 and 4 scans, the missions stay open for more scans after that). The step of each is worked out from them, they are not in any table.
    /// </para>
    /// </remarks>
    public static class ScannableCreatures
    {
        /// <summary>
        /// What a Scientist scans: its scan information, how much of its mission a scan gives, the zone where it can be scanned (0: anywhere), whether it
        /// can be scanned again after it was, the spell that the creature casts when it is scanned (0: only the ones of its scan information), whether the telegraph of that
        /// spell covers the players around the creature, and the reticle that a Scientist casts on the creature while it is in sight (0: none).
        /// </summary>
        public readonly record struct ScanTarget(uint PathScientistCreatureInfoId, float PercentPerScan, uint ZoneId = 0u, bool Repeatable = false, uint CastSpell4Id = 0u, bool CastSpellHitsOthers = false, uint ReticleSpell4Id = 0u, uint AltZoneId = 0u);

        // the Everstar Grove
        private const uint EverstarGroveZoneId = 1414u;

        // the Northern Wilds (the zone of the Exo-Lab 729 is a child of it, 729 > 596 > 590 > 35, and 590 is the zone of the achievements of the zone)
        private const uint NorthernWildsZoneId = 590u;

        // "Eldan Power - Scientist - RawScan - Northern Wilds" (the buff is named "Eldan Infusion", "Dispellable", "Increases Assault and Support Power by 5%" in the video): cast
        // time 4 s with a friendly telegraph (circle of radius 9, "Self" only in the client data, which the engine takes for the caster alone: `SpellParameters.TelegraphHitsOthers`)
        // and, for the units in it for 10 minutes, a UnitPropertyModifier of 1.05 on AssaultRating and on SupportRating (+5%)
        private const uint EldanStatueSpell4Id = 40380u;

        // "Eldan Statue - Northern Wilds - Scientist Reticle": a Fluff that stays until it is cancelled, with the visual group 10569 (Redical_Overlay_Scientist.m3), on a unit: the
        // blue scan marker that hangs over the head of the statue in the video (5:59). No table says who casts it: cast from the Scientist on the statue the marker followed the
        // player (the visual is on the caster), so `PathManager` sends it as a cast of the statue, to the Scientist alone.
        private const uint EldanStatueReticleSpell4Id = 49505u;

        private static readonly Dictionary<uint /*creature*/, ScanTarget> Targets = new()
        {
            // BOTANY: Thrasher Ferns (mission 1516)
            { 28318u, new ScanTarget(327u, 34f) },
            { 30675u, new ScanTarget(327u, 34f) },

            // BIOLOGY: Barkblight Eggs (mission 1517)
            { 28317u, new ScanTarget(328u, 21.333f) },
            { 28876u, new ScanTarget(328u, 21.333f) },

            // ANALYSIS: Firestorm Fuel (mission 1518). Found with the user: the fuel cannot be selected, so cannot be scanned, by a Scientist who does not have the mission yet (a
            // character that never had the mission 1518 never scanned one, the one that did had started it by hand). The three scan missions (1516, 1517, 1518) are therefore
            // started when the Scientist enters the Everstar Grove (the user's choice, the video has them start with the first scan: PathManager.IsStartedByZone).
            { 28320u, new ScanTarget(329u, 27.75f) },

            // The "Eldan Information Construct" of Exo-Lab 71, the Arboretum, is not asked for by any mission of the zone: scanning it plays the progress report of
            // the lab and gives the achievements "More Information Than You Require" (5459) and "Information Construct" (5361).
            // The client data does not link it to a scan information. 762 is the one of the mission "DIAGNOSTICS: Sentient Creations" (3269, "Scan the Eldan
            // Information Constructs", of the Defile, a checklist of 3): found with the user and `!entity scaninfo`, the client then shows the scan icon over the
            // construct with the tooltip "??? (Scientist mission)" (a mission that the player has not unlocked). The icon that the interface draws over a unit
            // (RewardIcons, from the reward info of the unit) comes from a Scientist mission linked to its scan information or from a spell reward; 389, 45, 150
            // (no mission, no spell) and 497 (a Fluff spell) did not show it, the information of a mission of the zone (327) did.
            // Scanned once per character, like the other targets: its icon goes away after the scan (a first version let it be scanned again to read the report again, the
            // icon then stayed).
            // The same construct (a Deradune template) is in the Exo-Lab 729 of the Northern Wilds, behind the locked door of the Scientist puzzle: it is a different path of the Scientist
            // (found with the user), the report is the one of the Stratospire and it gives the Caretaker Archive "SciCA15 - Stratospire" (achievement 3363).
            { 25040u, new ScanTarget(762u, 0f, EverstarGroveZoneId, false, 0u, false, 0u, NorthernWildsZoneId) },

            // The "Door Control Panel" on the outside of the locked door of the Blighted Tunnel (the Scientist puzzle): a Scientist scans it to start the puzzle and, once it
            // is solved, to open the door, so it can be scanned again. Same scan information (and icon) as the construct, as nothing links it to one either.
            { 59084u, new ScanTarget(762u, 0f, EverstarGroveZoneId, true) },

            // The "Eldan Statue - Scientist Scan - NorthernWilds" (37219, the path start of the Eldan Statue extra of the video, up a trail behind the Dominion camp of Bloodbloom
            // Vale): the creature that its own scan information (497, "Eldan Infusion", a Fluff spell, "Infuse yourself with the power of the Eldan.", a raw scan with no
            // mission) is for. It blasts an area of friendly effect "just in front of it" (the user), the spell above, which a Scientist can renew by scanning it again.
            // The first version used the information 762 of the construct, which showed no scan icon over the statue (the user): 497 is sent with the flag of a raw scan.
            { 37219u, new ScanTarget(497u, 0f, EverstarGroveZoneId, true, EldanStatueSpell4Id, true, EldanStatueReticleSpell4Id) },

            // The "Livingroot Keeper (Scorched)" (28826) of the Elderoot Refuge, there once Elderoot is dead (quest 8784 achieved): a Scientist that scans one reads a line of lore
            // (ScorchedLivingrootKeeperEntityScript). Scan information 762 for the icon, like the other extras, and once per keeper like the construct, so that the icon goes away.
            { 28826u, new ScanTarget(762u, 0f, EverstarGroveZoneId, false) },

            // The Northern Wilds (episode 28 "Cold Science"). Same way as above: the mission links the scan information, Jabbithole names the creatures. The number of scans is the one
            // of the video of the Scientist path of the zone by CutenessDoom: 3 crystals, 3 Dominion turrets and "15 scans" for the Skeech (the progress "appears to vary based on
            // what you're scanning", the video does not give the step of each creature: an even step here).

            // ANALYSIS: Turning the Tide (mission 42, information 34, "Hack the Dominion Turrets and the Secure Dominion Database"): Inactive Dominion Turret, Dominion Secure Database.
            // The information has the "Hacking - Scan Spell" 49878 that the creature casts when it is scanned.
            // The video: scanning a turret unlocks the mission, a mini game follows (press the interact key when the gauge reaches the mark) that turns the turret against the Dominion
            // until an enemy destroys it, and "you need to activate three of them". The mini game is not done here: a scan is a successful hack. The database is not in the video.
            { 18680u, new ScanTarget(34u, 33.334f) },
            { 19053u, new ScanTarget(34u, 33.334f) },

            // CHEMISTRY: Vitalium Crystals (mission 160, information 130, "Gather data on the Vitalium Crystals around the crash site"), spell 26247 "Vitalium Glow - Scan Spell": the
            // first scan gives a temporary healing aura, scanning goes on after the 3 scans of the mission
            { 15888u, new ScanTarget(130u, 34f) },
            { 50815u, new ScanTarget(130u, 34f) },

            // The video of the Scientist missions of the zone says that "at Coldburrow Cavern you'll be able to complete the biology mission Skeech Physiology" by scanning "any Skeech or Skeech
            // related object in the area". A restriction of the scan to the two zones of the cavern (604 and 609) was tried after a screenshot of Skeech Scratchers with the icon, and taken
            // out at once: the user wants the icons on the Skeech as in the video (the icon over the Skeech at the entrance of the cavern is seen there), so they stay on every zone.
            // BIOLOGY: Skeech Physiology (mission 648, information 128, "Scan the Skeech of the Northern Wilds"): the Skeech of Jabbithole's list for the mission (Coldburrow Xenobreeder,
            // Skeech Shaman, Skeech Frostlord, Skeech Diviner, Skeech Scratcher, Fierce Skeech Scratcher), all their rows of the client data that are not the "[deprTEMPLATE]" ones
            { 36884u, new ScanTarget(128u, 6.667f) },
            { 3850u,  new ScanTarget(128u, 6.667f) },
            { 11912u, new ScanTarget(128u, 6.667f) },
            { 26049u, new ScanTarget(128u, 6.667f) },
            { 11917u, new ScanTarget(128u, 6.667f) },
            { 11907u, new ScanTarget(128u, 6.667f) },
            { 11913u, new ScanTarget(128u, 6.667f) },
            { 11910u, new ScanTarget(128u, 6.667f) },
            { 3852u,  new ScanTarget(128u, 6.667f) },
            { 11081u, new ScanTarget(128u, 6.667f) },
            { 14054u, new ScanTarget(128u, 6.667f) },
            { 14055u, new ScanTarget(128u, 6.667f) },
            { 36429u, new ScanTarget(128u, 6.667f) },
            { 36444u, new ScanTarget(128u, 6.667f) },

            // The three "Tower Control Panel" (11181 centre, 11188 and 11189, "Panneau de controle de la Tour ancestrale") of the Ancient Tower, the consoles that hold the crystals of the
            // quest "Empowered Tower": a Scientist scans each of them for a hint about the locked door of the Exo-Lab 729 and the checklist achievement "Tower Control Panels" (3362, "Scan
            // three control panels") ticks one entry for each (AncientTowerControlPanelEntityScript). Found with the user: the "Security Panel" (50726, "Raw Scan Puzzle - Northern Wilds -
            // Stratospire Tower"), the first guess, was not the panel that they meant. The client data does not link a creature to its scan information (it is a raw scan, no mission asks
            // for it): 506 is a guess, the bare raw scan next to the 497 of the Eldan Statue of the same zone (no buff, no loot, no mission), which gives the scan icon and nothing else.
            // Scanned once per character like the other extras.
            { 11181u, new ScanTarget(506u, 0f, NorthernWildsZoneId) },
            { 11188u, new ScanTarget(506u, 0f, NorthernWildsZoneId) },
            { 11189u, new ScanTarget(506u, 0f, NorthernWildsZoneId) }
        };

        /// <summary>
        /// Return the scan information of the supplied creature, if a Scientist can scan it.
        /// </summary>
        public static bool TryGetTarget(uint creatureId, out ScanTarget target)
        {
            return Targets.TryGetValue(creatureId, out target);
        }

        /// <summary>
        /// Return the scan information of the supplied entity, if a Scientist can scan it where it is.
        /// </summary>
        /// <param name="allowUnknownZone">
        /// Whether an entity that has no zone yet is accepted: the zone of an entity is only worked out once it is on the map, and the players can see it before that
        /// (the first test of the construct on a login inside the Arboretum sent nothing to the client for that reason).
        /// </param>
        public static bool TryGetTarget(IWorldEntity entity, out ScanTarget target, bool allowUnknownZone = false)
        {
            if (!Targets.TryGetValue(entity.CreatureId, out target))
                return false;

            if (target.ZoneId == 0u)
                return true;

            if (entity.Zone == null)
                return allowUnknownZone;

            return IsInZone(entity.Zone, target.ZoneId) || (target.AltZoneId != 0u && IsInZone(entity.Zone, target.AltZoneId));
        }

        private static bool IsInZone(WorldZoneEntry zone, uint zoneId)
        {
            for (int depth = 0; zone != null && depth < 8; depth++)
            {
                if (zone.Id == zoneId)
                    return true;

                zone = zone.ParentZoneId != 0u ? GameTableManager.Instance.WorldZone.GetEntry(zone.ParentZoneId) : null;
            }

            return false;
        }

        /// <summary>
        /// Return the scan target of the supplied <c>PathScientistCreatureInfo</c>, if it is one of the Everstar Grove.
        /// </summary>
        public static bool TryGetTargetByInfo(uint creatureInfoId, out ScanTarget target)
        {
            foreach (ScanTarget candidate in Targets.Values)
            {
                if (candidate.PathScientistCreatureInfoId != creatureInfoId)
                    continue;

                target = candidate;
                return true;
            }

            target = default;
            return false;
        }

        /// <summary>
        /// Return the creatures that share the supplied <c>PathScientistCreatureInfo</c>.
        /// </summary>
        public static IReadOnlyCollection<uint> GetCreatureIds(uint creatureInfoId)
        {
            return Targets
                .Where(t => t.Value.PathScientistCreatureInfoId == creatureInfoId)
                .Select(t => t.Key)
                .ToList();
        }
    }
}
