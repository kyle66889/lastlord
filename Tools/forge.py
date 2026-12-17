# Run inside a fresh Blender scene. Output directory supplied by the build driver.
import bpy, json, math, os
from math import sin,cos,pi
OUT=globals().get('OUT',os.path.dirname(os.path.dirname(os.path.abspath(__file__))) if '__file__' in globals() else os.getcwd())
bpy.ops.object.select_all(action='SELECT')
bpy.ops.object.delete()
models=[]
gold='FFC042'; dark='293249'; blue='2561CB'; steel='B6D6E3'; wood='934720'; red='CF3529'; skin='FFAE70'
def part(c,x,y,z,w,d,h,top=1,n=8,tilt=0):
    if n==4:
        bpy.ops.mesh.primitive_cube_add(size=2)
        if top!=1:
            for v in bpy.context.object.data.vertices:
                if v.co.z>0: v.co.x*=top; v.co.y*=top
    else: bpy.ops.mesh.primitive_cone_add(vertices=n,radius1=1,radius2=top,depth=2)
    o=bpy.context.object
    o.location=(x,y,z);o.scale=(w,d,h);o.rotation_euler.x=tilt
    o.name=c
    if not bpy.data.materials.get(c):
        mat=bpy.data.materials.new(c)
        mat.diffuse_color=(*[(int(c[j:j+2],16)/255)**2.2 for j in (0,2,4)],1)
    o.data.materials.append(bpy.data.materials[c])
    return o
def save(name):
    bpy.context.view_layer.update()
    pos=[]; colors=[]
    group=bpy.data.collections.new(name)
    bpy.context.scene.collection.children.link(group)
    for o in list(bpy.context.scene.objects):
        if o.get('exported'): continue
        o['exported']=True
        o.data.calc_loop_triangles()
        for f in o.data.loop_triangles:
            colors.append(int(o.name[:6],16))
            for i in reversed(f.vertices):
                x,y,z=o.matrix_world@o.data.vertices[i].co
                pos.extend(round(a,4) for a in (x,z,y))
        old=list(o.users_collection);group.objects.link(o)
        for link in old:link.objects.unlink(o)
        o.location.x+=len(models)%5*3;o.location.y+=len(models)//5*3
    models.append(dict(name=name,p=pos,c=colors))
for i,c in enumerate([blue,'7633BD','168853','1344A4',red,'7E3036','452555']):
    for x in [-.12,.12]:part(dark,x,0,.13,.095,.14,.13,1,4)
    part(c,0,0,.38,.3,.24,.23,.73)
    part(gold,0,0,.36,.28,.23,.036)
    part(c,0,.18,.41,.33,.11,.32,.6,4,-.25)
    part(skin if i<4 else '7AB84A',0,0,.78,.254,.23,.218,.94)
    for x in [-.091,.091]: part(dark,x,-.212,.8,.027,.025,.05,1,4)
    for x in [-.26,.26]:part(steel if i in [0,3,6] else c,x,0,.565,.142,.16,.12,.75)
    if i==1:
        part(c,0,0,1,.41,.39,.06,.8);part(c,0,0,1.24,.28,.28,.25,.05,7,.21)
        part(gold,0,0,1.09,.263,.263,.037)
        part(wood,.39,-.2,.62,.038,.038,.56);part('56E4FF',.39,-.2,1.21,.13,.13,.16,.05,5)
    elif i==2:
        part(c,0,.04,.98,.31,.29,.2,.34)
        for j in range(9):
            a=(j-4)*.33
            part(gold,.36,-.18-.37*cos(a),.62+.37*sin(a),.031,.034,.076,1,6,a)
        part(steel,.36,-.28,.62,.01,.01,.36)
    else:
        part(steel if i in [0,3] else dark,0,0,1,.29,.26,.137,.65)
        part(gold if i==3 else c,0,0,.939,.308,.28,.044)
        if i in [3,6]:
            for j in range(6):part(gold,.2*sin(j*pi/3),.2*cos(j*pi/3),1.16,.09,.09,.14,.1,5)
        else:part(red,0,.045,1.178,.055,.21,.089,.72,4)
        part(steel,.42,-.17,.84,.057,.068,.38,.5,4,.35)
        part(gold,.42,-.06,.52,.14,.05,.045,1,4)
        part(gold,-.28,-.22,.47,.244,.245,.06,1,8,pi/2)
        part(c,-.28,-.29,.47,.2,.2,.04,1,8,pi/2)
        part(gold,-.28,-.34,.47,.073,.073,.035,1,6,pi/2)
    save(['knight','mage','archer','lord','raider','elite','boss'][i])
for animal,c in [('horse','B2602C'),('wolf','596379')]:
    for x in [-.13,.13]:
        for y in [-.28,.28]:
            part(dark,x,y,.1,.07,.08,.1)
            part(c,x,y,.26,.072,.08,.12,1.3)
    part(c,0,0,.48,.234,.45,.17)
    part(blue if animal=='horse' else red,0,0,.56,.25,.23,.1)
    part(c,0,-.36,.66,.145,.135,.246,.88,8,.42)
    part(c,0,-.565,.8,.153,.234,.115,1,4)
    for x in [-.1,.1]:
        part(dark,x,-.427,.956,.059,.064,.119,.05)
        part(gold,x,-.8,.835,.03,.02,.03)
    part(dark,0,.45,.465,.072,.072,.24,.5,6,.48)
    save(animal)
for i,c in enumerate([blue,red,'11BACE','AA4BE6',blue]):
    for z,r,h,col,t in [(.12,.71,.12,dark,.96),(.28,.65,.07,steel,.97),(.78,.58,.45,'8596AE',.8),(1.25,.64,.11,wood,1),(1.4,.66,.05,gold,1)]:
        part(col,0,0,z,r,r,h,t)
    part(dark,0,-.487,.77,.1,.055,.22,1,4)
    if i==1:
        part(dark,0,0,1.62,.37,.37,.21)
        for y,r,h,col in [(0,.222,.56,dark),(-.53,.26,.11,gold),(-.65,.18,.02,'191628')]:
            part(col,0,y,1.85-y*.25,r,r,h,1,8,1.33)
    if i in [0,4]:
        for x in [-.32,.32]:
            for y in [-.32,.32]:part(wood,x,y,1.66,.055,.055,.23)
        part(c,0,0,2.19,.83,.83,.35,.1,8)
        part('518BF3',0,0,2.42,.46,.46,.26,.06)
        part(gold,0,0,2.74,.08,.08,.105,.45)
    if i in [2,3]:
        part(c,0,0,1.75,.05,.05,.24,7,6)
        part(c,0,0,2.23,.35,.35,.24,.01,6)
        part('FFF9BC',0,0,2,.39,.39,.04)
    save(['arrow','cannon','ice','arcane','keep'][i])
for i,c in enumerate(['36814D','B94B27']):
    part(wood,0,0,.38,.12,.125,.38)
    for j,col in enumerate(([c,'449F53','74BD59'] if not i else [c,'F27430','FFB33D'])):
        part(col,0,0,.87+j*.42,.69-j*.117,.69-j*.117,.575,.04,7)
    save('pine' if not i else 'maple')
for j in range(8):
    a=j*2.4
    part('53607B',.44*sin(a),.4*cos(a),.18,.32,.3,.23,.56,6)
for j in range(5):
    part('59F6FF' if j%2 else '228DFF',.3*sin(j*2),.3*cos(j*2),.57,.17,.19,.33+.08*j,.13,5,.4*sin(j*2))
save('ore')
with open(os.path.join(OUT,'Assets/Resources/Models.json'),'w') as f:json.dump({'items':models},f,separators=(',',':'))
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT,'Tools/LastLord.blend'))
bpy.data.objects.new('ExportComplete',None)
print(len(models))


