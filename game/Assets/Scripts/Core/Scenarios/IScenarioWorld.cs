using System.Numerics;
using Golden.Core.Ids;
using Golden.Core.Session;

namespace Golden.Core.Scenarios
{
    /// <summary>Performs scenario steps against a session (docs/specs/11-playground.md rule 3.3.1). Every method is called once per runner update while its step runs.</summary>
    public interface IScenarioWorld
    {
        /// <summary>The current session; it changes after <see cref="NewGame"/> and <see cref="SaveAndReload"/>.</summary>
        GameSession Session { get; }

        /// <summary>The player's position.</summary>
        Vector3 PlayerPosition { get; }

        /// <summary>Called first in every runner update: <paramref name="deltaSeconds"/> of play pass.</summary>
        void Advance(double deltaSeconds);

        /// <summary>Starts a fresh session; <see cref="StepStatus.PASSED"/> once it exists.</summary>
        StepStatus NewGame();

        /// <summary>Moves the player toward <paramref name="destination"/>; <see cref="StepStatus.PASSED"/> within 0.5 m of it.</summary>
        StepStatus WalkTo(Vector3 destination);

        /// <summary>Later collection requests aim at <paramref name="zone"/>.</summary>
        void SetTarget(ZoneId zone);

        /// <summary>One click; <see cref="StepStatus.RUNNING"/> until the use happened, <see cref="StepStatus.PASSED"/> when it collected.</summary>
        StepStatus Use();

        /// <summary>One frame of a hold; <paramref name="held"/> false ends the hold.</summary>
        StepStatus HoldFrame(bool held);

        /// <summary>Runs the action of the station <paramref name="stationId"/>.</summary>
        StepStatus Interact(string stationId);

        /// <summary>Purchases <paramref name="item"/>; <see cref="StepStatus.PASSED"/> when the purchase went through.</summary>
        StepStatus Buy(CatalogItemId item);

        /// <summary>Equips <paramref name="equipment"/>; <see cref="StepStatus.PASSED"/> once it is equipped.</summary>
        StepStatus Equip(EquipmentId equipment);

        /// <summary>Saves and builds a new session from the save; <see cref="StepStatus.PASSED"/> once the new session exists.</summary>
        StepStatus SaveAndReload();

        /// <summary>Checks that <paramref name="zone"/> blocks the player exactly when <paramref name="blocked"/>; <paramref name="detail"/> names a failure.</summary>
        StepStatus CheckBlocked(ZoneId zone, bool blocked, out string detail);

        /// <summary>The position of the station <paramref name="stationId"/>.</summary>
        Vector3 StationPosition(string stationId);
    }
}
