namespace Ash;

public sealed record SessionRecoveryMessage(string Title,string Detail);

/// <summary>Snapshot startup recovery before autosaves clear the store flags.
/// Only the first normal window receives the generic, non-sensitive notice.</summary>
public sealed class SessionRecoveryNotice(bool interruptedSave,bool backup,bool unreadable)
{
    SessionRecoveryMessage? pending=interruptedSave
        ?new("Session recovered","Ash recovered a completed session snapshot after an interrupted save.")
        :backup?new("Session recovered","Ash recovered your previous session from its local backup.")
        :unreadable?new("Session could not be read","Ash will preserve the damaged session file before saving a new session.")
        :null;

    public SessionRecoveryMessage? Take(bool privateWindow)
    {
        if(privateWindow)return null;
        var result=pending;pending=null;return result;
    }
}
