using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;
public partial class Frontier {
    // Collects flat-shaded triangles; every face gets its own vertices so normals stay hard.
    class Kit {
        readonly List<Vector3> v=new List<Vector3>();readonly List<Color32> c=new List<Color32>();readonly List<int> t=new List<int>();
        public void Tri(Vector3 a,Vector3 b,Vector3 d,int col){
            int i=v.Count;v.Add(a);v.Add(b);v.Add(d);
            var k=Hue(col);c.Add(k);c.Add(k);c.Add(k);t.Add(i);t.Add(i+1);t.Add(i+2);
        }
        public void Quad(Vector3 a,Vector3 b,Vector3 d,Vector3 e,int col){Tri(a,b,d,col);Tri(a,d,e,col);}
        public void Disc(Vector3 c,float r,float h,int sides,int rim,int face,Quaternion? turn=null){
            var q=turn??Quaternion.identity;Vector3 up=q*Vector3.up*(h/2);
            for(int i=0;i<sides;i++){
                float a0=2*PI*i/sides,a1=2*PI*(i+1)/sides;
                var p0=c+q*new Vector3(Cos(a0)*r,0,Sin(a0)*r);var p1=c+q*new Vector3(Cos(a1)*r,0,Sin(a1)*r);
                Quad(p0-up,p0+up,p1+up,p1-up,rim);
                Tri(c+up,p1+up,p0+up,face);Tri(c-up,p0-up,p1-up,face);
            }
        }
        // Upright prism (a low-poly cylinder) standing on its base centre.
        public void Prism(Vector3 b,float r,float h,int sides,int col){
            for(int i=0;i<sides;i++){
                float a0=2*PI*i/sides,a1=2*PI*(i+1)/sides;
                var p0=b+new Vector3(Cos(a0)*r,0,Sin(a0)*r);var p1=b+new Vector3(Cos(a1)*r,0,Sin(a1)*r);
                Quad(p0,p0+Vector3.up*h,p1+Vector3.up*h,p1,col);
                Tri(b+Vector3.up*h,p1+Vector3.up*h,p0+Vector3.up*h,col);
            }
        }
        public void Cone(Vector3 b,float r,float h,int sides,int col){
            for(int i=0;i<sides;i++){
                float a0=2*PI*i/sides,a1=2*PI*(i+1)/sides;
                Tri(b+new Vector3(Cos(a0)*r,0,Sin(a0)*r),b+Vector3.up*h,b+new Vector3(Cos(a1)*r,0,Sin(a1)*r),col);
            }
        }
        public Mesh Bake(){
            var m=new Mesh();m.SetVertices(v);m.SetColors(c);m.SetTriangles(t,0);m.RecalculateNormals();m.RecalculateBounds();return m;
        }
    }
    Mesh coin;
    Material solid;
    float yaw=180,stride;
    void BuildModels(){
        solid=new Material(crystal);solid.SetColor("_Tint",Color.white);solid.renderQueue=3000;
        var k=new Kit();
        k.Disc(Vector3.zero,.5f,.1f,18,0xB87A16,0xF2B630);
        k.Disc(Vector3.zero,.38f,.13f,18,0xD99A22,0xFFCF4A);
        k.Disc(Vector3.zero,.15f,.15f,10,0xF0B83A,0xFFF0A6);
        coin=k.Bake();
    }
    // World-space vector of a field direction at the hero's spot (field x and depth are scaled
    // differently on the painting).
    Vector3 Heading(V at,V dir)=>Floor(at+dir.normalized*.5f)-Floor(at);
    // Mounted lord. The atlas has four facings (front, front three-quarter, side-back, back) that
    // mirror for the left; to keep turns from reading as a slide, the facing eases round, each
    // change of pose pinches the card's width and swaps the art at the narrowest point, and the
    // horse gallops (bob, rock, squash on landing), leans into turns and kicks up dust.
    float pace,lean,pinch=1;int pose=-1,goal=-1,from;
    struct Puff{public V p;public float age;}
    readonly Puff[] dust=new Puff[24];int puffs;float puffClock;
    void Archer(float dt){
        var p=game.lord;float run=Clamp01(motion.magnitude);
        float was=pace;pace=Lerp(pace,run,1-Exp(-dt*7));
        float surge=dt>0?(pace-was)/dt:0;
        bool aiming=game.draw<1.1f&&game.aim.sqrMagnitude>.01f;
        Vector3 look=aiming?Heading(p,game.aim):run>.1f?Heading(p,new V(motion.x,motion.y)):Vector3.zero;
        float before=yaw;
        if(look.sqrMagnitude>1e-5f){
            float target=Atan2(look.x,look.z)*Rad2Deg;
            // Eased turn with a floor speed, so long turns sweep through the in-between poses.
            yaw=MoveTowardsAngle(LerpAngle(yaw,target,1-Exp(-dt*9)),target,dt*160);
        }
        float spin=dt>0?DeltaAngle(before,yaw)/dt:0;
        lean=Lerp(lean,Clamp(spin/500,-1,1),1-Exp(-dt*10));
        stride+=dt*pace*12;
        float side=Sin(yaw*Deg2Rad),forward=Cos(yaw*Deg2Rad);
        int tile=forward>.55f?3:forward<-.92f?1:forward<-.36f?0:2;
        int want=tile*2+(side<0?1:0);
        if(pose<0){pose=goal=want;}
        if(want!=goal){goal=want;if(pinch>=1){pinch=0;from=pose;}}
        if(pinch<1){
            pinch=Min(1,pinch+dt/.16f);
            if(pinch>=.5f)pose=goal;
            if(pinch>=1&&pose!=goal){pinch=0;from=pose;}
        }
        // A mirror-only change (left to right) is a full about-turn; the others are quarter turns.
        bool about=from/2==goal/2;
        float narrow=Lerp(1,about?.12f:.55f,Sin(pinch*PI));
        // Gallop: two beats per stride; the card squashes as the hooves land and stretches in the air.
        float air=Abs(Sin(stride));
        float bob=air*7*pace+(1-pace)*1.2f*Sin(game.clock*2.6f);
        float squash=1+.07f*pace*(air-.5f)+(1-pace)*.015f*Sin(game.clock*2.6f);
        float kick=Clamp01(1-game.draw/.16f);
        // Rocking horse when seen from the side, a lean into turns, a dip forward when setting off.
        float facing=side<0?-1:1,profile=Abs(side);
        float roll=Sin(stride)*5*pace*profile-lean*9-facing*Clamp(surge*.9f,-4,6)*profile-side*kick*6;
        float h=94*zoom,w=h*cells[pose/2].width/cells[pose/2].height;
        V feet=Pixel(p);float d=Depth(feet.y);
        // Contact shadow that tightens while the horse is in the air.
        tint.SetColor("_Tint",new Color(.08f,.05f,.03f,.5f-.18f*air*pace));
        Sprite(quad,shade,feet+new V(w*.08f,-h*.04f),w*(.95f-.12f*air*pace),h*.2f,d+.035f,0,tint);
        // Dust behind the hooves while galloping.
        puffClock-=dt;
        if(pace>.35f&&puffClock<=0){
            puffClock=.11f;
            V back=motion.sqrMagnitude>.01f?-motion.normalized*.3f:V.zero;
            dust[puffs++%dust.Length]=new Puff{p=p+back+new V(Random.Range(-.12f,.12f),Random.Range(-.08f,.08f)),age=0};
        }
        for(int i=0;i<dust.Length;i++){
            ref var f=ref dust[i];if(f.age>=.5f)continue;
            f.age+=dt;float u=f.age/.5f;V at=Pixel(f.p)-V.up*(u*10*zoom);
            tint.SetColor("_Tint",new Color(.86f,.74f,.56f,.45f*(1-u)));
            Sprite(quad,shade,at,(14+22*u)*zoom,(9+12*u)*zoom,Depth(at.y)+.03f,0,tint);
        }
        float lift=(bob+kick*3)*zoom;
        Sprite(tiles[pose/2],ink,feet-V.up*(h*squash*.485f+lift),(pose%2==1?-w:w)*narrow/Max(.8f,squash),h*squash,d,roll);
        // The stack sits on the trailing saddle bag, clear of the crown.
        int pile=Min(16,CeilToInt(game.ore/14));
        for(int i=0;i<pile;i++){
            var pos=Pixel(p)+new V(side>0?-32:32,-38-bob-i*3)*zoom;
            var pose=Matrix4x4.TRS(Face(pos,Depth(Pixel(p).y)-.2f-i*.01f),Quaternion.identity,Vector3.one*.34f*zoom);
            Graphics.DrawMesh(coin,pose,solid,0,cam);
        }
    }
    void Castle(float time){
        float shake=game.hurt>0?Sin(time*70)*.03f:0;
        Unit(12,game.Gate+new V(shake,0),208,0,0,game.hurt>0?flash:ink);
    }
    // Loose coins stand on edge and keep turning, so they glint and read as pickups.
    void Coins(){
        foreach(var l in game.loot){
            var at=Pixel(l.p);
            Sprite(quad,shade,at,22*zoom,8*zoom,Depth(at.y)+.03f);
            var turn=Quaternion.Euler(0,l.spin+game.clock*160,0)*Quaternion.Euler(90,0,0);
            var pose=Matrix4x4.TRS(Floor(l.p)+Vector3.up*(.17f+l.h*.55f)*zoom,turn,Vector3.one*.32f*zoom);
            Graphics.DrawMesh(coin,pose,solid,0,cam);
        }
    }
    void Mines(float time){
        for(int i=0;i<3;i++){
            var p=game.mines[i];var feet=Pixel(p);bool raided=game.raided[i];
            Unit(13,p,83,0,0,raided?flash:ink);
            var pos=Floor(p)+Vector3.up*(2.2f+.08f*Sin(time*3+i))*zoom-cam.transform.forward*1.6f;
            Graphics.DrawMesh(coin,Matrix4x4.TRS(pos,Quaternion.Euler(0,time*120+i*50,0)*Quaternion.Euler(90,0,0),Vector3.one*.34f*zoom),solid,0,cam);
            LightAt(Pixel(p,2.2f),40*zoom,raided?0xFF6A4A:0xFFD45A);
        }
    }
}
