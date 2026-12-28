using System.IO;
using System.IO.Compression;

namespace Ash.Setup;

// This logic is also tested without Windows. Never allow a ZIP entry to leave its staging directory.
public static class InstallerFiles
{
    public const string Marker = ".ash-installation";
    public const string MarkerValue = "Ash Browser installation v1";
    public static bool OwnsDirectory(string dir) => Directory.Exists(dir)
        && (File.GetAttributes(dir) & FileAttributes.ReparsePoint) == 0
        && File.Exists(Path.Combine(dir, Marker))
        && (File.GetAttributes(Path.Combine(dir, Marker)) & FileAttributes.ReparsePoint) == 0
        && File.ReadAllText(Path.Combine(dir, Marker)) == MarkerValue;
    public static void RejectReparseTree(string dir)
    {
        if ((File.GetAttributes(dir) & FileAttributes.ReparsePoint) != 0) throw new IOException("A symbolic link or junction was found in the installation path.");
        foreach(var entry in Directory.EnumerateFileSystemEntries(dir))
        {
            var attrs=File.GetAttributes(entry);
            if((attrs&FileAttributes.ReparsePoint)!=0) throw new IOException("A symbolic link or junction was found in the installation folder.");
            if((attrs&FileAttributes.Directory)!=0) RejectReparseTree(entry);
        }
    }
    public static void Extract(Stream archive, string stage, Action<double>? progress=null)
    {
        using var zip=new ZipArchive(archive,ZipArchiveMode.Read);
        if(zip.Entries.Count==0||zip.Entries.Count>10000)throw new IOException("Invalid setup payload.");
        string root=Path.GetFullPath(stage)+Path.DirectorySeparatorChar;
        var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        long total=0; foreach(var e in zip.Entries) { total=checked(total+e.Length);if(total>2L*1024*1024*1024)throw new IOException("Setup payload is too large."); }
        long done=0;
        foreach(var e in zip.Entries)
        {
            var name=e.FullName.Replace('\\','/');
            if(name.EndsWith('/'))continue;
            var parts=name.Split('/');
            if(parts.Any(x=>string.IsNullOrWhiteSpace(x)||x=="."||x==".."||x.Contains(':')||x.EndsWith('.')||x.EndsWith(' ')||x.Any(char.IsControl)))
                throw new IOException("Unsafe installation payload path.");
            var target=Path.GetFullPath(Path.Combine(stage,Path.Combine(parts)));
            if(!target.StartsWith(root,StringComparison.OrdinalIgnoreCase)||!seen.Add(target)||name==Marker||(e.ExternalAttributes>>16&0xf000)==0xa000)
                throw new IOException("Unsafe or duplicate installation payload entry.");
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            using var input=e.Open();using var output=new FileStream(target,FileMode.CreateNew,FileAccess.Write,FileShare.None);
            input.CopyTo(output);done+=e.Length;progress?.Invoke(total==0?0:(double)done/total);
        }
        if(!File.Exists(Path.Combine(stage,"Ash.exe"))||!File.Exists(Path.Combine(stage,"Ash-Uninstall.exe"))||!File.Exists(Path.Combine(stage,"Ash.dll"))||!File.Exists(Path.Combine(stage,"WebView2Loader.dll")))
            throw new IOException("The setup payload is incomplete.");
        File.WriteAllText(Path.Combine(stage,Marker),MarkerValue);
    }
}
