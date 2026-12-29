using System.IO;
using System.Text.Json;

namespace Ash;

// Review this local package before granting its code access to the normal profile.
// WebView2 requires the unpacked folder to remain available at its original path.
internal sealed record ExtensionManifest(string Directory,string Name,string Version,int ManifestVersion,string[] Permissions,string[] OptionalPermissions,string[] SiteMatches,string Json)
{
    public static ExtensionManifest Read(string directory)
    {
        directory=Path.GetFullPath(directory);
        if(!System.IO.Directory.Exists(directory))throw new IOException("Choose an unpacked extension folder.");
        var path=Path.Combine(directory,"manifest.json");
        var file=new FileInfo(path);
        if(!file.Exists||file.Length>1024*1024||file.Length<2)throw new IOException("Choose the folder containing a valid manifest.json (up to 1 MB).");
        if((File.GetAttributes(directory)&FileAttributes.ReparsePoint)!=0||(file.Attributes&FileAttributes.ReparsePoint)!=0)
            throw new IOException("Choose a normal local extension folder, not a linked folder or manifest.");
        using var stream=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read);
        using var reader=new StreamReader(stream,System.Text.Encoding.UTF8,detectEncodingFromByteOrderMarks:true);
        using var doc=JsonDocument.Parse(reader.ReadToEnd(),new(){MaxDepth=32});
        var root=doc.RootElement;
        if(root.ValueKind!=JsonValueKind.Object)throw new IOException("The extension manifest must be a JSON object.");
        if(root.EnumerateObject().GroupBy(x=>x.Name,StringComparer.Ordinal).Any(x=>x.Count()>1))
            throw new IOException("The manifest contains duplicate fields.");
        string Field(string key,int maximum)
        {
            if(!root.TryGetProperty(key,out var value)||value.ValueKind!=JsonValueKind.String||value.GetString() is not string s||s.Length==0||s.Length>maximum||string.IsNullOrWhiteSpace(s)||s.Any(char.IsControl))
                throw new IOException("The extension manifest is missing a valid "+key+".");
            return s;
        }
        var name=LocalizedName(directory,root,Field("name",256));var version=Field("version",32);
        if(!root.TryGetProperty("manifest_version",out var manifest)||!manifest.TryGetInt32(out int mv)||mv is not (2 or 3))
            throw new IOException("Only standard Chromium Manifest V2 or V3 extension folders can be reviewed. Runtime support varies.");
        static string[] Strings(JsonElement value)
        {
            if(value.ValueKind!=JsonValueKind.Array)throw new IOException("Invalid permissions or site matches in manifest.");
            var result=new List<string>();
            foreach(var entry in value.EnumerateArray())
            {
                if(entry.ValueKind!=JsonValueKind.String||entry.GetString() is not string s||s.Length==0||s.Length>4096||s.Any(char.IsControl))
                    throw new IOException("Invalid permissions or site matches in manifest.");
                result.Add(s);
                if(result.Count>512)throw new IOException("Too many permissions or site matches to review.");
            }
            return result.ToArray();
        }
        string[] ReadList(string key)=>root.TryGetProperty(key,out var value)?Strings(value):[];
        var permissions=ReadList("permissions").Concat(ReadList("host_permissions")).Distinct(StringComparer.Ordinal).ToArray();
        var optional=ReadList("optional_permissions").Concat(ReadList("optional_host_permissions")).Distinct(StringComparer.Ordinal).ToArray();
        if(permissions.Concat(optional).Contains("nativeMessaging",StringComparer.OrdinalIgnoreCase))
            throw new IOException("Ash does not install extensions requesting native messaging (communication with programs on this PC).");
        var sites=new List<string>();
        if(root.TryGetProperty("content_scripts",out var scripts))
        {
            if(scripts.ValueKind!=JsonValueKind.Array)throw new IOException("Invalid content scripts in manifest.");
            foreach(var script in scripts.EnumerateArray())
            {
                if(script.ValueKind!=JsonValueKind.Object||!script.TryGetProperty("matches",out var matches))throw new IOException("Content scripts must specify website matches.");
                sites.AddRange(Strings(matches));
                if(sites.Count>512)throw new IOException("Too many content script sites to review.");
            }
        }
        // Full manifest available for review without executing extension code.
        var formatted=JsonSerializer.Serialize(root,new JsonSerializerOptions{WriteIndented=true});
        return new(directory,name,version,mv,permissions,optional,sites.Distinct(StringComparer.Ordinal).ToArray(),formatted);
    }
    // Chromium packages commonly localize their name with __MSG_key__.
    // Resolve only the declared locale's bounded local messages file; do not
    // execute scripts or follow linked directories/files.
    static string LocalizedName(string directory,JsonElement root,string name)
    {
        if(!name.StartsWith("__MSG_",StringComparison.OrdinalIgnoreCase)||!name.EndsWith("__",StringComparison.Ordinal)||name.Length<=8)return name;
        if(!root.TryGetProperty("default_locale",out var declared)||declared.ValueKind!=JsonValueKind.String||
            declared.GetString() is not string locale||locale.Length is <2 or >32||
            !locale.All(c=>char.IsAsciiLetterOrDigit(c)||c is '_' or '-'))return name;
        try
        {
            var locales=Path.Combine(directory,"_locales");
            var folder=Path.Combine(locales,locale);
            var file=new FileInfo(Path.Combine(folder,"messages.json"));
            if(!System.IO.Directory.Exists(locales)||!System.IO.Directory.Exists(folder)||!file.Exists||file.Length>1024*1024||
               File.GetAttributes(locales).HasFlag(FileAttributes.ReparsePoint)||File.GetAttributes(folder).HasFlag(FileAttributes.ReparsePoint)||file.Attributes.HasFlag(FileAttributes.ReparsePoint))return name;
            using var doc=JsonDocument.Parse(File.ReadAllText(file.FullName),new(){MaxDepth=16});
            if(doc.RootElement.ValueKind!=JsonValueKind.Object)return name;
            var key=name[6..^2];
            foreach(var entry in doc.RootElement.EnumerateObject())
                if(entry.Name.Equals(key,StringComparison.OrdinalIgnoreCase)&&entry.Value.ValueKind==JsonValueKind.Object&&
                   entry.Value.TryGetProperty("message",out var message)&&message.ValueKind==JsonValueKind.String&&
                   message.GetString() is string localized&&localized.Length is >0 and <=256&&!string.IsNullOrWhiteSpace(localized)&&!localized.Any(char.IsControl))
                    return localized;
        }
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or JsonException){ }
        return name;
    }
    public string PermissionSummary()
    {
        static string Join(string[] values)=>values.Length==0?"None declared":string.Join("\n",values);
        return $"Required permissions and requested hosts\n{Join(Permissions)}\n\nOptional permissions and requested hosts\n{Join(OptionalPermissions)}\n\nContent script sites\n{Join(SiteMatches)}";
    }
}
