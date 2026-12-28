using System.IO;
using Microsoft.Web.WebView2.Core;

namespace Ash;

internal sealed class DownloadTracker(BrowserState state)
{
    readonly Dictionary<Guid,CoreWebView2DownloadOperation> running=[];
    public event Action? Changed;
    public void Track(Guid space,CoreWebView2DownloadOperation operation)
    {
        var d=new DownloadRecord{SpaceId=space,FilePath=operation.ResultFilePath??"",
            FileName=Path.GetFileName(operation.ResultFilePath)??"Download",Started=DateTimeOffset.UtcNow,Phase=DownloadPhase.Downloading};
        state.DownloadHistory.Insert(0,d);running[d.Id]=operation;
        void Update(object? _,object e)
        {
            if(!running.ContainsKey(d.Id))return;
            try{
                if(!string.IsNullOrEmpty(operation.ResultFilePath))
                {
                    d.FilePath=operation.ResultFilePath;d.FileName=Path.GetFileName(d.FilePath);
                }
                d.Phase=operation.State switch
                {
                    CoreWebView2DownloadState.Completed=>DownloadPhase.Completed,
                    CoreWebView2DownloadState.Interrupted=>DownloadPhase.Interrupted,
                    _=>DownloadPhase.Downloading
                };
            }catch(InvalidOperationException){d.Phase=DownloadPhase.Interrupted;}
            catch(System.Runtime.InteropServices.COMException){d.Phase=DownloadPhase.Interrupted;}
            if(d.Phase!=DownloadPhase.Downloading){running.Remove(d.Id);operation.StateChanged-=Update;}
            Changed?.Invoke();
        }
        operation.StateChanged+=Update;Update(null,EventArgs.Empty);
    }
    public bool CanCancel(DownloadRecord d)=>d.Phase==DownloadPhase.Downloading&&running.ContainsKey(d.Id);
    public void Cancel(DownloadRecord d)
    {
        if(!CanCancel(d)||!running.TryGetValue(d.Id,out var op))return;
        try{if(op.State==CoreWebView2DownloadState.InProgress)op.Cancel();}
        catch(InvalidOperationException){MarkUnavailable(d);}
        catch(System.Runtime.InteropServices.COMException){MarkUnavailable(d);}
    }
    void MarkUnavailable(DownloadRecord d){running.Remove(d.Id);d.Phase=DownloadPhase.Interrupted;Changed?.Invoke();}
    public string Status(DownloadRecord d)
    {
        if(CanCancel(d)&&running.TryGetValue(d.Id,out var op))
        {
            try{
                if(op.State==CoreWebView2DownloadState.Completed)return "Completed";
                if(op.State==CoreWebView2DownloadState.Interrupted)return "Interrupted";
                return op.TotalBytesToReceive is ulong total&&total>0?$"{Math.Clamp(op.BytesReceived*100d/total,0,100):0}% • Downloading":$"{op.BytesReceived/1024d:0} KB • Downloading";
            }catch(InvalidOperationException){MarkUnavailable(d);}
            catch(System.Runtime.InteropServices.COMException){MarkUnavailable(d);}
        }
        return d.Phase==DownloadPhase.Completed?"Completed":"Interrupted";
    }
    public IEnumerable<DownloadRecord> Visible(Guid current,bool unlocked)=>DownloadHistory.Visible(state,current,unlocked);
}
