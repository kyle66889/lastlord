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
    void Archer(float dt){
        var p=game.lord;float run=Clamp01(motion.magnitude);
        bool aiming=game.draw<1.1f&&game.aim.sqrMagnitude>.01f;
        Vector3 look=aiming?Heading(p,game.aim):run>.1f?Heading(p,new V(motion.x,motion.y)):Vector3.zero;
        if(look.sqrMagnitude>1e-5f)yaw=MoveTowardsAngle(yaw,Atan2(look.x,look.z)*Rad2Deg,dt*720);
        stride+=dt*run*11;
        float side=Sin(yaw*Deg2Rad),forward=Cos(yaw*Deg2Rad);
        int tile=forward>.55f?3:forward<-.92f?1:forward<-.36f?0:2;
        float bob=Abs(Sin(stride))*4*run+Sin(game.clock*3);
        float kick=Clamp01(1-game.draw/.16f);
        Unit(tile,p,94,bob+kick*3,Sin(stride)*run*3-side*kick*6,ink,side<0);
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
