from PIL import Image,ImageOps
import pathlib
root=pathlib.Path(__file__).resolve().parents[1];out=root/"Assets/Gabian/Models/Mustang";out.mkdir(parents=True,exist_ok=True)
tex=root/'ExternalModels/Mustang/textures'
for name in ['Mustang_BaseColor','2_BaseColor']:
 im=Image.open(tex/(name+'.jpeg')).convert('RGB');im.thumbnail((2048,2048));im.save(out/(name+'.jpg'),quality=90)
im=Image.open(tex/'Mustang_Normal.jpeg').convert('RGB');im.thumbnail((1024,1024));im.save(out/'Mustang_Normal.png')
m=Image.open(tex/'Mustang_Metal.jpeg').convert('L').resize((1024,1024));r=ImageOps.invert(Image.open(tex/'Mustang_Roughness.jpeg').convert('L').resize((1024,1024)));Image.merge('RGBA',(m,m,m,r)).save(out/'Mustang_MetalSmooth.png')
