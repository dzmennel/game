using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Genesis
{
    static class Program
    {
        static void Main()
        {
            foreach (Action suite in new Action[] { SimulationTests.Run, GeneticsTests.Run,
                     MotionTests.Run, MeshTests.Run, HabitatTests.Run, SurvivalTests.Run, HuntTests.Run, BaseTests.Run, ProvisionTests.Run, OceanTests.Run, CellMeshTests.Run, SaveTests })
            {
                suite();
                Console.WriteLine("PASS " + suite.Method.DeclaringType.Name + "." + suite.Method.Name);
            }
        }

        static void SaveTests()
        {
            var options = new JsonSerializerOptions { IncludeFields = true };
            Snapshot Parse(string data)
            {
                try { return JsonSerializer.Deserialize<Snapshot>(data, options); }
                catch (JsonException) { return null; }
            }

            var w = World.Create(-387);
            for (int i = 0; i < 600; i++) w.Step(1f/60, .6f, .8f, true);
            w.Mutate();
            var source = Snapshot.Capture(w, "Lumira");
            var legacy = JsonNode.Parse(JsonSerializer.Serialize(source, options));
            legacy["version"] = 1;
            legacy["world"].AsObject().Remove("lineage");
            legacy["world"].AsObject().Remove("generation");
            var upgraded = Parse(legacy.ToJsonString());
            if (!upgraded.Valid() || upgraded.version != 2 || upgraded.world.generation != 0 ||
                upgraded.world.lineage.Length != 0 || upgraded.world.rng != w.rng)
                throw new Exception("Legacy migration");
            upgraded.world.Succeed(2, 0);
            if (!upgraded.Valid()) throw new Exception("Migration broke succession");

            w.Succeed(1, 2);
            var json = JsonSerializer.Serialize(source, options);
            var copy = Parse(json);
            if (!copy.Valid() || copy.name != "Lumira" || copy.world.generation != 1)
                throw new Exception("Save round trip");
            foreach (var world in new[] { w, copy.world })
            {
                world.Mutate();
                world.Succeed(3, 0);
                world.Step(.1f, 0, 1, false);
            }
            if (JsonSerializer.Serialize(source, options) != JsonSerializer.Serialize(copy, options))
                throw new Exception("Restoring changed future simulation");

            string folder = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
            Directory.CreateDirectory(folder);
            try
            {
                string path = Path.Combine(folder, "player.json");
                string second = Path.Combine(folder, "slot2.json");
                SaveSlot.Write(path, json, Parse);
                SaveSlot.Write(second, json, Parse);
                SaveSlot.Write(path, JsonSerializer.Serialize(copy, options), Parse);
                try
                {
                    SaveSlot.Write(path, "{}", Parse);
                    throw new Exception("Invalid write accepted");
                }
                catch (InvalidDataException) {}
                if (SaveSlot.Read(path, Parse)?.world.rng != copy.world.rng ||
                    SaveSlot.Read(second, Parse)?.world.generation != 1)
                    throw new Exception("Staging damaged live save");
                File.WriteAllText(path, "{");
                if (SaveSlot.Read(path, Parse) != null || SaveSlot.Read(path + ".bak", Parse)?.world.generation != 1)
                    throw new Exception("Damaged save recovery failed");
            }
            finally { Directory.Delete(folder, true); }
            copy.version = 1;
            if (copy.Valid()) throw new Exception("Legacy save accepted lineage");
            copy.version = 3;
            if (copy.Valid()) throw new Exception("Unrecognized version accepted");
            copy.version = 2;
            copy.world.animals[0].gene.legs = 100;
            if (copy.Valid()) throw new Exception("Invalid skeleton accepted");
        }
    }
}
