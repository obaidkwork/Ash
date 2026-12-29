using System.IO;

namespace Ash.Setup;

// Must run under the interactive user's unelevated identity. Only the fixed
// AshBrowser child of that user's Windows LocalAppData folder is eligible.
public static class LocalProfileCleanup
{
    const string ProfileName="AshBrowser";

    public static void Remove(string localAppData)
    {
        if(string.IsNullOrWhiteSpace(localAppData)||!Path.IsPathFullyQualified(localAppData))
            throw new IOException("The user's local application data folder is unavailable.");
        string local=Path.TrimEndingDirectorySeparator(Path.GetFullPath(localAppData));
        if(Path.GetPathRoot(local)==local||local.StartsWith(@"\\",StringComparison.Ordinal))
            throw new IOException("The user's local application data folder is not a supported local directory.");
        // Do not travel through junctions, symlinks or mounted paths, including
        // ancestors of the known folder. Reject instead of following them.
        for(DirectoryInfo? dir=new(local);dir!=null;dir=dir.Parent)
        {
            var attrs=File.GetAttributes(dir.FullName);
            if((attrs&FileAttributes.ReparsePoint)!=0||(attrs&FileAttributes.Directory)==0)
                throw new IOException("A redirected or linked directory was found. Ash did not follow it.");
        }
        string profile=Path.Combine(local,ProfileName);
        FileAttributes rootAttrs;
        try{rootAttrs=File.GetAttributes(profile);}
        catch(FileNotFoundException){return;}
        catch(DirectoryNotFoundException){return;}
        if((rootAttrs&FileAttributes.Directory)==0||(rootAttrs&FileAttributes.ReparsePoint)!=0)
            throw new IOException("Ash's local profile is not an ordinary directory. It was not followed.");
        // Preflight every child before removing any data. A user's data can
        // contain links; deliberately refuse these rather than deleting targets.
        try{InstallerFiles.RejectReparseTree(profile);}
        catch(IOException ex){throw new IOException("Ash found a linked or unavailable item in its local profile. It was not followed.",ex);}
        RemoveDirectory(profile);
    }

    static void RemoveDirectory(string directory)
    {
        // Recheck immediately before descent, in addition to preflight.
        var rootAttrs=File.GetAttributes(directory);
        if((rootAttrs&FileAttributes.ReparsePoint)!=0||(rootAttrs&FileAttributes.Directory)==0)
            throw new IOException("A linked item was found while removing the local profile. It was not followed.");
        foreach(var entry in Directory.GetFileSystemEntries(directory))
        {
            var attrs=File.GetAttributes(entry);
            if((attrs&FileAttributes.ReparsePoint)!=0)
                throw new IOException("A linked item was found while removing the local profile. It was not followed.");
            if((attrs&FileAttributes.Directory)!=0)RemoveDirectory(entry);
            else File.Delete(entry);
        }
        Directory.Delete(directory);
    }
}
