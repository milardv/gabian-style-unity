using UnityEngine;
namespace GabianStyle {
// A single physical vehicle cannot be controlled by a player and an agent together.
public sealed class AgentVehicleOccupant:MonoBehaviour {
 public string agentId;
 public static bool IsOccupied(Component vehicle){var seat=vehicle?vehicle.GetComponent<AgentVehicleOccupant>():null;return seat&&!string.IsNullOrEmpty(seat.agentId);}
}
}
