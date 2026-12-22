using System;
using System.IO;

namespace Genesis
{
    [Serializable] public sealed class Snapshot
    {
        public int version;
        public string name;
        public World world;
        public static Snapshot Capture(World w, string title) =>
            new Snapshot { version=2, name=title, world=w };

        public bool Valid()
        {
            if (string.IsNullOrWhiteSpace(name) || name.Length > 24 ||
                world == null || !world.Valid()) return false;
            if (version == 1)
            {
                if (world.generation != 0 || (world.lineage != null && world.lineage.Length != 0))
                    return false;
                world.lineage=Array.Empty<LineageEntry>();
                version=2;
            }
            return version==2 && world.ValidLineage();
        }
    }
    internal static class SaveSlot
    {
        public static Snapshot Read(string path, Func<string,Snapshot> parse)
        {
            if (!File.Exists(path)) return null;
            try
            {
                var data=parse(File.ReadAllText(path));
                return data!=null && data.Valid()? data:null;
            }
            catch(ArgumentException){return null;}
        }
        public static void Write(string path,string json,Func<string,Snapshot> parse)
        {
            string stage=path+".tmp";
            File.WriteAllText(stage,json);
            if(Read(stage,parse)==null) throw new InvalidDataException("Invalid snapshot");
            if(!File.Exists(path)) File.Move(stage,path);
            else File.Replace(stage,path,Read(path,parse)!=null?path+".bak":null);
        }
    }
}
