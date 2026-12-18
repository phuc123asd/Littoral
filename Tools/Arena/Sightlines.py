"""Conservative radial section check for the front rail, fascia and empty seat backs."""
from math import cos, pi
from pathlib import Path
def height(j): return 1.48+.302*j+.0022*j*j+(1.05 if j>=15 else 0)
def run(j): return j*.79+(2.5 if j>=15 else 0)
rows=[j for j in range(36) if j!=14]
lines=[]
for name,radius,edge in [('sideline',14.65,4.5),('endline',20.1,9)]:
    def at(d):return (radius+d)*cos(pi/24)
    for focus in (edge,0):
        for tier,start,end in [('lower',0,13),('upper',15,35)]:
            clearance=[]
            for j in range(start,end+1):
                eyeY=height(j)+1.16
                eyeD=at(run(j)+.415)
                def check(depth,top,element):
                    if at(depth)<eyeD:
                        y=eyeY*(at(depth)-focus)/(eyeD-focus)
                        clearance.append((y-top,j+1,element))
                for i in rows:
                    if i>=j:break
                    check(run(i)+.17,height(i)+.885,'seat back')
                for front in (0,15):check(run(front),height(front)+.887,'front rail')
                check(run(15)-3.29,height(14)+.34+.87+.034,'LED rim')
            h,j,what=min(clearance)
            lines.append(f'{name}, focus {focus} m, {tier} tier, minimum {h:.3f} m over {what}, row index {j}')
            assert h>0
print(*lines,sep='\n')
Path('Docs/ArenaChecks/Sightlines.txt').write_text('Eye 1.16 m above tread. Radial sections, empty seat backs and front rails. No occupants, aisle rails or oblique views modelled.\n'+'\n'.join(lines)+'\n')
