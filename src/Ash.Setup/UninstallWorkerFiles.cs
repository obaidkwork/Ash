using System.IO;
using System.Security.Cryptography;

namespace Ash.Setup;

/// <summary>Copies the trusted, self-contained uninstall app out of the installation
/// directory before running it. One runtime in the installed package is sufficient.</summary>
public static class UninstallWorkerFiles
{
    public const string ManifestName="Ash-Uninstall.files";
    public const string Prefix="Ash.Uninstall-";
    public const string Marker=".ash-uninstall-worker";
    const string MarkerValue="Ash Browser uninstallation worker v1";
    static readonly string[] Required=
    [
        "Ash-Uninstall.exe","Ash-Uninstall.dll","Ash-Uninstall.deps.json","Ash-Uninstall.runtimeconfig.json",
        "hostfxr.dll","hostpolicy.dll","coreclr.dll","PresentationFramework.dll"
    ];
    static readonly StringComparer Paths=StringComparer.OrdinalIgnoreCase;

    public static bool IsWorkerPath(string directory,string programFiles)
    {
        string full=Path.GetFullPath(directory);
        string name=Path.GetFileName(full);
        return Paths.Equals(Path.GetDirectoryName(full),Path.GetFullPath(programFiles).TrimEnd(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar))
            && name.StartsWith(Prefix,StringComparison.Ordinal) && Guid.TryParseExact(name[Prefix.Length..],"N",out _);
    }

    public static bool OwnsWorker(string directory,string programFiles)
    {
        if(!IsWorkerPath(directory,programFiles)||!Directory.Exists(directory)
            || (File.GetAttributes(programFiles)&FileAttributes.ReparsePoint)!=0
            || (File.GetAttributes(directory)&FileAttributes.ReparsePoint)!=0)return false;
        var marker=Path.Combine(directory,Marker);
        return File.Exists(marker)&&(File.GetAttributes(marker)&FileAttributes.ReparsePoint)==0
            && new FileInfo(marker).Length<=128 && File.ReadAllText(marker)==MarkerValue;
    }

    static string SafePath(string root,string relative)
    {
        var parts=relative.Split('/');
        if(parts.Length==0||parts.Any(x=>string.IsNullOrWhiteSpace(x)||x=="."||x==".."
            ||x.IndexOfAny(['\\',':','<','>','"','|','?','*'])>=0||x.EndsWith('.')||x.EndsWith(' ')||x.Any(char.IsControl))
            ||Paths.Equals(relative,Marker)||Paths.Equals(relative,InstallerFiles.Marker)||Paths.Equals(relative,ManifestName))
            throw new IOException("Unsafe uninstall worker path.");
        // Reject device names even with filename suffixes, on every host.
        foreach(var part in parts)
        {
            string stem=part.Split('.')[0].TrimEnd(' ').ToUpperInvariant();
            if(stem is "CON" or "PRN" or "AUX" or "NUL"||stem.Length==4&&(stem.StartsWith("COM",StringComparison.Ordinal)||stem.StartsWith("LPT",StringComparison.Ordinal))&&"0123456789¹²³".Contains(stem[3]))
                throw new IOException("Unsafe uninstall worker device path.");
        }
        string full=Path.GetFullPath(Path.Combine(root,Path.Combine(parts)));
        if(!full.StartsWith(Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
            throw new IOException("Unsafe uninstall worker path.");
        return full;
    }

    static List<(string Relative,string Sha)> ReadManifest(string installed)
    {
        string file=Path.Combine(installed,ManifestName);
        if(!File.Exists(file)||new FileInfo(file).Length>2*1024*1024||(File.GetAttributes(file)&FileAttributes.ReparsePoint)!=0)
            throw new IOException("The uninstall worker manifest is missing or invalid. Repair Ash by running its setup again.");
        var result=new List<(string Relative,string Sha)>();
        var names=new HashSet<string>(Paths);
        foreach(var line in File.ReadLines(file))
        {
            if(result.Count>=10000||line.Length<67||line[64]!=' '||line[65]!=' '||!line[..64].All(Uri.IsHexDigit))
                throw new IOException("Invalid uninstall worker manifest.");
            string relative=line[66..];
            _=SafePath(installed,relative);
            if(!names.Add(relative))throw new IOException("Duplicate uninstall worker path.");
            result.Add((relative,line[..64]));
        }
        if(!Required.All(names.Contains))throw new IOException("Incomplete uninstall worker manifest.");
        return result;
    }

    public static void ValidateInstall(string staged)
    {
        if(!InstallerFiles.OwnsDirectory(staged))throw new IOException("Invalid staged Ash installation.");
        InstallerFiles.RejectReparseTree(staged);
        foreach(var (relative,expected) in ReadManifest(staged))
        {
            var source=SafePath(staged,relative);
            if(!File.Exists(source))throw new IOException("The staged uninstall component is missing.");
            using var input=new FileStream(source,FileMode.Open,FileAccess.Read,FileShare.Read);
            if(!Convert.ToHexString(SHA256.HashData(input)).Equals(expected,StringComparison.OrdinalIgnoreCase))
                throw new IOException("The staged uninstall component is damaged.");
        }
    }

    public static void Stage(string installed,string worker,string programFiles)
    {
        if(!Paths.Equals(Path.GetFullPath(installed),Path.Combine(Path.GetFullPath(programFiles),"Ash"))
            ||!InstallerFiles.OwnsDirectory(installed)||!IsWorkerPath(worker,programFiles)
            ||(File.GetAttributes(programFiles)&FileAttributes.ReparsePoint)!=0
            ||Directory.Exists(worker)||File.Exists(worker))
            throw new IOException("Unrecognized Ash uninstall staging path.");
        // Program Files is administrator-owned, and the original install tree
        // is recognized and has no junctions/symlinks. Never copy DLLs from AppData,
        // a user temp folder, or arbitrary browser data/asset paths.
        InstallerFiles.RejectReparseTree(installed);
        var entries=ReadManifest(installed);
        Directory.CreateDirectory(worker);
        try
        {
            long total=0;
            foreach(var (relative,expected) in entries)
            {
                string source=SafePath(installed,relative);
                string destination=SafePath(worker,relative);
                if(!File.Exists(source)||(File.GetAttributes(source)&FileAttributes.ReparsePoint)!=0)
                    throw new IOException("An uninstall component is missing. Repair Ash by running its setup again.");
                using var input=new FileStream(source,FileMode.Open,FileAccess.Read,FileShare.Read);
                total=checked(total+input.Length);
                if(total>512L*1024*1024)throw new IOException("Uninstall worker exceeds the expected size.");
                // Compare the bytes held by the read-only file handle to the
                // manifest, then copy from that same handle (no path reopen).
                if(!Convert.ToHexString(SHA256.HashData(input)).Equals(expected,StringComparison.OrdinalIgnoreCase))
                    throw new IOException("An uninstall component is damaged. Repair Ash by running its setup again.");
                input.Position=0;
                Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
                using var output=new FileStream(destination,FileMode.CreateNew,FileAccess.Write,FileShare.None);
                input.CopyTo(output);
            }
            File.WriteAllText(Path.Combine(worker,Marker),MarkerValue);
        }
        catch
        {
            // Nothing ever runs from a partially staged directory.
            try{Directory.Delete(worker,true);}catch(IOException){}catch(UnauthorizedAccessException){}
            throw;
        }
    }

    // A shared routine also enables testing exact file-before-directory ordering
    // when Windows refuses immediate deletion of mapped runtime files.
    // Delayed operations must be issued in this order to allow boot cleanup.
    public static bool Cleanup(string worker,string programFiles,Func<string,bool> delay,Action<string,bool>? remove=null)
    {
        if(!OwnsWorker(worker,programFiles))return false;
        InstallerFiles.RejectReparseTree(worker);
        var marker=Path.Combine(worker,Marker);
        remove??=(path,directory)=>{if(directory)Directory.Delete(path);else File.Delete(path);};
        bool delayed=false,ok=true;
        void Schedule(string path){delayed=true;if(!delay(path))ok=false;}
        void TryRemove(string path,bool directory)
        {
            try{remove(path,directory);}
            catch(IOException){Schedule(path);}
            catch(UnauthorizedAccessException){Schedule(path);}
        }
        void Clean(string directory)
        {
            foreach(var file in Directory.GetFiles(directory))
                if(!Paths.Equals(file,marker))TryRemove(file,false);
            foreach(var child in Directory.GetDirectories(directory)){Clean(child);TryRemove(child,true);}
        }
        Clean(worker);
        if(!ok)return false; // retain marker for a subsequent safe retry
        if(delayed)
        {
            // Preserve marker until the pending file removals complete at reboot.
            Schedule(marker);
            if(ok)Schedule(worker);
        }
        else
        {
            TryRemove(marker,false);
            TryRemove(worker,true);
        }
        return ok;
    }
}
