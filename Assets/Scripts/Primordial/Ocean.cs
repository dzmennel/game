using System;

namespace Genesis
{
    // XY play plane, Z towards camera. Angles measured CCW from +X.
    [Serializable] public sealed class Cell
    {
        public float x,y,vx,vy,angle,phase,radius=1,cooldown;
        // Turn lag, jaw impulse, and an independent gill rhythm. Old saves start at rest.
        public float bank, bite, respiration, flinch;
        // 0 controlled cell, 1 grazer, 2 hunter, 3 friendly offspring
        public int kind;

        public void DisplayPose(float t)
        {
            respiration=t*2.35f;
            angle=2.91f+.058f*(float)Math.Sin(t*.85f);
            phase=2.7f*t+.36f*(float)Math.Sin(t*1.7f);
            y=.1f*(float)Math.Cos(t*1.35f);
            bank=.15f*(float)Math.Sin(.85f*t);
            bite=(float)Math.Pow(Math.Max(0,Math.Cos(.97*t+2)),26);
        }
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
        public float woundX,woundY;
        public int biomass,level,offspring;
        // Trait indices: flagella (speed), armor, filter (pickup radius), photosynthesis.
        public int[] traits=new int[4];
        public bool dead,choice,complete;
        public const float Radius=45;

        // A hit leaves a plume at the contact point. Reconstruct it from existing
        // timers so a loaded checkpoint and a paused frame show the same burst.
        public const int BurstCapacity=16;
        public int Bursts(float[] data,int offset)
        {
            int n=offset;
            if(hurt>0)
            {
                data[n++]=woundX;
                data[n++]=woundY;
                data[n++]=1-hurt/Invulnerable;
            }
            for(int i=1;i<FirstHunter;i++)
            {
                Cell prey=cells[i];
                if(prey.cooldown<=6) continue;
                data[n++]=prey.x;
                data[n++]=prey.y;
                data[n++]=(8-prey.cooldown)*.5f;
            }
            return (n-offset)/3;
        }
    }
}
