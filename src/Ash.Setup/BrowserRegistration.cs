using Microsoft.Win32;
using System.IO;
using System.Runtime.InteropServices;
using Ash;

namespace Ash.Setup;

internal static class BrowserRegistration
{
    const string RegisteredApps=@"SOFTWARE\RegisteredApplications";
    const string ProgPath=@"SOFTWARE\Classes\"+DefaultBrowserContract.ProgId;
    const string OwnerKey="AshRegistrationOwner";
    const string OwnerValue="Ash Browser URL registration v1";
    [DllImport("shell32.dll")] static extern void SHChangeNotify(uint eventId,uint flags,IntPtr item1,IntPtr item2);
    static bool Owned(string path)
    {
        using var key=Registry.LocalMachine.OpenSubKey(path);
        return key?.GetValue(OwnerKey) as string==OwnerValue;
    }
    public static bool IsOwned()=>Owned(ProgPath)||Owned(DefaultBrowserContract.ClientPath);
    static void Check(string path)
    {
        using var key=Registry.LocalMachine.OpenSubKey(path);
        if(key!=null&&key.GetValue(OwnerKey) as string!=OwnerValue)
            throw new IOException("An unrecognized Windows browser registration uses Ash's identifier.");
    }
    static void Put(string path,string name,string value)
    {
        using var key=Registry.LocalMachine.CreateSubKey(path,true);
        key.SetValue(name,value,RegistryValueKind.String);
    }
    public static void EnsureNoConflict()
    {
        Check(ProgPath);Check(DefaultBrowserContract.ClientPath);
        using(var apps=Registry.LocalMachine.OpenSubKey(RegisteredApps))
        {
            var existing=apps?.GetValue(DefaultBrowserContract.RegisteredName);
            if(existing!=null&&!string.Equals(existing as string,DefaultBrowserContract.CapabilityPath,StringComparison.OrdinalIgnoreCase))
                throw new IOException("An unrecognized registered application uses the name Ash Browser.");
        }
    }
    public static void Register(string executable)
    {
        EnsureNoConflict();
        string icon="\""+executable+"\",0";
        Put(ProgPath,OwnerKey,OwnerValue);
        Put(ProgPath,"","Ash web link");
        Put(ProgPath,"URL Protocol","");
        Put(ProgPath+@"\DefaultIcon","",icon);
        Put(ProgPath+@"\shell\open\command","",DefaultBrowserContract.Command(executable));
        string client=DefaultBrowserContract.ClientPath;
        Put(client,OwnerKey,OwnerValue);
        Put(client,"",DefaultBrowserContract.RegisteredName);
        Put(client+@"\DefaultIcon","",icon);
        Put(client+@"\shell\open\command","","\""+executable+"\"");
        string caps=DefaultBrowserContract.CapabilityPath;
        Put(caps,"ApplicationName",DefaultBrowserContract.RegisteredName);
        Put(caps,"ApplicationDescription","A thoughtfully designed browser for Windows.");
        Put(caps,"ApplicationIcon",icon);
        Put(caps+@"\URLAssociations","http",DefaultBrowserContract.ProgId);
        Put(caps+@"\URLAssociations","https",DefaultBrowserContract.ProgId);
        Put(RegisteredApps,DefaultBrowserContract.RegisteredName,caps);
        SHChangeNotify(0x08000000,0,IntPtr.Zero,IntPtr.Zero);
    }
    public static void Remove()
    {
        // Remove only entries installed by Ash, never Windows UserChoice,
        // protocol defaults or another browser's registration.
        bool owned=IsOwned();
        if(owned)
        {
            using var apps=Registry.LocalMachine.OpenSubKey(RegisteredApps,true);
            if(string.Equals(apps?.GetValue(DefaultBrowserContract.RegisteredName) as string,DefaultBrowserContract.CapabilityPath,StringComparison.OrdinalIgnoreCase))
                apps!.DeleteValue(DefaultBrowserContract.RegisteredName,false);
        }
        if(Owned(ProgPath))Registry.LocalMachine.DeleteSubKeyTree(ProgPath,false);
        if(Owned(DefaultBrowserContract.ClientPath))Registry.LocalMachine.DeleteSubKeyTree(DefaultBrowserContract.ClientPath,false);
        SHChangeNotify(0x08000000,0,IntPtr.Zero,IntPtr.Zero);
    }
}
