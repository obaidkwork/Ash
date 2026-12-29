using System.IO;
using Ash;

internal static class ExtensionManifestChecks
{
    public static void Run(Action<bool,string> check)
    {
        var folder=Path.Combine(Path.GetTempPath(),"ash-extension-test-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        string path=Path.Combine(folder,"manifest.json");
        try
        {
            void Put(string json)=>File.WriteAllText(path,json);
            bool Rejected()
            {
                try{ExtensionManifest.Read(folder);return false;}
                catch(Exception ex) when(ex is IOException or System.Text.Json.JsonException or InvalidOperationException){return true;}
            }
            Put("""{"name":"Example","version":"1.0","manifest_version":3,"permissions":["storage"],"host_permissions":["https://example.org/*"],"optional_permissions":["tabs"],"optional_host_permissions":["https://optional.example/*"],"content_scripts":[{"matches":["https://content.example/*"],"js":["test.js"]}]}""");
            var manifest=ExtensionManifest.Read(folder);
            check(manifest.Name=="Example"&&manifest.Version=="1.0"&&manifest.ManifestVersion==3&&manifest.Directory==folder,"read selected local extension manifest");
            check(manifest.Permissions.SequenceEqual(new[]{"storage","https://example.org/*"})&&manifest.OptionalPermissions.SequenceEqual(new[]{"tabs","https://optional.example/*"}),"extension review includes required and optional permissions and hosts");
            check(manifest.SiteMatches.SequenceEqual(new[]{"https://content.example/*"})&&manifest.Json.Contains("test.js"),"extension review includes content script match sites and full manifest");
            Put("""{"name":"Native","version":"1","manifest_version":3,"optional_permissions":["nativeMessaging"]}""");
            check(Rejected(),"reject extensions requesting native messaging");
            Put("""{"name":"Invalid","version":"1","manifest_version":3,"permissions":"<all_urls>"}""");
            check(Rejected(),"reject malformed extension permissions");
            Put("""{"name":"First","name":"Second","version":"1","manifest_version":3}""");
            check(Rejected(),"reject duplicate manifest root fields");
            Put("""{"name":"Invalid","version":"1","manifest_version":4}""");
            check(Rejected(),"reject unsupported manifest versions");
            Put("""{"name":"Valid V2","version":"1","manifest_version":2,"permissions":["<all_urls>"]}""");
            check(ExtensionManifest.Read(folder).PermissionSummary().Contains("<all_urls>"),"review broad legacy extension host access");
            var localizedDirectory=Path.Combine(folder,"_locales","en_US");
            Directory.CreateDirectory(localizedDirectory);
            File.WriteAllText(Path.Combine(localizedDirectory,"messages.json"),"""{"extensionName":{"message":"Localized Example"}}""");
            Put("""{"name":"__MSG_extensionName__","version":"1","manifest_version":3,"default_locale":"en_US"}""");
            check(ExtensionManifest.Read(folder).Name=="Localized Example","review resolves Chromium localized extension name");
            File.WriteAllText(Path.Combine(localizedDirectory,"messages.json"),"""{"EXTENSIONNAME":{"message":"Updated Name"}}""");
            check(ExtensionManifest.Read(folder).Name=="Updated Name","localized review detects modified name");
            Put("""{"name":"__MSG_extensionName__","version":"1","manifest_version":3,"default_locale":"../en_US"}""");
            check(ExtensionManifest.Read(folder).Name=="__MSG_extensionName__","localized manifest never follows locale path traversal");
            File.WriteAllText(path,"""{"name":"BOM Example","version":"1","manifest_version":3}""",new System.Text.UTF8Encoding(true));
            check(ExtensionManifest.Read(folder).Name=="BOM Example","UTF8 BOM manifest reviewed");
            File.Delete(path);
            check(Rejected(),"reject missing extension manifest");
            File.WriteAllBytes(path,new byte[1024*1024+1]);
            check(Rejected(),"reject oversized extension manifest");
        }
        finally{Directory.Delete(folder,true);}
    }
}
