"""Treasure trail. Run blender -b --factory-startup --python-exit-code 1 -P build_trail.py"""
# Piece, noise, curves, normals and preview shader adapted from ../Kit/build_kit.py.
import math
import bpy
import numpy as np
from pathlib import Path
from mathutils.bvhtree import BVHTree
from mathutils import Matrix
from math import sin, cos, pi, radians

HERE = Path(__file__).resolve().parent
TAU = 2 * math.pi


def rgb(h):
    return np.array([int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)])


def unit(v):
    v = np.asarray(v, float)
    return v / np.maximum(np.linalg.norm(v, axis=-1, keepdims=True), 1e-9)


def mix(a, b, t):
    t = np.clip(np.asarray(t, float), 0, 1)
    return a + (b - a) * (t[..., None] if t.ndim else t)


def smooth(t):
    t = np.clip(t, 0, 1)
    return t * t * (3 - 2 * t)


def lumps(p, seed=0, freq=1.0):
    """Cheap smooth noise, roughly -1..1."""
    r = np.random.default_rng(seed)
    out = np.zeros(len(p))
    for k in range(5):
        d = unit(r.normal(size=3)) * freq * (0.8 + 0.5 * k)
        out += np.sin(p @ d + r.uniform(0, TAU)) / (1 + 0.45 * k)
    return out / 2.4


class Piece:
    def __init__(self, name):
        self.name, self.v, self.f, self.n, self.c, self.uv, self.m = name, [], [], [], [], [], []
        self.count, self.slots = 0, []

    def add(self, mat, v, f, c, a=0.0, uv=None, n=None):
        """Append triangles. Missing normals are area weighted from the faces."""
        v, f = np.asarray(v, float), np.asarray(f, int)
        if n is None:
            n = np.zeros_like(v)
            face = np.cross(v[f[:, 1]] - v[f[:, 0]], v[f[:, 2]] - v[f[:, 0]])
            for k in range(3):
                np.add.at(n, f[:, k], face)
        else:
            # Keep winding and supplied shading normals on the same side.
            n = np.asarray(n, float)
            face = np.cross(v[f[:, 1]] - v[f[:, 0]], v[f[:, 2]] - v[f[:, 0]])
            back = (face * n[f].sum(1)).sum(1) < 0
            f = np.where(back[:, None], f[:, ::-1], f)
        if mat not in self.slots:
            self.slots.append(mat)
        c = np.broadcast_to(np.asarray(c, float), (len(v), 3))
        a = np.broadcast_to(np.asarray(a, float), (len(v),))
        self.v.append(v); self.f.append(f + self.count); self.n.append(unit(n))
        self.c.append(np.column_stack([np.clip(c, 0, 1), np.clip(a, 0, 1)]))
        self.uv.append(np.zeros((len(v), 2)) if uv is None else np.asarray(uv, float))
        self.m.append(np.full(len(f), self.slots.index(mat)))
        self.count += len(v)

    def build(self):
        v, f, n, c, uv, m = map(np.concatenate, (self.v, self.f, self.n, self.c, self.uv, self.m))
        me = bpy.data.meshes.new(self.name)
        me.from_pydata(v.tolist(), [], f.tolist())
        me.polygons.foreach_set("use_smooth", np.ones(len(f), bool))
        me.polygons.foreach_set("material_index", m.astype(np.int32))
        loops = np.empty(len(me.loops), np.int32)
        me.loops.foreach_get("vertex_index", loops)
        me.uv_layers.new(name="UV").data.foreach_set("uv", uv[loops].ravel().astype(np.float32))
        me.color_attributes.new("Paint", "FLOAT_COLOR", "CORNER").data.foreach_set("color", c[loops].ravel().astype(np.float32))
        for slot in self.slots:
            me.materials.append(material(slot))
        me.update()
        me.normals_split_custom_set_from_vertices(n.tolist())
        ob = bpy.data.objects.new(self.name, me)
        bpy.context.scene.collection.objects.link(ob)
        return ob


# ---- shapes -----------------------------------------------------------------
def ico(level):
    p = (1 + 5 ** 0.5) / 2
    v = [(-1, p, 0), (1, p, 0), (-1, -p, 0), (1, -p, 0), (0, -1, p), (0, 1, p), (0, -1, -p), (0, 1, -p), (p, 0, -1), (p, 0, 1), (-p, 0, -1), (-p, 0, 1)]
    f = [(0, 11, 5), (0, 5, 1), (0, 1, 7), (0, 7, 10), (0, 10, 11), (1, 5, 9), (5, 11, 4), (11, 10, 2), (10, 7, 6), (7, 1, 8), (3, 9, 4), (3, 4, 2), (3, 2, 6), (3, 6, 8), (3, 8, 9), (4, 9, 5), (2, 4, 11), (6, 2, 10), (8, 6, 7), (9, 8, 1)]
    v = [tuple(x) for x in unit(v)]
    for _ in range(level):
        seen, out = {}, []

        def mid(a, b):
            k = (min(a, b), max(a, b))
            if k not in seen:
                seen[k] = len(v)
                v.append(tuple(unit(np.add(v[a], v[b]))))
            return seen[k]
        for a, b, c in f:
            x, y, z = mid(a, b), mid(b, c), mid(c, a)
            out += [(a, x, z), (b, y, x), (c, z, y), (x, y, z)]
        f = out
    return np.array(v), np.array(f)


def grid(rows, cols, wrap=False):
    f = []
    for i in range(rows - 1):
        for j in range(cols - 1):
            a, b, c, d = i * cols + j, i * cols + j + 1, (i + 1) * cols + j + 1, (i + 1) * cols + j
            f += [(a, b, c), (a, c, d)]
    return np.array(f)


def curve(points, n):
    p = np.asarray(points, float)
    p = np.vstack([2 * p[0] - p[1], p, 2 * p[-1] - p[-2]])
    out = []
    for t in np.linspace(0, len(p) - 3 - 1e-6, n):
        i, u = int(t), t % 1
        a, b, c, d = p[i:i + 4]
        out.append(0.5 * (2 * b + (c - a) * u + (2 * a - 5 * b + 4 * c - d) * u * u + (3 * b - a - 3 * c + d) * u ** 3))
    return np.array(out)


def frames(path):
    t = unit(np.gradient(path, axis=0))
    side = unit(np.cross(t[0], [0.13, 1, 0.07]))
    u = [side]
    for k in range(1, len(t)):
        side = unit(side - t[k] * (side @ t[k]))
        u.append(side)
    u = np.array(u)
    return u, np.cross(t, u)


def tube(path, radius, segs, shape=None):
    """Swept tube with a seam for UVs. shape(theta, s) scales the radius."""
    u, w = frames(path)
    s = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(path, axis=0), axis=1))])
    th = np.linspace(0, TAU, segs + 1)
    T, S = np.meshgrid(th, s)
    r = np.asarray(radius)[:, None] * (shape(T, S / s[-1]) if shape else 1)
    v = path[:, None] + r[..., None] * (np.cos(T)[..., None] * u[:, None] + np.sin(T)[..., None] * w[:, None])
    return v.reshape(-1, 3), grid(len(path), segs + 1), T.ravel(), S.ravel(), r.ravel()


def weld(v, f, segs):
    """Normals that agree across a tube's UV seam."""
    n = np.zeros_like(v)
    face = np.cross(v[f[:, 1]] - v[f[:, 0]], v[f[:, 2]] - v[f[:, 0]])
    for k in range(3):
        np.add.at(n, f[:, k], face)
    n = n.reshape(-1, segs + 1, 3)
    n[:, 0] = n[:, -1] = n[:, 0] + n[:, -1]
    return n.reshape(-1, 3)


def blob(p, center, radii, level, low, high, bump=0.1, freq=3.0, seed=0, wind=0.25, mat="Leaf"):
    d, f = ico(level)
    q = d * (1 + bump * lumps(d, seed, freq))[:, None]
    v = np.asarray(center) + q * radii
    n = unit(d / np.asarray(radii) + 0)
    fn = np.zeros_like(v)
    face = np.cross(v[f[:, 1]] - v[f[:, 0]], v[f[:, 2]] - v[f[:, 0]])
    for k in range(3):
        np.add.at(fn, f[:, k], face)
    n = unit(0.45 * n + 0.55 * unit(fn))
    t = 0.5 + 0.42 * d[:, 2] + 0.25 * lumps(d, seed, freq)
    p.add(mat, v, f, mix(low, high, t), wind, None, n)

# ---- Blender scene ----------------------------------------------------------
TEX = {"Bark": "Bark.png", "Stone": "Stone.png", "Timber": "Timber.png"}


def material(name):
    if name in bpy.data.materials:
        return bpy.data.materials[name]
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree; b = nt.nodes["Principled BSDF"]
    b.inputs["Roughness"].default_value = 0.85
    paint = nt.nodes.new("ShaderNodeVertexColor"); paint.layer_name = "Paint"
    gamma = nt.nodes.new("ShaderNodeGamma"); gamma.inputs[1].default_value = 2.2
    nt.links.new(paint.outputs[0], gamma.inputs[0])
    if name in TEX:
        im = nt.nodes.new("ShaderNodeTexImage"); im.image = bpy.data.images.load(str(HERE.parent / "Kit" / "textures" / TEX[name]), check_existing=True)
        mul = nt.nodes.new("ShaderNodeMixRGB"); mul.blend_type = "MULTIPLY"; mul.inputs[0].default_value = 1
        nt.links.new(im.outputs[0], mul.inputs[1]); nt.links.new(gamma.outputs[0], mul.inputs[2])
        cover = nt.nodes.new("ShaderNodeMixRGB")
        nt.links.new(paint.outputs[1], cover.inputs[0]); nt.links.new(mul.outputs[0], cover.inputs[1]); nt.links.new(gamma.outputs[0], cover.inputs[2])
        nt.links.new(cover.outputs[0], b.inputs["Base Color"])
    else:
        nt.links.new(gamma.outputs[0], b.inputs["Base Color"])
    return m



HINGE = (-.43, -.64, .25)
TOP = (0, .035, 1.7)
LID = (0, .275, .4)
LINING = .262
GOLD, BRASS = "FFC24D", "D39843"
MOSS, LIGHT = rgb("517526"), rgb("B8CD49")


def circle(n):
    a = np.arange(n) * TAU / n
    return np.column_stack((np.cos(a), np.sin(a)))


def rect(w, d, b, steps=2):
    """Rounded footprint with half extents w,d."""
    return np.array([(x*(w-b)+b*cos(t), y*(d-b)+b*sin(t))
                     for i, (x,y) in enumerate([(1,1),(-1,1),(-1,-1),(1,-1)])
                     for t in np.linspace(i*pi/2, (i+1)*pi/2, steps+1)])


def surface(p, rows, color, mat="Timber", alpha=1, caps=True, loop=False, grain=False):
    """Loft CCW profiles, optionally turning the last profile back into the first."""
    v = np.array(rows, float)
    h, w, _ = v.shape
    if isinstance(color, str):
        color = rgb(color)
    c = np.broadcast_to(color, v.shape).copy()
    v, c = v.reshape(-1,3), c.reshape(-1,3)
    faces = []
    for i in range(h if loop else h-1):
        for j in range(w):
            a, b = i*w+j, i*w+(j+1)%w
            d, e = (a+w)%len(v), (b+w)%len(v)
            faces.extend([(a,b,e),(a,e,d)])
    if caps and not loop:
        for j in range(w):
            a, b = j, (j+1)%w
            faces.extend([(len(v),b,a),(len(v)+1,len(v)-w+a,len(v)-w+b)])
        v = np.vstack([v,v[:w].mean(0),v[-w:].mean(0)])
        c = np.vstack([c,c[:w].mean(0),c[-w:].mean(0)])
    f = np.array(faces)
    # Angle-weighted normals keep the highlights even across long plank bevels.
    n = np.zeros_like(v)
    for k in range(3):
        a, b, d = np.roll(f,k,axis=1).T
        u, t = unit(v[b]-v[a]), unit(v[d]-v[a])
        angle = np.arccos(np.clip((u*t).sum(1),-1,1))
        np.add.at(n,a,unit(np.cross(u,t))*angle[:,None])
    if mat == "Stone":
        uv = v[:,:2]*.95+v[:,2:]*[.48,.77]
    else:
        # Stay within one plank in the kit atlas.
        u, t = (v[:,2],v[:,0]) if grain else (v[:,0],v[:,2])
        uv = np.c_[u*.83+.31, .155+.062*np.sin(6*t+v[:,1]*4)]
    p.add(mat,v,f,c,alpha,uv,n)


def lathe(p, center, profile, color, n=16, mat="Timber", alpha=1, loop=False):
    rows = [np.c_[circle(n)*r,np.full(n,z)]+center for z,r in profile]
    if isinstance(color,list):
        color = np.array([rgb(h) for h in color])[:,None]
    surface(p,rows,color,mat,alpha,loop=loop)


def box(p, center, size, color, b=.01, mat="Timber", alpha=1, grain=False, steps=2):
    x,y,z = np.array(size)*.5
    b = min(b,min(x,y,z)*.8)
    rows = []
    for h,r in [(-z,.65*b),(-z+b,0),(z-b,0),(z,.65*b)]:
        a = rect(x-r,y-r,b-r,steps)
        rows.append(np.c_[a,np.full(len(a),h)]+center)
    surface(p,rows,color,mat,alpha,grain=grain)


def oval(p, center, radii, color, level=1, mat="Timber", alpha=1, tilt=0, bump=0):
    d,f = ico(level)
    rot = np.asarray(Matrix.Rotation(-tilt,3,'Y'))
    q = d * (1+bump*lumps(d,len(p.v),3))[:,None]
    v = (q*radii)@rot.T+center
    n = (d/radii)@rot.T
    if isinstance(color,str):
        color = rgb(color)
    c = color*(.93+.12*d[:,2:]+.04*lumps(d,3,4)[:,None])
    p.add(mat,v,f,c,alpha,v[:,:2]+v[:,2:]*[.45,.84],n)


def line(p, points, r, color, seg=7, mat="Timber", alpha=1):
    path = np.asarray(points,float)
    rad = np.broadcast_to(r,len(path))
    v,f,t,s,_ = tube(path,rad,seg)
    uv = np.c_[s*1.5,.15+.056*np.cos(t)]
    if mat=="Bark":
        uv = np.c_[t/TAU,s*1.2]
    p.add(mat,v,f,rgb(color),alpha,uv,weld(v,f,seg))
    for k,sign in ((0,-1),(-1,1)):
        ring = v.reshape(len(path),seg+1,3)[k,:seg]
        p.add(mat,np.vstack([path[k],ring]),[(0,i+1,(i+1)%seg+1) for i in range(seg)],
              rgb(color),alpha,n=np.tile(unit(np.gradient(path,axis=0)[k])*sign,(seg+1,1)))


def moss(p, center, radius, seed=0):
    blob(p,center,radius,1,MOSS,LIGHT,.085,3,seed,0)


def fit(p, size, center=True):
    """Bake dimensions into mesh coordinates, preserving ground contact."""
    v = np.concatenate(p.v)
    lo,hi = v.min(0),v.max(0)
    offset = (lo+hi)/2 if center else np.zeros(3)
    offset[2] = lo[2]
    scale = np.where(np.array(size)>0, np.array(size)/(hi-lo),1.)
    for i in range(len(p.v)):
        p.v[i] = (p.v[i]-offset)*scale
        p.n[i] = unit(p.n[i]/scale)
    return p


# ---- Cottages and doors ---------------------------------------------------
def trunk(p, levels, count, old=False):
    t,z = np.meshgrid(np.linspace(0,TAU,count+1),[s[0] for s in levels])
    r = np.array([s[1] for s in levels])[:,None]
    wave = .07*np.sin(8*t+z*1.8)+.035*np.cos(13*t-z*3)
    x = r*np.cos(t)*(1+wave)
    y = r*np.sin(t)*(1+wave)
    if not old:
        y = np.maximum(y+.045,-.405)
    v = np.stack([x,y,z],-1).reshape(-1,3)
    f = grid(len(levels),count+1)
    c = mix(rgb("AA8272"),rgb("FFF3D8"),.58+wave.ravel()*5)
    p.add("Bark",v,f,c,0,np.c_[t.ravel()*3/TAU,z.ravel()*.77],weld(v,f,count))


def house(square):
    p = Piece("StumpHouse"+("Square" if square else "Round"))
    trunk(p,[(0,.665),(.17,.646),(.38,.62),(.8,.589),(1.2,.586),(1.422,.561)],40)
    # Fluted buttress roots frame the doorstep, kept behind the hinge.
    for i,t in enumerate([-.68,0,.68,1.57,2.42,pi,pi+.68]):
        path = np.array([[r*cos(t),r*sin(t)+.028,z] for r,z in
                         [(.734,.046),(.695,.16),(.565,.31),(.52,.56),(.51,.86),(.5,1.19)]])
        line(p,path,[.074,.109,.145,.126,.097,.046],"FFE8C9",10,"Bark",0)
        p.v[-3][:,2] = np.maximum(0,p.v[-3][:,2])
        if i%2==0:
            moss(p,(.65*cos(t),.65*sin(t),.32),(.143,.119,.083),i)
    # Keep the inner corners of the niche clear of root tips and moss.
    for v in p.v:
        inside = (abs(v[:,0])<.55) & (v[:,2]>.14)
        v[inside,1] = np.maximum(v[inside,1],-.397)
    # A continuous moss roof with an uneven scalloped eave.
    lathe(p,(0,.035,0),[(1.33,.48),(1.42,.643),(1.52,.583),(1.571,.33),(1.58,.16)],
          ["415820","65892A","A2BB39","B5C94B","8AA731"],32,"Leaf",0)
    for i,(x,y) in enumerate(circle(15)):
        z = 1.408+.035*sin(5*i)
        moss(p,(.524*x,.035+.53*y,z),(.183,.164,.15+.031*cos(3*i)),i)
    lathe(p,TOP,[(-.192,.216),(-.06,.179),(-.019,.183),(0,.165)],"FFEBCD",18,"Bark",0)
    # Keep the back of the niche dark even through the plank seams.
    shape = rect(1,1,.06,3) if square else circle(36)
    def contour(r,y):
        return np.c_[shape[:,0]*r,np.full(len(shape),y),.68+shape[:,1]*r]
    surface(p,[contour(.453,-.39),contour(.453,-.416)],"321E1C")
    surface(p,[contour(r,y) for r,y in [(.442,-.611),(.442,-.399),(.555,-.242),
                                        (.555,-.612),(.533,-.64),(.465,-.64)]],
            np.array([rgb(c) for c in ["824221","422016","713C20","C67C3C","F7BB63","F2AD55"]])[:,None],
            loop=True)
    if square:
        box(p,(0,-.515,1.19),(1.175,.26,.15),"F6B65E",.027)
    for side in [-1,1]:
        for z in ([.357,1.182] if square else [.68]):
            oval(p,(side*(.467 if square else .502),-.643,z),(.024,.012,.024),"9D5629")
        for i in range(3):
            moss(p,(side*(.496+.045*i),-.47+.018*i,.068+.015*i),
                 (.101,.101,.078+.02*i),i+6)
        for i in range(2):
            oval(p,(side*(.585+.066*i),-.184,.441+.073*i),(.111,.045,.045),
                 "A6C33E",1,"Leaf",0,side*(1.18-i*.68))
    for y,z,w,d,h in [(-.537,.058,.42,.213,.058),(-.527,.166,.345,.171,.058)]:
        box(p,(0,y,z),(2*w,2*d,2*h),"F4DDC1",.039,"Stone",.32)
    # Constrain the soft extremities without moving any sockets.
    for v in p.v:
        v[:] = np.clip(v,[-.8,-.75,0],[.8,.75,1.7])
    return p


def door(square):
    p = Piece("Door"+("Square" if square else "Round"))
    # Five staves cut from the same disk. Angular sampling keeps the end staves round.
    for i in range(5):
        left,right = -.43+i*.172+.002,-.43+(i+1)*.172-.002
        if square:
            poly = rect((right-left)/2,.43,.013,2)+[(left+right)/2,0]
        else:
            a = np.linspace(math.acos(right/.43),math.acos(left/.43),6)
            poly = np.vstack((np.c_[np.cos(a),np.sin(a)],np.c_[np.cos(a[::-1]),-np.sin(a[::-1])]))*.43
            if i==2:
                poly[:,1] *= .43/poly[:,1].max()
        mid = poly.mean(0)
        rows = []
        for y,k in [(.062,.91),(.054,1),(.008,1),(0,.91)]:
            q = mid+(poly-mid)*[k,.983 if k<1 else 1]
            rows.append(np.c_[q[:,0]*(.43/.428)+.43,np.full(len(q),y),q[:,1]+.43])
        color = rgb(["317B74","3B9388","368479","40968B","337F77"][i])
        surface(p,rows,np.array([color*t for t in [.74,.57,.64,1.06]])[:,None])
    # A recessed backing closes the seams, with a low relief brass rose and knob.
    q = (rect(.419,.419,.02) if square else circle(32)*.419)+.43
    surface(p,[np.c_[q[:,0],np.full(len(q),y),q[:,1]] for y in [.061,.035]],"153D39")
    for z in (.204,.656):
        box(p,(.43,.068,z),(.742 if square else .623,.029,.074),"31746E",.009,steps=1)
    oval(p,(.688,-.005,.43),(.091,.024,.091),"975322")
    oval(p,(.688,-.058,.43),(.075,.07,.075),GOLD)
    return p


# ---- Perch and prizes -----------------------------------------------------
def bird():
    p = Piece("TopBird")
    oval(p,(0,0,.191),(.172,.155,.176),"3483B3",2)
    oval(p,(0,-.048,.296),(.147,.134,.139),"387FB3",2)
    oval(p,(0,-.111,.165),(.126,.078,.128),"FFE7B0",1)
    for s in (-1,1):
        oval(p,(s*.069,-.024,.031),(.057,.067,.031),"EC952B")
        oval(p,(s*.154,.014,.184),(.056,.142,.094),"225D96")
        oval(p,(s*.177,-.04,.19),(.04,.075,.047),"51A6CD",0)
        oval(p,(s*.075,-.16,.314),(.029,.024,.033),"2F2220")
        oval(p,(s*.075-.006,-.181,.326),(.009,.006,.009),"FFF8DD",0)
    oval(p,(0,-.191,.265),(.055,.048,.022),"CE6322")
    oval(p,(0,-.193,.282),(.061,.06,.031),"FFB833")
    oval(p,(-.028,-.017,.421),(.022,.023,.057),"458CB8",1,tilt=-.69)
    oval(p,(.025,-.015,.419),(.018,.02,.042),"286A97",1,tilt=-.39)
    return fit(p,(0,0,.45),False)


def seed(p, points, widths, color, thickness):
    """Rounded, tapering blade in the frontal plane."""
    path = np.array(points)
    tangent = unit(np.gradient(path,axis=0))
    normal = np.c_[-tangent[:,2],np.zeros(len(path)),tangent[:,0]]
    rows = []
    for a,b,w in zip(path,normal,widths):
        rows.append([a+b*x*w-[0,y*min(thickness,w),0] for x,y in circle(10)])
    surface(p,rows,rgb(color)*(.9+circle(10)[:,0:1]*.19))


def lantern(treasure):
    p = Piece("TreasureLantern" if treasure else "TopLantern")
    if not treasure:
        for z in [.035,.351]:
            box(p,(0,0,z),(.331,.303,.07),"B07039",.017)
            box(p,(0,0,z+.031),(.301,.277,.021),"E1A24E",.007)
        for s in (-1,1):
            for j in (-1,1):
                box(p,(s*.122,j*.111,.19),(.042,.042,.268),"95502C")
            for k in (-1,1):
                line(p,[(s*.104,k*.112,.07),(-s*.104,k*.112,.319)],.009,"B96F28",5)
        box(p,(0,0,.191),(.232,.215,.256),"FFDB71")
        lathe(p,(0,0,0),[(.385,.054),(.41,.04)],"7C4224",12)
        loop = [(cos(t)*.065,0,.445+.058*sin(t)) for t in np.linspace(0,TAU,19)]
        line(p,loop,.017,"A76532",8)
        return fit(p,(0,0,.5))
    lathe(p,(0,0,0),[(0,.098),(.009,.111),(.039,.103),(.052,.09)],
          ["A66221",GOLD,"EFA131","A05816"])
    lathe(p,(0,0,0),[(.045,.09),(.109,.094),(.17,.093),(.207,.09)],
          ["FF9B1F","FFF190","FFE17B","FF9C19"])
    lathe(p,(0,0,0),[(.196,.089),(.2,.11),(.223,.112),(.23,.098),(.264,.052),(.27,.023)],
          ["894613","D78421",GOLD,"DB8621",GOLD,"9E5016"])
    for x,y in circle(8):
        for s in (-1,1):
            line(p,[(.09*x,.09*y,.044),(.096*(x-.37*s*y),.096*(y+.37*s*x),.12),
                    (.065*(x-s*y),.065*(y+s*x),.204)],.0065,"D98A23",5)
    oval(p,(0,0,.277),(.039,.039,.034),GOLD)
    seed(p,[(-.009,0,.28),(-.046,0,.32),(-.067,0,.374),(-.074,0,.417),(-.067,0,.446),(-.058,0,.451)],
         [.008,.033,.048,.035,.014,.004],"FFB42A",.019)
    seed(p,[(.009,0,.28),(.051,0,.313),(.098,0,.325),(.146,0,.323),(.177,0,.311),(.19,0,.302)],
         [.009,.023,.042,.048,.035,.006],"FFBD2E",.019)
    return fit(p,(0,0,.45),False)


def bell():
    p = Piece("TreasureBell")
    for s in (-1,1):
        line(p,[(s*.155,0,.015),(s*.15,0,.12),(s*.143,0,.22),(s*.124,0,.282)],
             [.034,.03,.028,.031],"FFE6C3",9,"Bark",0)
        moss(p,(s*.155,0,.026),(.058,.064,.032))
    line(p,curve([(-.185,0,.234),(-.095,0,.304),(0,0,.322),(.095,0,.304),(.185,0,.234)],11),
         [.02,.029,.032,.034,.036,.035,.038,.034,.034,.031,.018],"BA7137",9)
    line(p,[(0,0,.236),(0,0,.309)],.014,BRASS)
    lathe(p,(0,0,0),[(.086,.091),(.084,.111),(.097,.11),(.12,.093),(.189,.079),(.221,.068),
                     (.241,.04),(.244,.014),(.222,.014),(.178,.066),(.11,.082)],
          ["415777","EFFAFF","ACCCDF","638AAF","90B7DE","C3DEEF","D9EBF5","638AAA",
           "3E5772","394967","344050"],20,loop=True)
    line(p,[(0,0,.073),(0,0,.245)],.008,"647D96")
    oval(p,(0,0,.076),(.03,.03,.03),"88B1D4")
    for x,y in circle(8):
        oval(p,(x*.092,y*.092,.121),(.01,.01,.014),"E2F7FF",0)
    seed(p,[(.073,-.012,.342),(.018,-.026,.372),(-.031,-.028,.386),(-.09,-.024,.387),(-.134,-.018,.406)],
         [.007,.038,.047,.032,.004],"9FCF46",.016)
    return fit(p,(0,0,.4))


def shell():
    p = Piece("TreasureShell")
    # Expanding whorl. The raised lip turns back into a shaded inner opening.
    rows,colors = [],[]
    for i,t in enumerate(np.linspace(0,1,51)):
        a = t*TAU*1.68-TAU*1.68-.68
        r = .01+.16*t**1.55
        w = .009+.093*t**1.62
        radial = np.array([cos(a),0,sin(a)])
        center = r*radial+[0,-.149*(1-t**1.47),.194]
        row = [center+radial*x*w+[0,y*w*1.27,0] for x,y in circle(14)]
        rows.append(row)
        colors.append("207F7D" if i in (10,11,20,21,29,30,36,37,42,43,47,48) else "FFE8C7")
    tangent = np.array([-sin(a),0,cos(a)])
    for scale,offset,col in [(1.07,.016,"FFF7DF"),(.87,.022,"FFF1D9"),(.76,.004,"E6AF81"),(.54,-.056,"975353")]:
        rows.append(center+(np.array(row)-center)*scale+tangent*offset)
        colors.append(col)
    # The sweep travels along +tangent, with radial x Y pointing along it.
    surface(p,rows,np.array([rgb(c) for c in colors])[:,None])
    oval(p,(0,-.028,.194),(.087,.081,.088),"E3A771",2)
    return fit(p,(0,0,.4))


# ---- Stone landmarks -----------------------------------------------------
def stone(p,center,radii,level=1,tilt=0,dark=False):
    oval(p,center,radii,"897E70" if dark else "E0DCD3",level,"Stone",.21,tilt,.047)


def arc(p, center, radii, half, base, bend, r):
    """Carved crescent following the surface of an ellipsoid."""
    path = []
    for t in np.linspace(-1,1,11):
        x,z = half*t,base+bend*t*t
        y = -radii[1]*math.sqrt(max(0,1-(x/radii[0])**2-(z/radii[2])**2))
        path.append(np.array(center)+[x,y,z])
    line(p,path,r*np.array([.27,.78,.94,1,1,1,1,1,.94,.78,.27]),"443932",6,"Stone")


def turtle():
    p = Piece("StoneTurtle")
    stone(p,(.097,.083,.291),(.593,.487,.26),2,dark=True)
    # Recessed shell below individually domed paving stones.
    stone(p,(.09,.081,.355),(.533,.441,.354),2,dark=True)
    def dome(t,a,raise_by=0):
        return np.array([.09+.598*sin(t)*cos(a),.08+.51*sin(t)*sin(a),.337+.425*cos(t)+raise_by])
    for band,(t0,t1,n) in enumerate([(.018,.55,1),(.55,1.164,7),(1.164,1.615,12)]):
        for j in range(n):
            a = (j+.35*band)*TAU/n
            if not band:
                corners = np.array([dome(.55,t) for t in np.arange(7)*TAU/7])
                mid = dome(0,0,.015)
            else:
                s = pi/n
                corners = np.array([dome(t0,a-s),dome(t1,a-s),dome(t1,a),
                                    dome(t1,a+s),dome(t0,a+s),dome(t0,a)])
                mid = dome((t0+t1)/2,a,.022)
            base = np.array([.09,.08,.337])
            rows = [base+(corners-base)*.86,mid+(corners-mid)*.986,mid+(corners-mid)*.77+[0,0,.016]]
            surface(p,rows,np.array([rgb(c) for c in ["70685F","C4B4A2","F4E5CE"]])[:,None],"Stone",.34)
    for i,(x,y) in enumerate([(-.427,.308),(.53,.355),(-.12,-.385),(.493,-.25)]):
        stone(p,(x,y,.104),(.193,.159,.143))
    head = (-.493,-.29,.25)
    size = (.272,.262,.237)
    stone(p,head,size,2)
    for s in [-1,1]:
        c = np.array(head)+[s*.136,-.211,.027]
        path = [c+[t*.061,.034*t*s,.026*t*t] for t in np.linspace(-1,1,8)]
        line(p,path,[.004,.012,.015,.015,.015,.015,.012,.004],"443830",6,"Stone")
    arc(p,head,size,.104,-.091,.036,.012)
    for i,(x,y,z) in enumerate([(.051,.1,.759),(.18,.147,.732),(.282,.207,.686),
                                 (-.489,-.283,.469),(-.56,-.332,.45),(.459,-.195,.567)]):
        moss(p,(x,y,z),(.114,.102,.059),i)
    return fit(p,(1.5,1.2,.8))


def frog():
    p = Piece("StoneFrog")
    stone(p,(0,.089,.38),(.45,.418,.395),2)
    head,size = (0,-.118,.582),(.536,.438,.261)
    stone(p,head,size,2)
    arc(p,head,size,.389,-.07,.123,.022)
    for s in (-1,1):
        stone(p,(s*.408,.117,.241),(.206,.326,.272),1,-s*.48)
        stone(p,(s*.407,-.098,.09),(.192,.224,.104))
        stone(p,(s*.174,-.312,.275),(.098,.11,.253),1,s*.34)
        for j in range(3):
            stone(p,(s*(.073+j*.059),-.408,.067),(.052,.112,.076),1)
        eye = (s*.294,-.195,.769)
        size = (.192,.18,.198)
        stone(p,eye,size,2)
        arc(p,eye,size,.114,.062,-.068,.022)
        for i,(x,y,z,r) in enumerate([(.365,-.159,.928,.083),(.456,.115,.491,.113),
                                    (.4,.245,.464,.11),(.359,-.274,.127,.071)]):
            moss(p,(x*s,y,z),(r,r,.56*r),i)
    moss(p,(0,.079,.762),(.136,.19,.081))
    return fit(p,(1.2,1.1,.95))


# ---- Clearing ------------------------------------------------------------
def mushroom():
    p = Piece("MushroomTall")
    profile = [(0,.117),(.067,.159),(.201,.163),(.39,.112),(.652,.089),(.838,.116),(.88,.13)]
    rows = [np.c_[circle(16)*r,np.full(16,z)]+[.035*sin(z*6),0,0] for z,r in profile]
    surface(p,rows,np.array([rgb(c) for c in ["B58B54","E6BF84","FFF0C0","FFE6B6",
                                                "EDBD87","B47C54","925336"]])[:,None])
    lathe(p,(-.034,0,0),[(.843,.078),(.803,.185),(.813,.283),(.84,.339),(.885,.35),
                          (.947,.339),(1.088,.263),(1.205,.146),(1.25,.05)],
          ["AD6032","FBD092","FFE4AD","B73F23","E0522D","EB5831","F56639","FF8351","FF9364"],24)
    # Flush lentil spots following the two slopes of the cap.
    for n,z,r,slope,w in [(8,.982,.319,.54,.056),(6,1.148,.204,.984,.046)]:
        for i,(x,y) in enumerate(circle(n)):
            a = math.atan2(y,x)+z*6
            dx = np.array([-sin(a),cos(a),0])
            dy = np.array([-cos(a)*cos(slope),-sin(a)*cos(slope),sin(slope)])
            normal = np.cross(dx,dy)
            rows = [[np.array([r*cos(a)-.034,r*sin(a),z])+normal*h+
                     (dx*u+dy*v)*(w*k*(.9+.133*sin(i*7))) for u,v in circle(7)]
                    for h,k in [(-.018,.91),(.006,1),(.012,.76)]]
            surface(p,rows,"FFF1BC")
    for i,(x,y) in enumerate(circle(4)):
        moss(p,(.14*x,.14*y,.059),(.079,.084,.07),i)
    return fit(p,(.7,.7,1.25))


def old_stump():
    p = Piece("OldStump")
    trunk(p,[(0,.417),(.136,.386),(.35,.345),(.516,.332),(.548,.308)],32,True)
    # Concentric growth lines with a slightly wandering heart.
    rows,cols = [],[]
    for i in range(4):
        for r,col in [(.338,"D69453"),(.315,"F9C974"),(.303,"AE602F")]:
            b = r-.076*i
            xy = circle(22)
            xy = xy*b*(1+.035*np.sin(np.arange(22)*TAU/22*3))[:,None]
            rows.append(np.c_[xy,np.full(22,.547+i*.0006)]+[.008*i,.003*i,0])
            cols.append(rgb(col))
    rows.insert(0,np.c_[circle(22)*.345,np.full(22,.503)])
    cols.insert(0,rgb("90502D"))
    surface(p,rows,np.array(cols)[:,None],caps=False)
    lathe(p,(.024,.009,0),[(.525,.083),(.549,.076)],"E7A454",16)
    for i in (0,1,4,5,6,10):
        x,y = circle(12)[i]
        moss(p,(x*.368,y*.368,.082),(.118,.107,.109),i)
    return fit(p,(.9,.9,.55))


def pile(opened):
    p = Piece("LeafPileOpen" if opened else "LeafPile")
    palette = ["E59523","BF5728","9EAC36","FFC448","D56821","EBAD2B","728F28"]
    # A low dark core under the overlapping leaves. Both poses share the
    # same leaf sizes, colors and order. Every blade is still.
    if opened:
        lathe(p,(0,0,0),[(0,.531),(0,.643),(.052,.644),(.099,.587),(.051,.527)],
              ["87411B","954119","B96B20","DA7D24","A65519"],24,"Leaf",0,True)
    else:
        lathe(p,(0,0,0),[(0,.417),(.074,.36),(.161,.264),(.247,.105)],
              ["89431A","AC501E","D17823","EDA12E"],20,"Leaf",0)
    random = np.random.default_rng(12)
    for i in range(56):
        if opened:
            band,index = divmod(i,28)
            a = (index+.45*band)*TAU/28
            dist = .626-.058*band+.012*sin(i*5)
            height = .063+.041*band+.025*cos(i*2)
            tilt = -.64+.97*band
            angle = .22+.28*cos(i*5)
        else:
            lo,n,dist,height,tilt = next(item for item in [
                (0,5,.47,.012,-.02),(5,22,.351,.092,-.78),
                (27,17,.229,.2,-.67),(44,10,.105,.27,-.38),(54,2,.032,.298,0)]
                if i<item[0]+item[1])
            a = (i-lo)*TAU/n+lo
            angle = .23*sin(i*4) if i<5 else 1.01+.31*cos(i*4)
        radial = np.array([cos(a),sin(a),0])
        side = np.array([-sin(a),cos(a),0])
        center = radial*dist+[0,0,height+.009*sin(i)]
        w = random.uniform(.092,.118)
        length = random.uniform(.151,.185)
        axis = side*cos(angle)+radial*sin(angle)
        cross = -radial*cos(angle)+side*sin(angle)
        rows = []
        for t,b in [(-1,.025),(-.64,.73),(-.32,.97),(-.18,.69),(.16,1),(.47,.7),(1,.024)]:
            row = []
            for u in (-1,0,1):
                delta = axis*t*length+cross*u*b*w
                z = .029*(1-t*t)-abs(u)*b*.027+tilt*(delta@radial)+.014*t*u
                pt = center+delta+[0,0,z]
                pt[2] = max(0,pt[2])
                if opened:
                    pt[:2] *= max(.502,np.linalg.norm(pt[:2]))/np.linalg.norm(pt[:2])
                row.append(pt)
            rows.append(row)
        v = np.array(rows).reshape(-1,3)
        c = rgb(palette[i%len(palette)])*np.tile([.82,1.14,.92],7)[:,None]
        p.add("Leaf",v,grid(7,3)[:,::-1],c,0)
        # The kit leaf shader draws both sides. Raised central veins catch the key light.
        if i%2 and i>3:
            line(p,v[[1,7,13,19]]+[0,0,.001],[.004,.004,.003,.001],"FFD26E",4,"Leaf",0)
    if opened:
        # Preserve the circular aperture while adjusting the outer footprint.
        for v in p.v:
            r = np.linalg.norm(v[:,:2],axis=1)
            weight = np.clip((r-.485)/.18,0,1)
            v[:,1] *= 1-.065*weight
    if opened:
        # Lock the inner radius against any recentering from asymmetrical tips.
        fit(p,(1.5,1.4,.2))
        inner = min(np.linalg.norm(v[:,:2],axis=1).min() for v in p.v)
        for v in p.v:
            radius = np.linalg.norm(v[:,:2],axis=1)
            weight = np.clip((.652-radius)/(.652-inner),0,1)
            v[:,:2] *= (1+weight*(.482-inner)/radius)[:,None]
        return p
    return fit(p,(1.1,1,.35))


# ---- Coffer --------------------------------------------------------------
def chest():
    p = Piece("Chest")
    # Return the rolled wooden lip down the inside wall to the cushion.
    rows, colors = [],[]
    for z,w,d,col in [(0,.337,.213,"A06C4C"),(.026,.362,.238,"D2925F"),(.35,.38,.255,"E2A273"),
                      (.387,.38,.255,"FFC982"),(.4,.368,.243,"FFD69C"),(.4,.332,.207,"FFD08B"),
                      (.383,.321,.196,"BA7447"),(.102,.31,.187,"703922")]:
        rows.append(np.c_[rect(w,d,.042,3),np.full(16,z)])
        colors.append(rgb(col))
    surface(p,rows,np.array(colors)[:,None],"Timber",.29)
    for s in [-1,1]:
        for z in [.132,.254]:
            line(p,[(-.33,s*(.238+.049*z),z),(.33,s*(.238+.049*z),z)],.004,"6A361C",5)
        for k in [-1,1]:
            # Tapered front and rear straps follow the sloped planks.
            rows = []
            for z,x,y in [(0,.031,.229),(.015,.043,.231),(.386,.043,.255),(.4,.039,.255)]:
                rows.append(np.c_[rect(x,.02,.008),np.full(12,z)]+[s*.281,k*y,0])
            surface(p,rows,BRASS)
            for z in (.065,.348):
                oval(p,(s*.281,k*(.251+.059*z),z),(.013,.0035,.013),GOLD,0)
        for z in [.055,.362]:
            box(p,(s*.377,0,z),(.046,.423,.066),BRASS,.012)
    box(p,(0,-.247,.331),(.131,.046,.137),BRASS,.018)
    oval(p,(0,-.27,.344),(.023,.005,.023),"573422")
    box(p,(0,-.27,.317),(.02,.004,.036),"573422",.001)
    # Soft cream lining, flat central seat for the interchangeable prizes.
    rows = []
    for z,w,d,bump in [(.19,.32,.19,0),(.332,.322,.197,.017),(.366,.289,.172,.021),
                       (.343,.256,.147,.017),(LINING,.226,.139,0),(LINING,.181,.121,0)]:
        xy = rect(w,d,.082,6)
        rows.append(np.c_[xy,z+bump*np.sin(np.arange(len(xy))*1.85)])
    surface(p,rows,"FFE6BA")
    return p


def lid():
    p = Piece("ChestLid")
    # In hinge space the rear edge is y=0. All sections end on z=0.
    def arch(x0,x1,outer,inner,color,alpha,n=16):
        rows = []
        for a in np.linspace(0,pi,n+1):
            row = []
            for x,r in [(x0,inner),(x0,outer),(x1,outer),(x1,inner)]:
                row.append([x,-.275+r*cos(a),r*.84*sin(a)])
            rows.append(row[::-1])
        surface(p,rows,color,"Timber",alpha)
    arch(-.368,.368,.255,.216,"E7AF82",.24)
    for i in range(1,7):
        a = i*pi/7
        line(p,[(-.365,-.275+.255*cos(a),.215*sin(a)),(.365,-.275+.255*cos(a),.215*sin(a))],
             .004,"71371E",5)
    for s in (-1,1):
        arch(s*.281-.043,s*.281+.043,.275,.251,BRASS,1)
        arch(s*.377-.023,s*.377+.023,.255,.228,BRASS,1)
        for a in [.28,pi-.28]:
            oval(p,(s*.281,-.275+.274*cos(a),.232*sin(a)),(.014,.011,.011),GOLD,0)
        # Solid half-moon cheeks enclose the ends of the hollow lid.
        rows = []
        for x in sorted((s*.351,s*.378)):
            rows.append([(x,-.275+.236*cos(a),.197*sin(a)) for a in np.linspace(0,pi,16)])
        surface(p,rows,"E9A66C","Timber",.32)
    return p


def scroll():
    p = Piece("NoteScroll")
    rows = []
    for x,r in [(-.19,.046),(-.185,.052),(-.148,.05),(0,.039),(.148,.05),(.185,.052),(.19,.046),
                (.19,.036),(.18,.032),(.162,.03),(-.162,.03),(-.18,.032),(-.19,.036)]:
        rows.append(np.c_[np.full(10,x),circle(10)*r])
    surface(p,rows,np.array([rgb(c) for c in ["E4B573","FFF2C4","FFF6D9","F0C281","FFF5CB",
             "FFE7AA","DFAE6B","FFEBBD","CE9653","A87242","A87242","CE9653","FFE7AA"]])[:,None],loop=True)
    surface(p,[np.c_[np.full(10,x),circle(10)*r] for x,r in
               [(-.184,.026),(-.17,.033),(.172,.033),(.184,.026)]],"E5B378")
    surface(p,[np.c_[np.full(10,x),circle(10)*.046] for x in [-.021,.021]],"196E6B")
    for s in [-1,1]:
        line(p,[(0,0,.04),(s*.05,0,.072),(s*.067,0,.052),(s*.031,0,.038),(0,0,.046)],.009,"288C83",6)
        line(p,[(0,0,.047),(s*.025,-.042,.032),(s*.046,-.073,-.035)],.011,"237772",5)
    oval(p,(0,-.007,.05),(.023,.023,.018),"2F998F",0)
    return fit(p,(.38,0,0))


def pieces():
    return [(house(False),5000),(house(True),5000),(door(False),900),(door(True),900),
            (bird(),1800),(lantern(False),1500),(turtle(),3500),(frog(),3500),
            (mushroom(),1600),(old_stump(),1500),(pile(False),2500),(pile(True),2500),
            (chest(),3000),(lid(),1800),(lantern(True),2500),(shell(),2000),
            (bell(),2000),(scroll(),600)]


def pose(at=(0,0,0), yaw=0, pitch=0, scale=1):
    return (Matrix.Translation(at) @ Matrix.Rotation(radians(yaw),4,'Z') @
            Matrix.Rotation(radians(pitch),4,'X') @ Matrix.Scale(scale,4))


def cottage(kind,top,angle=0):
    return [("StumpHouse"+kind,pose()),("Door"+kind,pose(HINGE,-angle)),("Top"+top,pose(TOP))]


def coffer(treasure=None,angle=108):
    parts = [("Chest",pose()),("ChestLid",pose(LID,pitch=-angle))]
    if treasure:
        parts += [("LeafPileOpen",pose()),("Treasure"+treasure,pose((0,0,LINING)))]
    return parts


def check_fit(objects):
    def tree(name,transform):
        me = objects[name].data
        return BVHTree.FromPolygons([transform@v.co for v in me.vertices],
                                    [f.vertices[:] for f in me.polygons],all_triangles=True)
    for kind in ("Round","Square"):
        base = tree("StumpHouse"+kind,pose())
        hits = [a for a in range(101) if base.overlap(tree("Door"+kind,pose(HINGE,-a)))]
        assert not hits, (kind,hits)
        print("Clear swing",kind)
    base = tree("Chest",pose())
    # Check the lid rests on the back straps and the ground stays clear.
    assert abs(min(v.co.z for v in objects["ChestLid"].data.vertices))<1e-6
    assert abs(max(v.co.z for v in objects["Chest"].data.vertices)-LID[2])<1e-6
    # Ignore the common bearing plane and test for penetration underneath it.
    hits = [a for a in range(109) if base.overlap(tree("ChestLid",pose((0,.275,.4001),pitch=-a)))]
    assert not hits, hits
    print("Clear swing lid")
    leaves = tree("LeafPileOpen",pose())
    assert not base.overlap(leaves)
    assert not leaves.overlap(tree("ChestLid",pose(LID,pitch=-108)))
    for item in ["Shell","Bell","Lantern"]:
        assert not base.overlap(tree("Treasure"+item,pose((0,0,LINING+.0001)))),item
        assert not tree("ChestLid",pose(LID,pitch=-108)).overlap(
            tree("Treasure"+item,pose((0,0,LINING)))), item
        print("Seat clearance",item)


def preview(objects):
    sc = bpy.context.scene

    sun = bpy.data.lights.new("Sun", "SUN"); sun.energy = 4.2; sun.angle = 0.1; sun.color = (1, 0.88, 0.7)
    so = bpy.data.objects.new("Sun", sun); so.rotation_euler = (0.8, -0.35, -0.4); sc.collection.objects.link(so)
    w = bpy.data.worlds.new("W"); sc.world = w; w.use_nodes = True
    w.node_tree.nodes["Background"].inputs[0].default_value = (0.62, 0.75, 0.9, 1); w.node_tree.nodes["Background"].inputs[1].default_value = 0.75
    cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam")); sc.collection.objects.link(cam); sc.camera = cam
    sc.render.engine = "CYCLES"; sc.cycles.samples = 12; sc.cycles.use_denoising = True; sc.view_settings.view_transform = "Standard"
    sc.render.resolution_percentage = 100
    cam.data.clip_end = 200
    instances = []
    for ob in objects.values():
        ob.hide_render = True

    def place(parts,at,yaw=0,scale=1):
        if isinstance(parts,str):
            parts = [(parts,pose())]
        for key,local in parts:
            ob = bpy.data.objects.new(key+" preview",objects[key].data)
            ob.matrix_world = pose(at,yaw,scale=scale) @ local
            sc.collection.objects.link(ob)
            instances.append(ob)

    def shot(name,w,h,width,pitch,target,distance=40):
        cam.data.type = "PERSP" if name=="houses" else "ORTHO"
        cam.data.ortho_scale = width
        cam.data.lens = distance*36/width
        cam.rotation_euler = (radians(90-pitch),0,0)
        cam.location = (0,-distance,target+distance*math.tan(radians(pitch)))
        sc.render.resolution_x,sc.render.resolution_y = w,h
        sc.render.filepath = str(HERE / "renders" / (name+".png"))
        bpy.ops.render.render(write_still=True)
        for ob in instances:
            bpy.data.objects.remove(ob,do_unlink=True)
        instances.clear()

    homes = [cottage("Round","Bird"),cottage("Round","Lantern"),
             cottage("Square","Bird"),cottage("Square","Lantern",100)]
    for parts,x,yaw in zip(homes,[-3.23,-1.26,.71,3.31],[24,9,-6,-58]):
        place(parts,(x,0,0),yaw)
    shot("houses",1920,630,9.11,1.05,1.08,6)
    for parts,x,yaw in zip(["StoneTurtle","StoneFrog"]*2,[-2.48,-.8,.8,2.47],[27,-24,211,155]):
        place(parts,(x,0,0),yaw)
    shot("stones",1920,520,6.89,17,.41)
    place("MushroomTall",(-2.24,4.18,0))
    place("MushroomTall",(-.486,4.18,0),62)
    place("LeafPile",(-1.36,4.18,0))
    place("OldStump",(.493,4.18,0))
    place("LeafPile",(1.68,4.18,0),35)
    # Include unconcealed prizes and a closed seam test at the bottom.
    place("NoteScroll",(2.05,-3.15,0),-22,1.72)
    place(coffer(angle=0),(-2.02,-3.18,0),-22)
    for prize,x,yaw in [("Lantern",-1,10),("Shell",0,-21),("Bell",1.03,-12)]:
        place("Treasure"+prize,(x,-3.22,0),yaw,1.53)
    for prize,x,angle in zip(["Lantern","Shell","Bell"],[-1.75,0,1.75],[15,-10,-18]):
        place(coffer(prize),(x,0,0),angle)
    shot("clearing",1920,1510,5.85,21,.68)
    for i,parts in enumerate(homes[:3]):
        place(parts,(-261+i*99,0,0),0,41.5)
    place("StoneTurtle",(64,0,0),20,103)
    place("StoneFrog",(238,0,0),-16,91)
    shot("phone",640,124,640,9,43,80)

    # Leave the editable file as a metre-scale assembly with one of each source.
    for ob in objects.values():
        ob.hide_render = False
    def arrange(parts,at):
        for key,local in parts:
            objects[key].matrix_world = pose(at)@local
    arrange(homes[0],(-2.65,2,0))
    arrange(cottage("Square","Lantern"),(-.75,2,0))
    arrange(coffer("Lantern"),(.67,0,0))
    for key,x,y in [("StoneTurtle",1.02,2),("StoneFrog",2.65,2),("MushroomTall",-3,0),
                    ("OldStump",-2,0),("LeafPile",-.84,0),("NoteScroll",2.25,-.35),
                    ("TreasureShell",1.94,.23),("TreasureBell",2.7,.23)]:
        objects[key].location = (x,y,0)
    cam.data.ortho_scale = 8
    cam.data.clip_end = 200
    cam.location = (0,-12,5)
    cam.rotation_euler = (radians(72),0,0)
    sc.render.resolution_x,sc.render.resolution_y = 1600,900
    sc.render.filepath = "//renders/assembly.png"


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.preferences.filepaths.save_version = 0
    bpy.context.scene.unit_settings.system = "METRIC"
    for folder in ["fbx","renders"]:
        (HERE/folder).mkdir(exist_ok=True)
    objects = {}
    models = pieces()
    assert len({p.name for p,_ in models}) == 18
    for p,limit in models:
        assert set(p.slots) <= {"Leaf","Timber","Stone","Bark"}
        assert abs(np.vstack(p.v)[:,2].min()) < 1e-6, p.name
        for channel in (p.v,p.c,p.n,p.uv):
            assert np.isfinite(np.vstack(channel)).all(),p.name
        ob = p.build()
        objects[p.name] = ob
        bpy.context.view_layer.update()
        count = len(ob.data.polygons)
        print(f"{p.name:20} {count:5} / {limit} {tuple(round(x,4) for x in ob.dimensions)} {p.slots}")
        assert count<=limit, (p.name,count,limit)
        bpy.ops.object.select_all(action="DESELECT"); ob.select_set(True); bpy.context.view_layer.objects.active = ob
        bpy.ops.export_scene.fbx(filepath=str(HERE / "fbx" / (p.name + ".fbx")), use_selection=True, object_types={"MESH"}, axis_forward="-Z", axis_up="Y",
                                 apply_unit_scale=True, apply_scale_options="FBX_SCALE_UNITS", mesh_smooth_type="OFF", colors_type="LINEAR", bake_anim=False, path_mode="RELATIVE")
    check_fit(objects)
    preview(objects)
    for im in bpy.data.images:
        if im.source=='FILE' and im.filepath:
            im.filepath = bpy.path.relpath(im.filepath,start=str(HERE))
    bpy.ops.wm.save_as_mainfile(filepath=str(HERE / "Trail.blend"),relative_remap=False)


main()
