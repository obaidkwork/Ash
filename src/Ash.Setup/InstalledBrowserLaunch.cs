using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace Ash.Setup;

// Ask the interactive Explorer desktop to open the fixed installed executable,
// not Process.Start from the elevated installer. This preserves the desktop
// user's identity even if another administrator supplied UAC credentials.
internal static class InstalledBrowserLaunch
{
    const uint PROCESS_QUERY_LIMITED_INFORMATION=0x1000, TOKEN_QUERY=0x0008;
    [DllImport("user32.dll")] static extern IntPtr GetShellWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window,out uint processId);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool AllowSetForegroundWindow(uint processId);
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr window);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr window);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr window);
    [DllImport("user32.dll")] static extern bool ShowWindowAsync(IntPtr window,int command);
    [DllImport("kernel32.dll",SetLastError=true)] static extern SafeFileHandle OpenProcess(uint access,bool inherit,uint processId);
    [DllImport("advapi32.dll",SetLastError=true)] static extern bool OpenProcessToken(SafeFileHandle process,uint access,out SafeFileHandle token);
    [DllImport("advapi32.dll",SetLastError=true)] static extern bool GetTokenInformation(SafeFileHandle token,int infoClass,out int elevation,int length,out int returned);
    static uint ShellProcess()
    {
        var shell=GetShellWindow();
        if(shell==IntPtr.Zero||GetWindowThreadProcessId(shell,out var pid)==0||pid==0)
            throw new InvalidOperationException("The interactive Windows desktop is not available.");
        return pid;
    }
    static void RequireUnelevated(uint pid)
    {
        using var process=OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION,false,pid);
        if(process.IsInvalid||!OpenProcessToken(process,TOKEN_QUERY,out var token))
            throw new Win32Exception(Marshal.GetLastWin32Error());
        using(token)
        {
            if(!GetTokenInformation(token,20,out var elevation,sizeof(int),out _))
                throw new Win32Exception(Marshal.GetLastWin32Error());
            if(elevation!=0)throw new InvalidOperationException("Windows Explorer is running as administrator.");
        }
    }
    public static async Task OpenAsync(string installDirectory,string workingDirectory,IntPtr setupWindow)
    {
        var exe=Path.Combine(installDirectory,"Ash.exe");
        if(!InstallerFiles.OwnsDirectory(installDirectory)||!File.Exists(exe))
            throw new IOException("The Ash installation could not be located.");
        InstallerFiles.RejectReparseTree(installDirectory);
        uint pid=ShellProcess();RequireUnelevated(pid);
        // CLSID_ShellWindows / SWC_DESKTOP / SWFO_NEEDDISPATCH.
        // See Microsoft's Explorer desktop automation pattern:
        // https://devblogs.microsoft.com/oldnewthing/20131118-00/?p=2643/
        var type=Type.GetTypeFromCLSID(new Guid("9BA05972-F6A8-11CF-A442-00A0C90A8F39"))!;
        object? windowsObject=null,desktopObject=null,viewObject=null,appObject=null;
        try
        {
            windowsObject=Activator.CreateInstance(type)??throw new InvalidOperationException("Windows Explorer is not available.");
            dynamic windows=windowsObject;
            object location=0,root=null!;
            int hwnd=0;
            desktopObject=windows.FindWindowSW(ref location,ref root,8,out hwnd,1);
            if(desktopObject==null||hwnd==0||GetWindowThreadProcessId(new IntPtr(hwnd),out var owner)==0||owner!=pid)
                throw new InvalidOperationException("Could not connect to the interactive Windows desktop.");
            dynamic desktop=desktopObject;
            viewObject=desktop.Document;
            dynamic view=viewObject!;
            appObject=view.Application;
            dynamic application=appObject!;
            // Recheck the shell hasn't been replaced since the desktop was found.
            if(ShellProcess()!=pid)throw new InvalidOperationException("The Windows desktop changed while setup was finishing.");
            RequireUnelevated(pid);
            // This call is made in response to the foreground installer Done click.
            // Give the trusted shell permission to activate the app it launches.
            if(GetForegroundWindow()==setupWindow)AllowSetForegroundWindow(pid);
            application.ShellExecute(exe,"",workingDirectory,"open",1);
        }
        finally
        {
            foreach(var obj in new[]{appObject,viewObject,desktopObject,windowsObject})
                if(obj!=null&&Marshal.IsComObject(obj))Marshal.ReleaseComObject(obj);
        }
        // Do not close the foreground setup window before Ash's main window
        // exists. The installer can transfer activation while it still owns
        // foreground; if the user switches to another app, leave focus alone.
        await ActivateWhenReady(exe,setupWindow);
    }
    static async Task ActivateWhenReady(string exe,IntPtr setupWindow)
    {
        using var current=Process.GetCurrentProcess();
        var elapsed=Stopwatch.StartNew();
        while(elapsed.Elapsed<TimeSpan.FromSeconds(12))
        {
            if(GetForegroundWindow()!=setupWindow)return;
            foreach(var process in Process.GetProcessesByName("Ash"))
            {
                using(process)
                {
                    try
                    {
                        if(process.SessionId!=current.SessionId||
                            !string.Equals(process.MainModule?.FileName,exe,StringComparison.OrdinalIgnoreCase))continue;
                        var window=process.MainWindowHandle;
                        if(window==IntPtr.Zero||!IsWindowVisible(window)||
                            GetWindowThreadProcessId(window,out uint owner)==0||owner!=(uint)process.Id)continue;
                        // Recheck immediately before activation; never use a
                        // permanent topmost flag or change a different app's focus.
                        if(GetForegroundWindow()!=setupWindow)return;
                        AllowSetForegroundWindow(owner);
                        if(IsIconic(window))ShowWindowAsync(window,9); // SW_RESTORE
                        if(SetForegroundWindow(window)||GetForegroundWindow()==window)return;
                    }
                    catch(Win32Exception){}catch(InvalidOperationException){}
                }
            }
            await Task.Delay(125);
        }
    }
}
