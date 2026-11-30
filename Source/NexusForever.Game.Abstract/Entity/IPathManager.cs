using NexusForever.Database.Character;
using NexusForever.Network.World.Message.Static;

namespace NexusForever.Game.Abstract.Entity
{
    public interface IPathManager : IDatabaseCharacter, IEnumerable<IPathEntry>
    {
        /// <summary>
        /// Checks to see if supplied <see cref="Static.PlayerPath.Path"/> is active.
        /// </summary>
        bool IsPathActive(Static.PlayerPath.Path pathToCheck);

        /// <summary>
        /// Attempts to activate supplied <see cref="Static.PlayerPath.Path"/>. 
        /// </summary>
        void ActivatePath(Static.PlayerPath.Path pathToActivate);

        /// <summary>
        /// Checks if supplied <see cref="Static.PlayerPath.Path"/> is unlocked. 
        /// </summary>
        bool IsPathUnlocked(Static.PlayerPath.Path pathToUnlock);

        /// <summary>
        /// Attemps to unlock supplied <see cref="Static.PlayerPath.Path"/>.
        /// </summary>
        void UnlockPath(Static.PlayerPath.Path pathToUnlock);

        /// <summary>
        /// Add XP to the current <see cref="Static.PlayerPath.Path"/>.
        /// </summary>
        void AddXp(uint xp);

        /// <summary>
        /// Returns the current level of the player's active <see cref="Static.PlayerPath.Path"/>, or 0 if no path is active.
        /// </summary>
        uint GetCurrentLevel();

        /// <summary>
        /// Returns the count of completed path missions belonging to the supplied PathEpisodeId.
        /// </summary>
        uint GetCompletedMissionCount(uint pathEpisodeId);

        /// <summary>
        /// Returns the <see cref="Static.PlayerPath.PathMissionState"/> of supplied path mission id, or
        /// <see cref="Static.PlayerPath.PathMissionState.NoMission"/> if it isn't known to this player.
        /// </summary>
        Static.PlayerPath.PathMissionState GetMissionState(uint pathMissionId);

        /// <summary>
        /// Activate the supplied path mission id for the player's current active path.
        /// </summary>
        void ActivateMission(uint pathMissionId);

        /// <summary>
        /// Complete the supplied path mission of the player if it is started: the progress is told to the client and the Path XP of a mission is given.
        /// </summary>
        void CompleteMission(uint pathMissionId);

        /// <summary>
        /// Count an improvement that the Settler built (or paid for) at the depot of the supplied hub on its "EXPANSION" mission: it is complete once <see cref="NexusForever.GameTable.Model.PathSettlerHubEntry.MissionCount"/> are.
        /// </summary>
        void ReportSettlerImprovementBuilt(uint hubId);

        /// <summary>
        /// Invoked when the player moves to a new zone: the missions of the episodes that cover the zone start (see <c>PathManager.StartMissionsOfCurrentZone</c>).
        /// </summary>
        void OnZoneUpdate();

        /// <summary>
        /// Invoked when the loading screen of <see cref="IPlayer"/> is removed.
        /// </summary>
        void OnEnteredWorld();

        /// <summary>
        /// Invoked when <see cref="IPlayer"/> completed a quest.
        /// </summary>
        void OnQuestCompleted(ushort questId);

        /// <summary>
        /// Update the Explorer Cartography missions (PathMissionTypeEnum 16) of the supplied map zone with how much of the zone map the player has explored.
        /// </summary>
        void ReportCartographyProgress(uint mapZoneId);

        /// <summary>
        /// Update progress of any active path missions matching supplied <see cref="Static.PlayerPath.PathMissionTrigger"/> and data.
        /// </summary>
        void MissionObjectiveUpdate(Static.PlayerPath.PathMissionTrigger trigger, uint creature2Id, uint targetGroupId, uint progress);

        /// <summary>
        /// Update progress of an Explorer path mission's node-reach objective, as self-reported by the client.
        /// </summary>
        void ReportExplorerNodeProgress(uint pathMissionId, uint nodeIndex);

        /// <summary>
        /// Mark an Explorer path mission's power-map minigame as complete, as self-reported by the client.
        /// </summary>
        void ReportExplorerPowerMapComplete(uint pathMissionId);

        /// <summary>
        /// Update progress of an Explorer scavenger hunt mission, as self-reported by the client.
        /// </summary>
        void ReportExplorerSearching(uint clueId);

        /// <summary>
        /// Spawn a Scientist path scanbot for the player, using the PathScientistScanBotProfile id supplied.
        /// </summary>
        void RequestScanbot(uint scanBotProfileId);

        /// <summary>
        /// Dismiss the player's active scanbot, if any, and start its cooldown.
        /// </summary>
        void DismissScanbot();

        /// <summary>
        /// Invoked when the Scientist uses their path action (the G key, the Scan button of the tracker) while their scanbot is out: the scanbot scans the
        /// creature that the Scientist has selected, or is dismissed when there is nothing to scan.
        /// </summary>
        void OnScanbotPathAction();

        /// <summary>
        /// Invoked when the supplied entity came into sight of the player: a Scientist is told which creatures they can scan.
        /// </summary>
        void OnEntityVisible(IWorldEntity entity);

        /// <summary>
        /// Scan the supplied unit for a Scientist: the creature reacts, and the scan missions that ask for it move along.
        /// </summary>
        void ScanUnit(uint unitId);

        /// <summary>
        /// Invoked once a requested scanbot has actually been added to the map and been assigned a real guid.
        /// </summary>
        void OnScanBotAdded(uint guid);

        /// <summary>
        /// Re-check every active Scientist Datacube Discovery mission against the player's current
        /// <see cref="IDatacubeManager"/> state - call after any datacube/datacube volume is granted.
        /// </summary>
        void ReportDatacubeProgress();

        /// <summary>
        /// Start a Scientist Experimentation attempt for the supplied active path mission id, sending the
        /// mission's 4 sample choices to the client.
        /// </summary>
        void RequestExperimentation(uint pathMissionId);

        /// <summary>
        /// Submit an Experimentation attempt for the player's currently active Experimentation session, if any.
        /// </summary>
        void AttemptExperimentation(List<uint> choices);

        /// <summary>
        /// Invoked each world tick with the delta since the previous tick occurred.
        /// </summary>
        void Update(double lastTick);

        void SendInitialPackets();
        void SendSetUnitPathTypePacket();
        void SendServerPathActivateResult(GenericError result = GenericError.Ok);
        void SendServerPathUnlockResult(GenericError result = GenericError.Ok);
    }
}