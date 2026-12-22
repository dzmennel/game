"""Tileable packed terrain detail. Run with blender -b -P Art/ground.py."""
from pathlib import Path
import bpy
import numpy as np
rng=np.random.default_rng(7319)
size=512
def octave(n):
    v=np.arange(size)*n/size
    k=v.astype(int)
    a=v-k
    a*=a*(3-2*a)
    base=rng.random((n,n))
    line=base[:,k]*(1-a)+base[:,(k+1)%n]*a
    return line[k]*(1-a[:,None])+line[(k+1)%n]*a[:,None]
def noise(start):
    return sum(octave(start*2**i)*.61**i for i in range(6))*.41
rgba=np.ones((size,size,4),dtype='f')
rgba[:,:,0]=np.clip(.5+(noise(5)-.5)*1.95,0,1)
rgba[:,:,1]=np.clip(.13+abs(noise(13)-.5)*3+noise(24)*.27,0,1)
rgba[:,:,2]=np.clip((noise(32)+rng.random((size,size))*.52-.4)*1.32,0,1)
stone=bpy.data.images.new('Granite and loam',width=size,height=size,alpha=False)
stone.colorspace_settings.name='Non-Color'
stone.pixels.foreach_set(rgba.ravel())
stone.filepath_raw=str(Path(__file__).resolve().parents[1]/'Web'/'ground.png')
stone.file_format='PNG'
stone.save()
