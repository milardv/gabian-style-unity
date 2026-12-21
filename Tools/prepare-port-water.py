"""Original seamless water normal/height texture; no third-party imagery."""
import pathlib,numpy as np
from PIL import Image
root=pathlib.Path(__file__).resolve().parents[1];n=512
x,y=np.meshgrid(np.arange(n)*2*np.pi/n,np.arange(n)*2*np.pi/n)
height=np.zeros((n,n));rng=np.random.default_rng(13013)
# A directional spectrum with many phases avoids a visible repeating sine grid.
for _ in range(96):
 a=int(rng.integers(2,48));b=int(rng.integers(-22,23));height+=np.sin(a*x+b*y+rng.uniform(0,2*np.pi))/(a*a+b*b)**.75
h=(height-height.min())/(height.max()-height.min())
dx=(np.roll(height,-1,1)-np.roll(height,1,1))*.5;dy=(np.roll(height,-1,0)-np.roll(height,1,0))*.5
scale=.16/max(np.std(dx),np.std(dy));nx=-dx*scale;ny=-dy*scale;length=np.sqrt(1+nx*nx+ny*ny)
pixels=np.stack((nx/length*.5+.5,ny/length*.5+.5,h),axis=-1)
path=root/'Assets/Gabian/Textures/PortRipples.png';path.parent.mkdir(parents=True,exist_ok=True);Image.fromarray((np.clip(pixels,0,1)*255).astype('uint8')).save(path);print(path)
