using DTOs;

namespace SDKInterface;

public enum HeartbeatReceiveResult
{
    Unauthorized,   // missing or invalid API key
    Disabled,       // key is valid, but heartbeat monitoring is switched off for the project
    Accepted
}

public interface IHeartbeatService
{
    Task<HeartbeatReceiveResult> ReceiveHeartbeat(string apiKey, HeartbeatRequest request);

    /// <summary>Returns null when the project does not exist.</summary>
    Task<HeartbeatStatusResponse?> GetHeartbeatStatus(int projectId);

    /// <summary>Returns false when the project does not exist.</summary>
    Task<bool> SetHeartbeatEnabled(int projectId, bool enabled);
}