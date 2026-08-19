namespace RE4DiscordBot.Core;

public record GameEvent(
    string CommandName,
    string RequestedBy,
    DateTime Timestamp,
    Dictionary<string, object> Parameters
);