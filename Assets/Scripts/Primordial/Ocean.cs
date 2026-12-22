using System;

namespace Genesis
{
    // XY play plane, Z towards camera. Angles measured CCW from +X.
    [Serializable] public sealed class Cell
    {
        public float x,y,vx,vy,angle,phase,radius=1,cooldown;
        // 0 controlled cell, 1 grazer, 2 hunter, 3 friendly offspring
        public int kind;
    }

    [Serializable] public sealed class SporeFood
    {
        public float x,y,cooldown;
    }

    [Serializable] public sealed partial class Ocean
    {
        public int version=1,seed,difficulty,rng;
        public float time,health=100,energy=100,hurt;
        public Cell[] cells;
        public SporeFood[] food;
        public int biomass,level,offspring;
        // Trait indices: flagella (speed), armor, filter (pickup radius), photosynthesis.
        public int[] traits=new int[4];
        public bool dead,choice,complete;
        public const float Radius=45;
    }
}
