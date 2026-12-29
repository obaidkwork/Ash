namespace Ash.Setup;

// Independent of elevation and of the WPF Loaded event: the operation begins
// only when the user activates Install/Uninstall or explicitly retries.
public enum SetupStage { Ready, Running, Failed, Complete }
public sealed class SetupFlow(bool removing)
{
    public SetupStage Stage {get;private set;}=SetupStage.Ready;
    public bool Busy=>Stage==SetupStage.Running;
    public string PrimaryLabel=>Stage switch
    {
        SetupStage.Ready=>removing?"Uninstall":"Install",
        SetupStage.Failed=>"Retry",
        SetupStage.Complete=>"Done",
        _=>""
    };
    public bool ShowOpenAsh=>!removing&&Stage==SetupStage.Complete;
    public bool ShowRemoveLocalData=>removing&&Stage==SetupStage.Ready;
    public bool RemoveLocalData {get;private set;}
    public bool CanClose=>!Busy;
    public bool TryBegin(bool removeLocalData=false)
    {
        if(Stage is not (SetupStage.Ready or SetupStage.Failed))return false;
        // Freeze the user's explicit choice for retries, including when the
        // application is uninstalled but local data is still being removed.
        if(Stage==SetupStage.Ready)RemoveLocalData=removing&&removeLocalData;
        Stage=SetupStage.Running;return true;
    }
    public void Finish(bool success)
    {
        if(Stage==SetupStage.Running)Stage=success?SetupStage.Complete:SetupStage.Failed;
    }
    public bool ShouldOpenAsh(bool selected)=>ShowOpenAsh&&selected;
}
