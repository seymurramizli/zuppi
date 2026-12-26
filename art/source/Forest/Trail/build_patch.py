"""Draw the trail reward in BridgePatch's 256-unit design space at 2x."""
from pathlib import Path
import math
import numpy as np
from PIL import Image, ImageDraw

S = 8
CREAM, INK, TEAL, GOLD = "#fff4d8", "#173b3c", "#1f7376", "#ffbd57"
EDGE, DARK, LIGHT = "#784a18", "#d6973e", "#ffdf86"


def curve(*points):
    a,b,c,d = np.array(points)
    t = np.linspace(0,1,36)[:,None]
    return (1-t)**3*a + 3*t*(1-t)**2*b + 3*t*t*(1-t)*c + t**3*d


def draw():
    image = Image.new("RGBA",(256*S,256*S))
    pen = ImageDraw.Draw(image)

    def disk(r,color):
        pen.ellipse(((128-r)*S,)*2+((128+r)*S,)*2,fill=color)

    def path(points,color,width=0):
        pts = [tuple(x*S for x in pt) for pt in points]
        if width:
            pen.line(pts,fill=color,width=int(width*S),joint="curve")
        else:
            pen.polygon(pts,fill=color)

    def shape(points,color,stroke=3):
        path(points,color)
        if stroke:
            path(list(points)+[points[0]],EDGE,stroke)

    def panel(bounds,r,color,stroke=3):
        pen.rounded_rectangle(tuple(x*S for x in bounds),r*S,fill=color,
                              outline=EDGE,width=stroke*S)

    # Same radii, needle count, thread colors and flat light as BridgePatch.
    disk(122,DARK)
    disk(110,CREAM)
    disk(98,"#19483e")
    for i in range(30):
        angles = [math.tau*j/30 for j in (i,i+.55)]
        path([(128+111*math.cos(a),128+111*math.sin(a)) for a in angles],INK,7)
    # Asymmetric seed wings share the lantern's crown.
    for a,b,vein in [
        ([(124,105),(78,103),(70,50),(94,48)],
         [(94,48),(120,45),(118,79),(124,105)],
         [(118,99),(110,94),(94,79),(93,60)]),
        ([(132,105),(144,67),(193,59),(197,84)],
         [(197,84),(203,108),(158,92),(132,105)],
         [(138,99),(155,84),(171,80),(185,83)])]:
        shape(np.vstack((curve(*a),curve(*b))),GOLD)
        path(curve(*vein),LIGHT,4)
    panel((115,94,141,116),11,GOLD)
    panel((91,122,165,185),9,GOLD)
    panel((101,127,155,180),5,"#fff0b2")
    shape([(128,128),(148,152),(128,177),(108,152)],GOLD)
    path([(128,137),(139,152),(128,167),(117,152)],CREAM)
    shape([(84,122),(115,105),(141,105),(172,122)],GOLD)
    panel((82,118,174,131),6,GOLD)
    panel((84,175,172,193),7,GOLD)
    path([(94,181),(162,181)],LIGHT,3)
    path([(91,125),(164,125)],LIGHT,2)
    out = Path(__file__).resolve().parent/"sprites"
    out.mkdir(exist_ok=True)
    image.resize((512,512),Image.Resampling.LANCZOS).save(out/"TrailPatch.png")


if __name__ == "__main__":
    draw()
