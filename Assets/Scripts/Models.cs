using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;
public partial class Frontier {
    // Collects flat-shaded triangles; every face gets its own vertices so normals stay hard.
    partial class Kit {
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
    Mesh coin,pedestal;
    Material solid;
    float yaw=180,stride;
    void BuildModels(){
        solid=new Material(crystal);solid.SetColor("_Tint",Color.white);solid.renderQueue=3000;
        var k=new Kit();
        k.Disc(Vector3.zero,.5f,.1f,18,0xB87A16,0xF2B630);
        k.Disc(Vector3.zero,.38f,.13f,18,0xD99A22,0xFFCF4A);
        k.Disc(Vector3.zero,.15f,.15f,10,0xF0B83A,0xFFF0A6);
        coin=k.Bake();
        BuildArcher();
        // Build-choice pedestal: a stone drum on a gold foot ring, with blue studs round the top
        // so its slow turn reads as a solid object.
        k=new Kit();
        k.Disc(new Vector3(0,.025f,0),.62f,.05f,20,0xB8862E,0xD9A63A);
        k.Disc(new Vector3(0,.11f,0),.55f,.14f,20,0x7D8290,0xB9BEC9);
        k.Disc(new Vector3(0,.19f,0),.5f,.025f,20,0x9AA0AD,0xD3D7DF);
        for(int i=0;i<8;i++){
            float a=i*PI/4;
            k.Disc(new Vector3(Cos(a)*.5f,.11f,Sin(a)*.5f),.06f,.1f,6,i%2==0?0x2E5BC8:0xD9A63A,0x38BDF8,Quaternion.Euler(0,-a*Rad2Deg,90));
        }
        pedestal=k.Bake();
    }
    // World-space vector of a field direction at the hero's spot (field x and depth are scaled
    // differently on the painting).
    Vector3 Heading(V at,V dir)=>Floor(at+dir.normalized*.5f)-Floor(at);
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
