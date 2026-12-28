using System.IO;

namespace Ash.Setup;

/// <summary>Only retry the Windows errors associated with a temporarily locked directory.
/// The source must remain in place and destination must not exist before every retry.</summary>
public static class InstallMoveRetry
{
    public static bool IsTransient(Exception e)
    {
        if(e is UnauthorizedAccessException)return true;
        if(e is not IOException)return false;
        int code=e.HResult&0xffff;
        return code is 5 or 32 or 33 or 145; // access denied, sharing, lock, directory not empty
    }
    public static void Run(Action move,Func<bool> sourceIntact,Action<int>? waiting=null,int maxAttempts=121,Action? delay=null)
    {
        if(maxAttempts<1)throw new ArgumentOutOfRangeException(nameof(maxAttempts));
        delay??=()=>Thread.Sleep(500);
        for(int attempt=1;;attempt++)
        {
            try{move();return;}
            catch(Exception e)when(IsTransient(e)&&sourceIntact())
            {
                if(attempt>=maxAttempts)
                    throw new IOException("Ash application files are still in use or access is denied. Close Ash, then retry setup. Windows: "+e.Message,e);
                waiting?.Invoke(attempt);delay();
            }
        }
    }
    public static void DirectoryMove(string source,string destination,Action<int>? waiting=null)
        =>Run(()=>Directory.Move(source,destination),()=>Directory.Exists(source)&&!Directory.Exists(destination)&&!File.Exists(destination),waiting);
}
