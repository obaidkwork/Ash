using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Principal;
using Microsoft.Win32.SafeHandles;

namespace Ash.Setup;

internal static class InteractiveUserProfile
{
    const uint PROCESS_QUERY_LIMITED_INFORMATION=0x1000;
    const uint TOKEN_DUPLICATE=0x0002,TOKEN_IMPERSONATE=0x0004,TOKEN_QUERY=0x0008;
    static readonly Guid LocalAppData=new("F1B32785-6FBA-4FCF-9D55-7B8E7F157091");
    [DllImport("user32.dll")] static extern IntPtr GetShellWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window,out uint processId);
    [DllImport("kernel32.dll",SetLastError=true)] static extern SafeFileHandle OpenProcess(uint access,bool inherit,uint processId);
    [DllImport("advapi32.dll",SetLastError=true)] static extern bool OpenProcessToken(SafeFileHandle process,uint access,out SafeAccessTokenHandle token);
    [DllImport("advapi32.dll",SetLastError=true)] static extern bool GetTokenInformation(SafeAccessTokenHandle token,int infoClass,out int elevation,int length,out int returned);
    [DllImport("advapi32.dll",SetLastError=true)] static extern bool DuplicateTokenEx(SafeAccessTokenHandle token,uint access,IntPtr attributes,int level,int type,out SafeAccessTokenHandle duplicate);
    [DllImport("shell32.dll")] static extern int SHGetKnownFolderPath(in Guid folderId,uint flags,SafeAccessTokenHandle token,out IntPtr path);

    public static void Remove()
    {
        var shell=GetShellWindow();
        if(shell==IntPtr.Zero||GetWindowThreadProcessId(shell,out var pid)==0||pid==0)
            throw new IOException("The interactive Windows desktop is not available. No local data was removed.");
        using var process=OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION,false,pid);
        if(process.IsInvalid||!OpenProcessToken(process,TOKEN_DUPLICATE|TOKEN_QUERY,out var token))
            throw new Win32Exception(Marshal.GetLastWin32Error());
        using(token)
        {
            if(!GetTokenInformation(token,20,out var elevation,sizeof(int),out _))
                throw new Win32Exception(Marshal.GetLastWin32Error());
            if(elevation!=0)throw new IOException("The Windows desktop is running elevated. Local data cleanup requires a normal desktop user.");
            if(!DuplicateTokenEx(token,TOKEN_IMPERSONATE|TOKEN_QUERY|TOKEN_DUPLICATE,IntPtr.Zero,2,2,out var interactive))
                throw new Win32Exception(Marshal.GetLastWin32Error());
            using(interactive)
            {
                // UAC can be approved using another administrator's credentials;
                // neither the elevated account's environment nor an argument from
                // the caller may supply the path. Use the interactive shell's
                // known folder, and perform all filesystem operations under its token.
                WindowsIdentity.RunImpersonated(interactive,()=>
                {
                    var hr=SHGetKnownFolderPath(in LocalAppData,0,interactive,out var pointer);
                    try
                    {
                        if(hr!=0)Marshal.ThrowExceptionForHR(hr);
                        string local=Marshal.PtrToStringUni(pointer)??throw new IOException("The user's local application data folder is unavailable.");
                        // Ash's WebView2 child processes can take a moment to release
                        // their profile. Never kill unrelated processes or schedule
                        // a privileged deletion after reboot.
                        var until=DateTime.UtcNow.AddSeconds(8);
                        while(true)
                        {
                            try{LocalProfileCleanup.Remove(local);return;}
                            catch(IOException) when(DateTime.UtcNow<until){Thread.Sleep(400);}
                            catch(UnauthorizedAccessException) when(DateTime.UtcNow<until){Thread.Sleep(400);}
                        }
                    }
                    finally{if(pointer!=IntPtr.Zero)Marshal.FreeCoTaskMem(pointer);}
                });
            }
        }
    }
}
