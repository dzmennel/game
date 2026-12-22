using System;

namespace Genesis
{
    [Serializable]
    public sealed class LineageEntry
    {
        public int generation, partner, variant;
        public Gene parent, mate, child;
        public int hiddenColor;
        public float time;
    }

    public partial class World
    {
        public int generation;
        public LineageEntry[] lineage = Array.Empty<LineageEntry>();
        const int HistoryLimit = 12;

        // Crosses use a dedicated stream so previewing a sibling never advances the world.
        struct Cross
        {
            uint bits;
            public Cross(int seed, int generation, int partner, int variant)
            {
                bits = unchecked((uint)seed ^ (uint)generation * 2654435761u ^
                                 (uint)(partner * 3 + variant) * 2246822519u);
                if (bits == 0) bits = 1;
                Draw();
            }
            public float Draw()
            {
                bits ^= bits << 13;
                bits ^= bits >> 17;
                bits ^= bits << 5;
                return (bits >> 8) * (1f / 16777216);
            }
            public float Blend(float player, float mate)
                => player + (mate - player) * (.2f + .6f * Draw());
        }

        static Gene CopyGene(Gene g) => new Gene
        {
            legs = g.legs, color = g.color, pattern = g.pattern, size = g.size,
            length = g.length, height = g.height, tail = g.tail
        };

        public Gene PreviewChild(int partner, int variant) => PreviewChild(partner, variant, out _);
        public Gene PreviewChild(int partner, int variant, out int hiddenColor)
        {
            if (partner < 1 || partner >= animals.Length)
                throw new ArgumentOutOfRangeException(nameof(partner));
            if (variant < 0 || variant > 2)
                throw new ArgumentOutOfRangeException(nameof(variant));
            Gene a = animals[0].gene, b = animals[partner].gene;
            var cross = new Cross(seed, generation, partner, variant);

            // Lower palette indices dominate. Direct edits override both alleles
            // while the new colour differs from the inherited colour.
            int transmitted = a.color;
            if (generation > 0 && cross.Draw() < .5f && a.color == lineage[0].child.color)
                transmitted = lineage[0].hiddenColor;
            hiddenColor = Math.Max(transmitted, b.color);
            var child = new Gene
            {
                color = Math.Min(transmitted, b.color),
                legs = cross.Draw() < .5f ? a.legs : b.legs,
                size = cross.Blend(a.size, b.size),
                height = cross.Blend(a.height, b.height),
                length = cross.Blend(a.length, b.length),
                tail = cross.Blend(a.tail, b.tail)
            };
            float shift = (.03f + .05f * cross.Draw()) * (cross.Draw() < .5f ? -1 : 1);
            switch ((int)(4 * cross.Draw()))
            {
                case 0: child.size = Vary(child.size, shift); break;
                case 1: child.height = Vary(child.height, shift); break;
                case 2: child.length = Vary(child.length, shift); break;
                default: child.tail = Vary(child.tail, shift); break;
            }
            // Draw after the other traits to preserve previews from older saves.
            child.pattern = cross.Draw() < .5f ? a.pattern : b.pattern;
            return child;
        }
        public void Succeed(int partner, int variant)
        {
            Gene child = PreviewChild(partner, variant, out int hidden);
            Animal player = animals[0];
            var entries = new LineageEntry[Math.Min(HistoryLimit, lineage.Length + 1)];
            Array.Copy(lineage, 0, entries, 1, entries.Length - 1);
            entries[0] = new LineageEntry
            {
                generation = checked(generation + 1), partner = partner, variant = variant,
                parent = CopyGene(player.gene), mate = CopyGene(animals[partner].gene),
                child = CopyGene(child), hiddenColor = hidden, time = time
            };
            lineage = entries;
            generation++;
            player.gene = child;
            player.speed = player.turn = player.phase = 0;
            player.eaten = 0;
            player.energy = 100;
            player.growth = 1;
            autoWalk = false;
        }
        public bool ValidLineage()
        {
            if (generation < 0 || generation == int.MaxValue ||
                lineage == null || lineage.Length != Math.Min(generation, HistoryLimit))
                return false;
            float latest = time;
            for (int i = 0; i < lineage.Length; i++)
            {
                var e = lineage[i];
                if (e == null || e.generation != generation - i ||
                    e.partner < 1 || e.partner >= animals.Length || e.variant < 0 || e.variant > 2 ||
                    !(e.time >= 0 && e.time <= latest) ||
                    e.parent?.Valid()!=true || e.mate?.Valid()!=true || e.child?.Valid()!=true ||
                    e.hiddenColor < e.child.color || e.hiddenColor >= 6 ||
                    (e.mate.color != e.child.color && e.mate.color != e.hiddenColor))
                    return false;
                latest = e.time;
            }
            return true;
        }
    }
}
