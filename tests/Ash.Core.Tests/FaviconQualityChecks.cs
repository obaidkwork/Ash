using Ash;

internal static class FaviconQualityChecks
{
    public static void Run(Action<bool,string> Check)
    {
        byte[] Artwork(int size,bool alternate=false,bool invisibleRgb=false)
        {
            var image=new byte[size*size*4];
            for(int y=0;y<size;y++)for(int x=0;x<size;x++)
            {
                int index=(y*size+x)*4;
                // The same logo rendered at multiple intrinsic resolutions.
                bool mark=x>=size/4&&x<3*size/4&&y>=size/8&&y<7*size/8;
                image[index]=mark?(byte)(alternate?220:30):(byte)(invisibleRgb?200:0);
                image[index+1]=mark?(byte)(alternate?40:160):(byte)0;
                image[index+2]=mark?(byte)(alternate?25:240):(byte)0;
                image[index+3]=mark?(byte)255:(byte)0;
            }
            return image;
        }
        var small=Artwork(16);var large=Artwork(64);
        Check(SiteIconDiscovery.NeedsSharper(16,16)&&SiteIconDiscovery.NeedsSharper(32,32)&&!SiteIconDiscovery.NeedsSharper(64,64),"low resolution runtime icon requests bounded discovery");
        Check(SiteIconDiscovery.IsSharper(64,64,16,16)&&!SiteIconDiscovery.IsSharper(16,16,64,64)&&!SiteIconDiscovery.IsSharper(64,64,64,64),"never treat smaller or equal bitmap as sharper");
        Check(SiteIconDiscovery.SameArtwork(small,16,16,large,64,64),"high resolution version matches actual runtime artwork");
        Check(SiteIconDiscovery.SameArtwork(small,16,16,Artwork(64,invisibleRgb:true),64,64),"fully transparent RGB does not distort similarity");
        Check(!SiteIconDiscovery.SameArtwork(small,16,16,Artwork(64,alternate:true),64,64),"different website artwork cannot substitute for runtime favicon");
        Check(!SiteIconDiscovery.SameArtwork(new byte[16*16*4],16,16,new byte[64*64*4],64,64),"empty transparent icons are not visual matches");
        Check(!SiteIconDiscovery.SameArtwork(small,16,16,new byte[64*96*4],64,96),"incompatible aspect ratio cannot substitute for runtime favicon");
        var candidates=SiteIconDiscovery.Candidates("<link rel=icon sizes=16x16 href=/small.png><link rel=icon sizes=64x64 href=/large.png>",new Uri("https://example.test/"),false);
        Check(candidates.First().AbsolutePath=="/large.png","larger declared raster ranked before 16px icon");
        var themes=SiteIconDiscovery.Candidates("<link rel=icon sizes=64x64 href=/generic.png><link rel=icon sizes=16x16 media='(prefers-color-scheme: dark)' href=/dark.png>",new Uri("https://example.test/"),true);
        Check(themes.First().AbsolutePath=="/dark.png","theme-specific artwork outranks generic higher resolution");
    }
}
