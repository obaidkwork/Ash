using System.Buffers.Binary;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Security.Principal;
using System.Text;

namespace Ash;

// Per-user, per-logon-session handoff; bounded protocol with acknowledgement.
// A second invocation cannot create another browser profile or execute commands.
internal sealed class ExternalUrlPipe:IDisposable
{
    const int MaxBytes=32768;
    readonly CancellationTokenSource stopped=new();
    readonly Task worker;
    static string Name=>"Ash.Browser.Open."+WindowsIdentity.GetCurrent().User!.Value+"."+Process.GetCurrentProcess().SessionId;
    public ExternalUrlPipe(Func<string,Task<bool>> accept)
    {
        string name=Name;
        worker=Task.Run(()=>Listen(name,accept,stopped.Token));
    }
    static async Task Listen(string name,Func<string,Task<bool>> accept,CancellationToken token)
    {
        while(!token.IsCancellationRequested)
        {
            try
            {
                using var server=new NamedPipeServerStream(name,PipeDirection.InOut,1,PipeTransmissionMode.Byte,PipeOptions.Asynchronous|PipeOptions.CurrentUserOnly);
                await server.WaitForConnectionAsync(token);
                using var timeout=CancellationTokenSource.CreateLinkedTokenSource(token);timeout.CancelAfter(TimeSpan.FromSeconds(8));
                var header=new byte[4];await server.ReadExactlyAsync(header,timeout.Token);
                int length=BinaryPrimitives.ReadInt32LittleEndian(header);
                if(length<=0||length>MaxBytes)continue;
                var bytes=new byte[length];await server.ReadExactlyAsync(bytes,timeout.Token);
                var url=DefaultBrowserContract.NormalizeUrl(new UTF8Encoding(false,true).GetString(bytes));
                bool accepted=url!=null&&await accept(url).WaitAsync(timeout.Token);
                await server.WriteAsync(new byte[]{accepted?(byte)1:(byte)0},timeout.Token);
                await server.FlushAsync(timeout.Token);
            }
            catch(OperationCanceledException)when(token.IsCancellationRequested){break;}
            catch(Exception ex)when(ex is IOException or OperationCanceledException or ArgumentException or UnauthorizedAccessException or InvalidOperationException)
            {
                System.Diagnostics.Debug.WriteLine(ex);
                if(!token.IsCancellationRequested)try{await Task.Delay(100,token);}catch(OperationCanceledException){break;}
            }
        }
    }
    public static async Task<bool> Send(string url)
    {
        try
        {
            var normalized=DefaultBrowserContract.NormalizeUrl(url);
            if(normalized==null)return false;
            var bytes=Encoding.UTF8.GetBytes(normalized);
            if(bytes.Length>MaxBytes)return false;
            using var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(8));
            using var client=new NamedPipeClientStream(".",Name,PipeDirection.InOut,PipeOptions.Asynchronous|PipeOptions.CurrentUserOnly);
            await client.ConnectAsync(timeout.Token);
            var header=new byte[4];BinaryPrimitives.WriteInt32LittleEndian(header,bytes.Length);
            await client.WriteAsync(header,timeout.Token);await client.WriteAsync(bytes,timeout.Token);
            await client.FlushAsync(timeout.Token);
            var ack=new byte[1];await client.ReadExactlyAsync(ack,timeout.Token);return ack[0]==1;
        }
        catch(Exception ex)when(ex is IOException or OperationCanceledException or UnauthorizedAccessException or InvalidOperationException or ArgumentException)
        {System.Diagnostics.Debug.WriteLine(ex);return false;}
    }
    public void Dispose()
    {
        stopped.Cancel();
        _=worker.ContinueWith(_=>stopped.Dispose(),TaskScheduler.Default);
    }
}
